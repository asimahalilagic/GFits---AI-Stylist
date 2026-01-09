using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// EF Core-based outfit recommendation repository.
/// </summary>
public sealed class EfOutfitRecommendationRepository : IOutfitRecommendationRepository
{
    private readonly GFitsDbContext _dbContext;

    public EfOutfitRecommendationRepository(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task SaveAsync(OutfitRecommendation recommendation, CancellationToken cancellationToken = default)
    {
        if (recommendation is null) throw new ArgumentNullException(nameof(recommendation));

        await _dbContext.OutfitRecommendations.AddAsync(recommendation, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyCollection<OutfitRecommendation>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.OutfitRecommendations
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<OutfitRecommendation?> GetByIdAsync(Guid recommendationId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.OutfitRecommendations
            .FirstOrDefaultAsync(r => r.Id == recommendationId, cancellationToken)
            .ConfigureAwait(false);
    }
}



