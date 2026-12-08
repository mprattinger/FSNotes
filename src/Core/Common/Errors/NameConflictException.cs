namespace FSNotes.Core.Common.Errors;

/// <summary>
/// A folder or note with the same name already exists in the target folder.
/// </summary>
public class NameConflictException(string name) : Exception($"\"{name}\" already exists in this folder.")
{
    public string Name { get; } = name;
}
