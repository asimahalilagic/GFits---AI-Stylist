using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;
using GFits.StylistAgent.Application;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// EF Core-based implementation of the outfit request queue.
/// Ensures that a queued request is claimed and marked as processing atomically
/// so that only one runner tick can process it.
/// </summary>
public sealed class EfOutfitRequestQueue : IOutfitRequestQueue
{
    private readonly GFitsDbContext _dbContext;

    public EfOutfitRequestQueue(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task EnqueueAsync(OutfitRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));

        await _dbContext.OutfitRequests.AddAsync(request, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<OutfitRequest?> DequeueNextQueuedAsync(CancellationToken cancellationToken = default)
    {
        // Use a transaction to claim a single queued request and mark it as processing.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        var request = await _dbContext.OutfitRequests
            .Where(r => r.Status == OutfitRequestStatus.Queued)
            .OrderBy(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (request is null)
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        request.MarkProcessing();

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return request;
    }

    public async Task UpdateAsync(OutfitRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));

        _dbContext.OutfitRequests.Update(request);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> GetQueuedCountAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.OutfitRequests
            .CountAsync(r => r.Status == OutfitRequestStatus.Queued, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<OutfitRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.OutfitRequests
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken)
            .ConfigureAwait(false);
    }
}



