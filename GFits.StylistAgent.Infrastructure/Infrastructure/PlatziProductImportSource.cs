using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GFits.StylistAgent.Infrastructure;

public sealed class PlatziProductImportSource : IProductImportSource
{
    private readonly GFitsDbContext _dbContext;
    private readonly HttpClient _httpClient;
    private readonly ILogger<PlatziProductImportSource> _logger;
    private const string ApiBaseUrl = "https://api.escuelajs.co/api/v1";

    public string Name => "Platzi Fake Store";

    public PlatziProductImportSource(GFitsDbContext dbContext, HttpClient httpClient, ILogger<PlatziProductImportSource> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task ImportAsync(CancellationToken cancellationToken = default)
    {

        await Task.CompletedTask;

    }

    private class PlatziProduct
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Description { get; set; } = string.Empty;
        public List<string> Images { get; set; } = new();
        public PlatziCategory? Category { get; set; }
    }

    private class PlatziCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
    }
}
