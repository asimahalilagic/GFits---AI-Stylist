using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

public sealed class MangoProductImportSource : IProductImportSource
{
    private readonly GFitsDbContext _dbContext;

    public string Name => "Mango";

    public MangoProductImportSource(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task ImportAsync(CancellationToken cancellationToken = default)
    {

        return;

    }
}
