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
            
            // Set headers to mimic a browser request
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            _httpClient.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/webp,*/*;q=0.8");
            _httpClient.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.5");
        }

        public async Task<Product?> ScrapeAsync(string url, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Scraping Zara URL: {Url}", url);

            try
            {
                // Fetch the product page
                var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Failed to fetch Zara URL {Url}: {StatusCode}", url, response.StatusCode);
                    return await CreateFallbackProduct(url, cancellationToken).ConfigureAwait(false);
                }

                var html = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                
                // Extract product information from HTML
                var productInfo = ExtractProductInfo(html, url);
                
                // If we found valid product info, return it
                if (productInfo != null && !string.IsNullOrEmpty(productInfo.Name))
                {
                    return productInfo;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error scraping Zara URL: {Url}", url);
            }

            // Fallback to basic product info
            return await CreateFallbackProduct(url, cancellationToken).ConfigureAwait(false);
        }

        private Product? ExtractProductInfo(string html, string url)
        {
            try
            {
                // Try to extract JSON-LD structured data
                var jsonLdPattern = @"<script[^>]*type=[""']application/ld\+json[""'][^>]*>(.*?)</script>";
                var jsonLdMatches = Regex.Matches(html, jsonLdPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
                
                string? name = null;
                string? category = null;
                string? imageUrl = null;
                var colors = new List<string>();
                
                // Parse JSON-LD
                foreach (Match match in jsonLdMatches)
                {
                    try
                    {
                        var json = match.Groups[1].Value;
                        using var doc = JsonDocument.Parse(json);
                        var root = doc.RootElement;
                        
                        if (root.TryGetProperty("name", out var nameElement))
                            name = nameElement.GetString();
                        
                        if (root.TryGetProperty("image", out var imageElement))
                        {
                            if (imageElement.ValueKind == JsonValueKind.String)
                                imageUrl = imageElement.GetString();
                            else if (imageElement.ValueKind == JsonValueKind.Array && imageElement.GetArrayLength() > 0)
                                imageUrl = imageElement[0].GetString();
                        }
                        
                        if (root.TryGetProperty("category", out var categoryElement))
                            category = categoryElement.GetString();
                    }
                    catch
                    {
                        // Continue trying other JSON-LD blocks
                    }
                }
                
                // Try to extract from meta tags
                if (string.IsNullOrEmpty(name))
                {
                    var metaTitlePattern = @"<meta[^>]*property=[""']og:title[""'][^>]*content=[""']([^""']+)[""']";
                    var metaTitleMatch = Regex.Match(html, metaTitlePattern, RegexOptions.IgnoreCase);
                    if (metaTitleMatch.Success)
                        name = metaTitleMatch.Groups[1].Value;
                }
                
                // Try to extract image from meta tags
                if (string.IsNullOrEmpty(imageUrl))
                {
                    var metaImagePattern = @"<meta[^>]*property=[""']og:image[""'][^>]*content=[""']([^""']+)[""']";
                    var metaImageMatch = Regex.Match(html, metaImagePattern, RegexOptions.IgnoreCase);
                    if (metaImageMatch.Success)
                        imageUrl = metaImageMatch.Groups[1].Value;
                }
                
                // Try to extract Zara product images directly from their CDN
                if (string.IsNullOrEmpty(imageUrl))
                {
                    var zaraImagePattern = @"https://static\.zara\.net/photos/[^""'\s<>]+\.jpg";
                    var imageMatches = Regex.Matches(html, zaraImagePattern, RegexOptions.IgnoreCase);
                    if (imageMatches.Count > 0)
                    {
                        // Get the highest resolution image (usually the first one or one with specific pattern)
                        imageUrl = imageMatches[0].Value;
                        // Clean up the URL to get full-size image
                        imageUrl = imageUrl.Replace("/w_", "/w_1583,").Replace("/h_", "/h_2374,");
                    }
                }
                
                // Determine category from URL or name
                if (string.IsNullOrEmpty(category))
                {
                    category = InferCategory(url, name);
                }
                
                // Extract colors if available
                var colorPattern = @"<meta[^>]*name=[""']color[""'][^>]*content=[""']([^""']+)[""']";
                var colorMatch = Regex.Match(html, colorPattern, RegexOptions.IgnoreCase);
                if (colorMatch.Success)
                {
                    colors.Add(colorMatch.Groups[1].Value);
                }
                
                if (colors.Count == 0)
                {
                    colors.Add("White"); // Default color
                }
                
                if (!string.IsNullOrEmpty(name))
                {
                    // DISABLED: Products must be added manually by users with their UserId.
                    // This method should not be used for automatic product creation.
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error extracting product info from HTML");
            }
            
            return null;
        }

        private string InferCategory(string url, string? name)
        {
            var urlLower = url.ToLowerInvariant();
            var nameLower = name?.ToLowerInvariant() ?? "";
            
            if (urlLower.Contains("dress") || nameLower.Contains("dress"))
                return "Dresses";
            if (urlLower.Contains("jacket") || urlLower.Contains("coat") || nameLower.Contains("jacket") || nameLower.Contains("coat"))
                return "Outerwear";
            if (urlLower.Contains("trouser") || urlLower.Contains("pant") || urlLower.Contains("jean") || nameLower.Contains("trouser") || nameLower.Contains("pant") || nameLower.Contains("jean"))
                return "Bottoms";
            if (urlLower.Contains("shoe") || urlLower.Contains("boot") || urlLower.Contains("sneaker") || nameLower.Contains("shoe") || nameLower.Contains("boot") || nameLower.Contains("sneaker"))
                return "Shoes";
            if (urlLower.Contains("bag") || urlLower.Contains("accessory") || nameLower.Contains("bag") || nameLower.Contains("accessory"))
                return "Accessories";
            
            return "Tops"; // Default
        }

        private Task<Product> CreateFallbackProduct(string url, CancellationToken cancellationToken)
        {
            // Extract basic info from URL
            var urlLower = url.ToLowerInvariant();
            string name = "Imported Zara Item";
            string category = InferCategory(url, null);
            
            if (urlLower.Contains("shirt"))
                name = "Zara Oxford Shirt";
            else if (urlLower.Contains("dress"))
                name = "Zara Midi Dress";
            else if (urlLower.Contains("jacket"))
                name = "Zara Jacket";
            
            // DISABLED: Products must be added manually by users with their UserId.
            return Task.FromResult<Product?>(null);
        }
    }
}
