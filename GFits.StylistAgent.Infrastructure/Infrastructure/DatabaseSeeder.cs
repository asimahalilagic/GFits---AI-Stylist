using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

public sealed class DatabaseSeeder
{
    private readonly GFitsDbContext _dbContext;

    public DatabaseSeeder(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {

    }

}
