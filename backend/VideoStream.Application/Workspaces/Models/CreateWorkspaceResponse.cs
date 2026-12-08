using System;

namespace VideoStream.Application.Workspaces.Models;

public sealed record CreateWorkspaceResponse(
    Guid WorkspaceId,
    string Name,
    WorkspaceType Type,
    Guid OwnerUserId,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc);
