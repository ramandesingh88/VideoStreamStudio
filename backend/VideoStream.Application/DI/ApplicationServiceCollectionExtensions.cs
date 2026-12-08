
using VideoStream.Application.Workspaces;
using Microsoft.Extensions.DependencyInjection;


namespace VideoStream.Application.DI;

public static class ApplicationServiceCollectionExtensions
{
   public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<IWorkspaceService, WorkspaceService>();

        return services;
    }
}
