namespace FSNotes.Core.Common.Errors;

public class ConcurrencyException(string message, Exception inner) : Exception(message, inner)
{
}