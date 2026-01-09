using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

public sealed class EfWardrobeRepository : IWardrobeRepository
{
    private readonly GFitsDbContext _dbContext;

    public EfWardrobeRepository(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<WardrobeItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.WardrobeItems
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<WardrobeItem>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.WardrobeItems
            .Where(i => i.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(WardrobeItem item, CancellationToken cancellationToken = default)
    {
        _dbContext.WardrobeItems.Add(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(WardrobeItem item, CancellationToken cancellationToken = default)
    {
        _dbContext.WardrobeItems.Update(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await GetByIdAsync(id, cancellationToken);
        if (item != null)
        {
            _dbContext.WardrobeItems.Remove(item);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
