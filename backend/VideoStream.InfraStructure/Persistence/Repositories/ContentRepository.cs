using VideoStream.Application.Contents;
using Microsoft.EntityFrameworkCore;
using VideoStream.Domain.Contents;

namespace VideoStream.InfraStructure.Persistence.Repositories;

public sealed class ContentRepository : IContentRepository
{
    private readonly VideoStreamDbContext _dbContext;

    public ContentRepository(VideoStreamDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Content?> GetByIdAsync(
        Guid contentId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Contents
            .FirstOrDefaultAsync(
                content => content.Id == contentId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Content>> GetByWorkspaceAsync(
        Guid workspaceId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {

        if (workspaceId == Guid.Empty)
            throw new ArgumentException(
                "Workspace ID cannot be empty.",
                nameof(workspaceId));

        if (skip < 0)
            throw new ArgumentOutOfRangeException(nameof(skip));

        if (take <= 0)
            throw new ArgumentOutOfRangeException(nameof(take));
                
        return await _dbContext.Contents
            .AsNoTracking()
            .Where(content => content.WorkspaceId == workspaceId)
            .OrderByDescending(content => content.CreatedAtUtc)
            .ThenBy(content => content.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Content content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        await _dbContext.Contents.AddAsync(
            content,
            cancellationToken);
    }

    public void Update(Content content)
    {
        ArgumentNullException.ThrowIfNull(content);

        _dbContext.Contents.Update(content);
    }
}
