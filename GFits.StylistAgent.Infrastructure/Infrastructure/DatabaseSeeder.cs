using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// Seeds the database with deterministic sample data for development and testing.
/// </summary>
public sealed class DatabaseSeeder
{
    private readonly GFitsDbContext _dbContext;

    public DatabaseSeeder(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // DISABLED: Products are now user-specific and must be added manually by each user.
        // No automatic seeding of products - users create their own product catalog.
        // Only seed when database is empty.
        // if (await _dbContext.Products.AnyAsync(cancellationToken).ConfigureAwait(false))
        // {
        //     return;
        // }
        // 
        // var products = CreateSampleProducts();
        // 
        // await _dbContext.Products.AddRangeAsync(products, cancellationToken).ConfigureAwait(false);
        // await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    // REMOVED: CreateSampleProducts() - Products must be created by users with their UserId
    // private static IReadOnlyCollection<Product> CreateSampleProducts() { ... }
}



