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
/// EF Core-based saved outfit repository.
/// </summary>
public sealed class EfSavedOutfitRepository : ISavedOutfitRepository
{
    private readonly GFitsDbContext _dbContext;

    public EfSavedOutfitRepository(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task SaveAsync(SavedOutfit outfit, CancellationToken cancellationToken = default)
    {
        if (outfit is null) throw new ArgumentNullException(nameof(outfit));

        var existing = await _dbContext.SavedOutfits
            .FirstOrDefaultAsync(o => o.Id == outfit.Id, cancellationToken);

        if (existing != null)
        {
            _dbContext.SavedOutfits.Update(outfit);
        }
        else
        {
            await _dbContext.SavedOutfits.AddAsync(outfit, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<SavedOutfit?> GetByIdAsync(Guid outfitId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SavedOutfits
            .FirstOrDefaultAsync(o => o.Id == outfitId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SavedOutfit>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var outfits = await _dbContext.SavedOutfits
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.SavedAt)
            .ToListAsync(cancellationToken);

        return outfits;
    }

    public async Task DeleteAsync(Guid outfitId, CancellationToken cancellationToken = default)
    {
        var outfit = await _dbContext.SavedOutfits
            .FirstOrDefaultAsync(o => o.Id == outfitId, cancellationToken);

        if (outfit != null)
        {
            _dbContext.SavedOutfits.Remove(outfit);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
