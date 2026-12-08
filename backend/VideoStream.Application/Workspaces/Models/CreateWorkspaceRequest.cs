
namespace VideoStream.Application.Workspaces.Models;

public sealed record CreateWorkspaceRequest(
    Guid UserId,
    string Name);


