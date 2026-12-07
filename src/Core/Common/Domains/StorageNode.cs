using FSNotes.Core.Common.Abstractions;

namespace FSNotes.Core.Common.Domains;

public class StorageNode : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string FullPath { get; private set; } = string.Empty;
    public bool IsFile { get; private set; }
    public int Level { get; private set; }
    public List<StorageNode> Children { get; private set; } = [];

    public StorageNode(string name, string fullPath, bool isFile, int level, Guid? id = null) : base(id ?? Guid.CreateVersion7())
    {
        Name = name;
        FullPath = fullPath;
        IsFile = isFile;
        Level = level;
    }

    public void ModifyName(string name)
    {
        Name = name;
    }

    public void ModifyFullPath(string fullPath)
    {
        FullPath = fullPath;
    }

    public void ModifyIsFile(bool isFile)
    {
        IsFile = isFile;
    }

    public void ModifyLevel(int level)
    {
        Level = level;
    }

    public void AddChild(StorageNode child)
    {
        Children.Add(child);
    }

    public void RemoveChild(StorageNode child)
    {
        Children.Remove(child);
    }

    protected StorageNode() { }
}
