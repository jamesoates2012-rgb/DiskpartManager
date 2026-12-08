using System.Globalization;

namespace DiskpartManager.Core.Models;

public static class ByteSize
{
    public const ulong MiB = 1024UL * 1024;
    public const ulong GiB = MiB * 1024;

    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB"];

    /// <summary>Formats bytes with binary units, labelled the way Windows Explorer labels them (GB, not GiB).</summary>
    public static string Format(ulong bytes)
    {
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        string format = unit == 0 || value >= 100 ? "0" : "0.#";
        return value.ToString(format, CultureInfo.CurrentCulture) + " " + Units[unit];
    }
}
