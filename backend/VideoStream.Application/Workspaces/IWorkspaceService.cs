using VideoStream.Application.Workspaces.Models;

namespace VideoStream.Application.Workspaces;

public interface IWorkspaceService
{
    Task<CreateWorkspaceResponse> CreateBusinessWorkspaceAsync(CreateWorkspaceRequest request,
        CancellationToken cancellationToken = default);

    Task<CreateWorkspaceResponse> CreatePersonalWorkspaceAsync(Guid userId,
        CancellationToken cancellationToken = default);
}
