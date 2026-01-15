using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GFits.StylistAgent.Tests.Integration;

public class ProductImportIntegrationTests
{
    [Fact]
    public async Task EnsureProductsImportedAsync_ShouldImportProductsFromAllSources()
    {

        var options = new DbContextOptionsBuilder<GFitsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new GFitsDbContext(options);

        var zaraImporter = new ZaraProductImportSource(dbContext);
        var hmImporter = new HMProductImportSource(dbContext);
        var mangoImporter = new MangoProductImportSource(dbContext);

        var importService = new ProductImportService(new IProductImportSource[]
        {
            zaraImporter,
            hmImporter,
            mangoImporter
        });

        await importService.EnsureProductsImportedAsync();

        var allProducts = await dbContext.Products.ToListAsync();

        Assert.Contains(allProducts, p => p.Brand == "Zara");
        Assert.Contains(allProducts, p => p.Brand == "H&M");
        Assert.Contains(allProducts, p => p.Brand == "Mango");

        Assert.True(allProducts.Count >= 9, $"Expected at least 9 products, but found {allProducts.Count}.");
    }
}
