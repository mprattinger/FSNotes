namespace FSNotes.Core.Common.Abstractions;

public abstract class Entity
{
    public Guid Id { get; }

    public string UserId { get; private set; } = "";

    public DateTime? CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    /// <summary>
    /// Concurrency token. Mapped to PostgreSQL's xmin system column, changes on every update.
    /// </summary>
    public uint Version { get; private set; }

    protected Entity(Guid id)
    {
        Id = id;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType())
        {
            return false;
        }

        return ((Entity)obj).Id == Id;
    }

    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }

    protected Entity()
    {
    }

    public void SetUserId(string userId)
    {
        UserId = userId;
    }

    public void UpdateTimestamp(DateTime updatedAt)
    {
        CreatedAt ??= updatedAt;
        UpdatedAt = updatedAt;
    }
}