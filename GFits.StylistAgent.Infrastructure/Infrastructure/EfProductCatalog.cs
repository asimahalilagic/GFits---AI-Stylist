using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// EF Core-based product catalog.
/// </summary>
public sealed class EfProductCatalog : IProductCatalog
{
    private readonly GFitsDbContext _dbContext;

    public EfProductCatalog(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IReadOnlyCollection<Product>> GetAvailableProductsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return products;
    }

    public async Task AddProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        await _dbContext.Products.AddAsync(product, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<Product?> GetProductByIdAsync(Guid productId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && p.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }
}



