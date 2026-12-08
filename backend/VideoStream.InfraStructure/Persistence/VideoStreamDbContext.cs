using Microsoft.EntityFrameworkCore;
using VideoStream.Domain.Identity;
using VideoStream.Domain.Workspaces;
using VideoStream.Domain.Channels;
using VideoStream.Domain.Contents;

namespace VideoStream.InfraStructure.Persistence;

public  sealed class VideoStreamDbContext : DbContext
{
    public VideoStreamDbContext(DbContextOptions<VideoStreamDbContext> options) 
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMembership> WorkspaceMemberships => Set<WorkspaceMembership>();
    public DbSet<Channel> Channels => Set<Channel>();
    public DbSet<Content> Contents => Set<Content>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<ChannelContent> ChannelContents => Set<ChannelContent>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Entity configurations will be added here.
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(VideoStreamDbContext).Assembly);
    }
}