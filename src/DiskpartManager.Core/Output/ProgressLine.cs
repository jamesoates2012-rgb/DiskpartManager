using System.Text.RegularExpressions;

namespace DiskpartManager.Core.Output;

/// <summary>
/// Recognises diskpart's progress lines ("0 percent completed", "100 percent completed") so the log can show one
/// updating line instead of dozens. Matching is by shape (a 0-100 number followed by text), so it also works when
/// diskpart's messages are in another language.
/// </summary>
public static partial class ProgressLine
{
    [GeneratedRegex(@"^\s*(?<n>\d{1,3})(?<rest>\s*%?\s*\p{L}.*?)\s*$")]
    private static partial Regex Shape();

    /// <param name="template">The line with its number removed, used to tell that two lines are the same progress message.</param>
    public static bool TryParse(string line, out int percent, out string template)
    {
        percent = 0;
        template = "";
        var match = Shape().Match(line);
        if (!match.Success || !int.TryParse(match.Groups["n"].Value, out percent) || percent > 100)
        {
            percent = 0;
            return false;
        }

        template = match.Groups["rest"].Value.Trim().ToLowerInvariant();
        return true;
    }
}
