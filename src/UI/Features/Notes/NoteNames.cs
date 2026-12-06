namespace FSNotes.UI.Features.Notes;

public static class NoteNames
{
    /// <summary>
    /// Turns a free-text title into a name that can be used as a note file name (without extension).
    /// Invalid file name characters are replaced with '_'. Falls back to <paramref name="fallback"/> when nothing is left.
    /// </summary>
    public static string ToFileName(string? title, string fallback)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = (title ?? "").Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        var name = new string(chars).Trim().TrimEnd('.');

        return string.IsNullOrWhiteSpace(name) ? fallback : name;
    }
}
