using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Common.Errors;
using System.Text.RegularExpressions;

namespace FSNotes.Core.Features.Notes.Domain;

/// <summary>
/// A note has no separate title: the title is the first non-empty line of its content,
/// normally an h1 ("# My note"). Heading markers are stripped.
/// </summary>
public static partial class NoteTitle
{
    /// <summary>Content a new note starts with.</summary>
    public const string DraftContent = "# Draft\n\n";

    /// <summary>
    /// The title of the content, or "" if the content has no non-empty line.
    /// Longer titles are cut to <see cref="NameRules.MaxLength"/> characters.
    /// </summary>
    public static string FromContent(string? content)
    {
        var line = FirstLine(content);
        if (line is null)
            return "";

        var title = HeadingRegex().Match(line.Value) is { Success: true } heading
            ? heading.Groups["text"].Value
            : line.Value;

        title = title.Trim();
        return title.Length > NameRules.MaxLength ? title[..NameRules.MaxLength].TrimEnd() : title;
    }

    /// <summary>
    /// The title of the content; throws if there is none.
    /// </summary>
    public static string Require(string? content)
    {
        var title = FromContent(content);
        if (title.Length == 0)
            throw new DomainException("The note needs a title: start it with a heading, e.g. \"# My note\".");
        if (title.Any(char.IsControl))
            throw new DomainException("The title must not contain control characters.");
        return title;
    }

    /// <summary>
    /// Replaces the title line of the content with "# <paramref name="title"/>" (used for "keep both": "Title (2)").
    /// Content without a title gets the heading prepended.
    /// </summary>
    public static string Replace(string? content, string title)
    {
        content ??= "";
        var line = FirstLine(content);
        var heading = "# " + title;
        return line is null
            ? heading + "\n\n" + content
            : content[..line.Index] + heading + content[(line.Index + line.Length)..];
    }

    private static Match? FirstLine(string? content)
    {
        if (string.IsNullOrEmpty(content))
            return null;

        //First line that has any non-whitespace character
        var match = NonEmptyLineRegex().Match(content);
        return match.Success ? match : null;
    }

    [GeneratedRegex(@"^[ \t]*\S[^\r\n]*", RegexOptions.Multiline)]
    private static partial Regex NonEmptyLineRegex();

    //ATX heading: up to 3 spaces, 1-6 '#', then the text, optional closing '#'s
    [GeneratedRegex(@"^[ ]{0,3}#{1,6}(?:[ \t]+(?<text>.*?))?(?:[ \t]+#+)?[ \t]*$")]
    private static partial Regex HeadingRegex();
}
