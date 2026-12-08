namespace FSNotes.Core.Common.Errors;

public class NotFoundException(string what, Guid id) : Exception($"{what} '{id}' was not found.")
{
    public Guid Id { get; } = id;
}
