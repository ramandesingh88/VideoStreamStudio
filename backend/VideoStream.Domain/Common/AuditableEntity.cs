namespace VideoStream.Domain.Common;

public abstract class AuditableEntity : Entity
{
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    protected AuditableEntity(DateTimeOffset createdAtUtc)
    {
        CreatedAtUtc = createdAtUtc;
    }

    public void MarkAsUpdated(DateTimeOffset updatedAtUtc)
    {
        if (updatedAtUtc < CreatedAtUtc)
        {
            throw new ArgumentException(
                "Updated timestamp cannot be earlier than creation timestamp.",
                nameof(updatedAtUtc));
        }

        UpdatedAtUtc = updatedAtUtc;
    }
}