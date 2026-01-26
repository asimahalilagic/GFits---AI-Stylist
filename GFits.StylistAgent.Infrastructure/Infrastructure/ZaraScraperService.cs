using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.Extensions.Logging;

namespace GFits.StylistAgent.Infrastructure
{
    public class ZaraScraperService : IZaraScraperService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ZaraScraperService> _logger;

        public ZaraScraperService(HttpClient httpClient, ILogger<ZaraScraperService> logger)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            _httpClient.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/webp,*/*");
        }

        public async Task<Product?> ScrapeAsync(string url, CancellationToken cancellationToken = default)
        {
            return null;
        }
    }
}