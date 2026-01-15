using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

public sealed class EfProductCatalog : IProductCatalog
{
    private readonly GFitsDbContext _dbContext;

    public EfProductCatalog(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IReadOnlyCollection<Product>> GetAvailableProductsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            System.Console.WriteLine($"[EF PRODUCT CATALOG] GetAvailableProductsAsync called for userId: {userId}");

            try
            {
                var productCount = await _dbContext.Products.CountAsync(cancellationToken).ConfigureAwait(false);
                System.Console.WriteLine($"[EF PRODUCT CATALOG] Total products in database: {productCount}");
            }
            catch (Exception countEx)
            {
                System.Console.WriteLine($"[EF PRODUCT CATALOG] Error counting products: {countEx.Message}");

            }

            System.Console.WriteLine($"[EF PRODUCT CATALOG] Querying products for userId: {userId}");
            var products = await _dbContext.Products
                .Where(p => p.UserId == userId)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            System.Console.WriteLine($"[EF PRODUCT CATALOG] Found {products.Count} products for user {userId}");

            foreach (var product in products)
            {
                try
                {
                    var entry = _dbContext.Entry(product);
                    if (entry != null)
                    {
                        entry.State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                    }

                    System.Console.WriteLine($"[EF PRODUCT CATALOG] Product {product.Id}: Colors={product.Colors?.Count ?? 0}, StyleTags={product.StyleTags?.Count ?? 0}, TrendTags={product.TrendTags?.Count ?? 0}");
                }
                catch (Exception detachEx)
                {
                    System.Console.WriteLine($"[EF PRODUCT CATALOG] Error detaching product {product.Id}: {detachEx.Message}");

                }
            }

            return products;
        }
        catch (Microsoft.Data.Sqlite.SqliteException sqlEx)
        {
            System.Console.WriteLine($"[EF PRODUCT CATALOG] SQLite error: {sqlEx.Message}");
            System.Console.WriteLine($"[EF PRODUCT CATALOG] SQLite error code: {sqlEx.SqliteErrorCode}");
            System.Console.WriteLine($"[EF PRODUCT CATALOG] SQLite extended error code: {sqlEx.SqliteExtendedErrorCode}");

            if (sqlEx.Message.Contains("no such table") || sqlEx.Message.Contains("no such column"))
            {
                System.Console.WriteLine($"[EF PRODUCT CATALOG] Database schema issue detected. Returning empty list.");
                return new List<Product>();
            }

            throw;
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"[EF PRODUCT CATALOG] Error in GetAvailableProductsAsync: {ex.Message}");
            System.Console.WriteLine($"[EF PRODUCT CATALOG] Error type: {ex.GetType().Name}");
            System.Console.WriteLine($"[EF PRODUCT CATALOG] Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                System.Console.WriteLine($"[EF PRODUCT CATALOG] Inner exception: {ex.InnerException.Message}");
                System.Console.WriteLine($"[EF PRODUCT CATALOG] Inner exception type: {ex.InnerException.GetType().Name}");
            }
            throw;
        }
    }

    public async Task AddProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        await _dbContext.Products.AddAsync(product, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _dbContext.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(TRUNCATE);");
        }
        catch
        {

        }
    }

    public async Task<Product?> GetProductByIdAsync(Guid productId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && p.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }
}
