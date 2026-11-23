using System;
using VideoStream.Domain.Common;

namespace VideoStream.Domain.Workspaces;

public sealed class Workspace :AuditableEntity
{
    public string Name { get; private set; }

    public WorkspaceType Type { get; private set; }

    public Guid OwnerUserId { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public bool IsActive { get; private set; }

    private Workspace(
        string name,
        WorkspaceType type,
        Guid ownerUserId,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc)
        : base(createdAtUtc)
    {
        Name = name;
        Type = type;
        OwnerUserId = ownerUserId;
        CreatedByUserId = createdByUserId;
        IsActive = true;
    }

    public static Workspace CreatePersonal(
        Guid ownerUserId,
        DateTimeOffset createdAtUtc)
    {
        ValidateUserId(ownerUserId, nameof(ownerUserId));

        return new Workspace(
            name: "Personal Workspace",
            type: WorkspaceType.Personal,
            ownerUserId: ownerUserId,
            createdByUserId: ownerUserId,
            createdAtUtc: createdAtUtc);
    }

    public static Workspace CreateBusiness(
        string name,
        Guid ownerUserId,
        DateTimeOffset createdAtUtc)
    {
        ValidateUserId(ownerUserId, nameof(ownerUserId));

        var normalizedName = ValidateName(name);

        return new Workspace(
            name: normalizedName,
            type: WorkspaceType.Business,
            ownerUserId: ownerUserId,
            createdByUserId: ownerUserId,
            createdAtUtc: createdAtUtc);
    }

    public void Rename(
        string newName,
        DateTimeOffset updatedAtUtc)
    {
        EnsureActive();

        if (Type == WorkspaceType.Personal)
        {
            throw new InvalidOperationException(
                "Personal workspace cannot be renamed.");
        }

        var normalizedName = ValidateName(newName);

        if (Name == normalizedName)
        {
            return;
        }

        MarkAsUpdated(updatedAtUtc);
        Name = normalizedName;
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc)
    {
        if (!IsActive)
        {
            return;
        }

        MarkAsUpdated(deactivatedAtUtc);
        IsActive = false;
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc)
    {
        if (IsActive)
        {
            return;
        }

        MarkAsUpdated(reactivatedAtUtc);
        IsActive = true;
    }

    private void EnsureActive()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException(
                "Operation is not allowed on an inactive workspace.");
        }
    }

    private static void ValidateUserId(Guid userId, string parameterName)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "User identifier cannot be empty.",
                parameterName);
        }
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Workspace name is required.",
                nameof(name));
        }

        var normalizedName = name.Trim();

        if (normalizedName.Length < 2 ||
            normalizedName.Length > 100)
        {
            throw new ArgumentException(
                "Workspace name must be between 2 and 100 characters.",
                nameof(name));
        }

        return normalizedName;
    }

}
