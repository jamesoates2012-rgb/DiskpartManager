using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace DiskpartManager.Services;

public sealed record DiskpartResult(int ExitCode, string Output)
{
    public bool Succeeded => ExitCode == 0;
}

/// <summary>Runs a diskpart script with <c>diskpart /s</c> and captures its output.</summary>
public sealed class DiskpartRunner
{
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);

    /// <param name="onOutput">Receives each output line as diskpart writes it.</param>
    public async Task<DiskpartResult> RunAsync(string script, Action<string>? onOutput = null)
    {
        await OneAtATime.WaitAsync();
        string scriptPath = Path.Combine(Path.GetTempPath(), $"diskpartmanager-{Guid.NewGuid():N}.txt");
        try
        {
            await File.WriteAllTextAsync(scriptPath, script, Encoding.ASCII);

            // diskpart writes in the console's OEM code page.
            var oem = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "diskpart.exe"),
                ArgumentList = { "/s", scriptPath },
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = oem,
                StandardErrorEncoding = oem,
            };

            var output = new StringBuilder();
            using var process = new Process { StartInfo = psi };
            DataReceivedEventHandler handler = (_, e) =>
            {
                if (e.Data is null)
                {
                    return;
                }

                lock (output)
                {
                    output.AppendLine(e.Data);
                }

                onOutput?.Invoke(e.Data);
            };
            process.OutputDataReceived += handler;
            process.ErrorDataReceived += handler;

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            // No timeout and no cancel: stopping diskpart halfway through a clean or format leaves the disk in a worse state.
            await process.WaitForExitAsync();
            return new DiskpartResult(process.ExitCode, output.ToString());
        }
        finally
        {
            try
            {
                File.Delete(scriptPath);
            }
            catch (IOException)
            {
            }

            OneAtATime.Release();
        }
    }
}
