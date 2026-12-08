namespace FSNotes.Core.Common.Errors;

/// <summary>
/// A domain rule was violated (e.g. empty name). The message is meant for the user.
/// </summary>
public class DomainException(string message) : Exception(message)
{
}
