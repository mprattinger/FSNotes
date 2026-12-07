using FSNotes.Core.Common.Errors;

namespace FSNotes.Core.Common.Abstractions;

/// <summary>
/// Rules shared by folder names and note titles.
/// </summary>
public static class NameRules
{
    public const int MaxLength = 200;

    public static string Validate(string? name, string what)
    {
        var value = (name ?? "").Trim();

        if (value.Length == 0)
            throw new DomainException($"The {what} must not be empty.");

        if (value.Length > MaxLength)
            throw new DomainException($"The {what} must not be longer than {MaxLength} characters.");

        if (value.Any(c => c is '/' or '\\' || char.IsControl(c)))
            throw new DomainException($"The {what} must not contain '/' or '\\'.");

        return value;
    }
}
