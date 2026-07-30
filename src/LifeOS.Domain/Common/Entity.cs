namespace LifeOS.Domain.Common;

public abstract class Entity
{
    protected Entity(Guid? id = null) => Id = id ?? Guid.NewGuid();

    public Guid Id { get; protected set; }
    public DateTimeOffset CreatedAtUtc { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; protected set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeletedAtUtc { get; protected set; }
    public bool IsDeleted => DeletedAtUtc.HasValue;

    protected void Touch(DateTimeOffset now) => UpdatedAtUtc = now;

    public void SoftDelete(DateTimeOffset now)
    {
        DeletedAtUtc = now;
        Touch(now);
    }

    public void Restore(DateTimeOffset now)
    {
        DeletedAtUtc = null;
        Touch(now);
    }

    public void SetAudit(DateTimeOffset createdAtUtc, DateTimeOffset updatedAtUtc, DateTimeOffset? deletedAtUtc)
    {
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        DeletedAtUtc = deletedAtUtc;
    }
}
