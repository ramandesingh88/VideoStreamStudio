using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VideoStream.InfraStructure.Persistence.Repositories;
using VideoStream.Application.Contents;
using VideoStream.InfraStructure.Persistence;
using VideoStream.Application.Channels;
using VideoStream.Application.Workspaces;
using VideoStream.Application.Identity;
using VideoStream.Application.Common;


namespace VideoStream.InfraStructure.DI;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<VideoStreamDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IContentRepository, ContentRepository>();
        services.AddScoped<IMediaAssetRepository, MediaAssetRepository>();
        services.AddScoped<IChannelContentRepository, ChannelContentRepository>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IWorkspaceRepository, WorkspaceRepository>();
        services.AddScoped<IWorkspaceMembershipRepository,WorkspaceMembershipRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        services.AddScoped<IApplicationTransaction, ApplicationTransaction>();

        return services;
    }
}