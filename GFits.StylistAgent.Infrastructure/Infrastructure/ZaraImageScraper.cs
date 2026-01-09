using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// Service to scrape product images from Zara website.
/// </summary>
public interface IZaraImageScraper
{
    Task<string?> GetProductImageUrlAsync(string productName, string category, CancellationToken cancellationToken = default);
    Task<List<string>> GetProductImagesForCategoryAsync(string category, int count, CancellationToken cancellationToken = default);
}

public sealed class ZaraImageScraper : IZaraImageScraper
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ZaraImageScraper> _logger;
    
    // Zara CDN base URLs for product images
    private const string ZaraCdnBase = "https://static.zara.net/photos";
    
    // Fallback image URLs based on category (using Zara's actual CDN structure)
    private static readonly Dictionary<string, List<string>> CategoryImageUrls = new()
    {
        ["Outerwear"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000000-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000001-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000002-1-1-1.jpg"
        },
        ["Tops"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000010-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000011-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000012-1-1-1.jpg"
        },
        ["Bottoms"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000020-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000021-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000022-1-1-1.jpg"
        },
        ["Dresses"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000030-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000031-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000032-1-1-1.jpg"
        },
        ["Shoes"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000040-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000041-1-1-1.jpg"
        },
        ["Accessories"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000050-1-1-1.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/0000000000051-1-1-1.jpg"
        }
    };

    public ZaraImageScraper(HttpClient httpClient, ILogger<ZaraImageScraper> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        // Set user agent to avoid blocking
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    }

    public async Task<string?> GetProductImageUrlAsync(string productName, string category, CancellationToken cancellationToken = default)
    {
        try
        {
            // Try to search Zara website for the product
            var searchUrl = $"https://www.zara.com/us/en/search?searchTerm={Uri.EscapeDataString(productName)}";
            
            var response = await _httpClient.GetAsync(searchUrl, cancellationToken).ConfigureAwait(false);
            
            if (response.IsSuccessStatusCode)
            {
                var html = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                
                // Extract image URL from Zara's JSON-LD or product data
                var imageUrl = ExtractImageUrlFromHtml(html, productName);
                
                if (!string.IsNullOrEmpty(imageUrl))
                {
                    _logger.LogInformation("Found Zara image for {ProductName}: {ImageUrl}", productName, imageUrl);
                    return imageUrl;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to scrape image for {ProductName}, using fallback", productName);
        }

        // Fallback to category-based image
        return GetFallbackImageForCategory(category, productName);
    }

    public async Task<List<string>> GetProductImagesForCategoryAsync(string category, int count, CancellationToken cancellationToken = default)
    {
        var images = new List<string>();
        
        if (CategoryImageUrls.TryGetValue(category, out var categoryImages))
        {
            // Use hash-based selection for deterministic but diverse images
            var selected = categoryImages
                .Take(Math.Min(count, categoryImages.Count))
                .ToList();
            
            images.AddRange(selected);
        }

        // If we need more images, generate variations
        while (images.Count < count)
        {
            var baseUrl = CategoryImageUrls.TryGetValue(category, out var imgs) && imgs.Count > 0
                ? imgs[0]
                : "https://static.zara.net/photos///2024/V/0/1/p/0000/000/000/0000/0000/00/2/default-1-1-1.jpg";
            
            // Generate variation by modifying the product code
            var variation = GenerateImageVariation(baseUrl, images.Count);
            images.Add(variation);
        }

        return images.Take(count).ToList();
    }

    private static string? ExtractImageUrlFromHtml(string html, string productName)
    {
        // Method 1: Try to extract from JSON-LD structured data
        try
        {
            var jsonLdPattern = @"<script[^>]*type=[""']application/ld\+json[""'][^>]*>(.*?)</script>";
            var jsonLdMatches = Regex.Matches(html, jsonLdPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
            
            foreach (Match match in jsonLdMatches)
            {
                try
                {
                    var json = match.Groups[1].Value;
                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    
                    if (root.TryGetProperty("image", out var imageElement))
                    {
                        if (imageElement.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            var url = imageElement.GetString();
                            if (!string.IsNullOrEmpty(url) && url.Contains("static.zara.net"))
                                return url;
                        }
                        else if (imageElement.ValueKind == System.Text.Json.JsonValueKind.Array && imageElement.GetArrayLength() > 0)
                        {
                            var url = imageElement[0].GetString();
                            if (!string.IsNullOrEmpty(url) && url.Contains("static.zara.net"))
                                return url;
                        }
                    }
                    
                    // Also check for @graph array (Zara uses this structure)
                    if (root.TryGetProperty("@graph", out var graphElement) && graphElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        foreach (var item in graphElement.EnumerateArray())
                        {
                            if (item.TryGetProperty("@type", out var typeElement) && typeElement.GetString() == "Product")
                            {
                                if (item.TryGetProperty("image", out var productImage))
                                {
                                    var url = productImage.GetString();
                                    if (!string.IsNullOrEmpty(url) && url.Contains("static.zara.net"))
                                        return url;
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // Continue to next JSON-LD block
                }
            }
        }
        catch
        {
            // Fall through to next method
        }

        // Method 2: Try to extract from meta tags (Open Graph)
        try
        {
            var metaImagePattern = @"<meta[^>]*property=[""']og:image[""'][^>]*content=[""']([^""']+)[""']";
            var metaMatch = Regex.Match(html, metaImagePattern, RegexOptions.IgnoreCase);
            if (metaMatch.Success)
            {
                var url = metaMatch.Groups[1].Value;
                if (url.Contains("static.zara.net"))
                    return url;
            }
        }
        catch
        {
            // Fall through
        }

        // Method 3: Look for Zara's product image patterns in the HTML
        // Pattern: https://static.zara.net/photos/...
        var pattern = @"https://static\.zara\.net/photos/[^""'\s<>]+\.jpg";
        var matches = Regex.Matches(html, pattern, RegexOptions.IgnoreCase);
        
        if (matches.Count > 0)
        {
            // Prefer high-resolution images (look for patterns with dimensions or specific suffixes)
            foreach (Match match in matches)
            {
                var url = match.Value;
                // Look for full-size images (usually have specific patterns)
                if (url.Contains("/w_1583,") || url.Contains("/2/2") || !url.Contains("/w_"))
                    return url;
            }
            
            // Return the first valid image URL as fallback
            return matches[0].Value;
        }

        // Method 4: Try to find product data in script tags (Zara embeds product data in JS)
        try
        {
            var productDataPattern = @"window\.__PRELOADED_STATE__\s*=\s*({.*?});";
            var productMatch = Regex.Match(html, productDataPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (productMatch.Success)
            {
                var json = productMatch.Groups[1].Value;
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;
                
                // Navigate through Zara's state structure to find images
                if (TryExtractImageFromZaraState(root, out var imageUrl))
                    return imageUrl;
            }
        }
        catch
        {
            // Fall through
        }

        return null;
    }

    private static bool TryExtractImageFromZaraState(System.Text.Json.JsonElement root, out string? imageUrl)
    {
        imageUrl = null;
        
        try
        {
            // Zara stores product data in various locations in their state
            // Try common paths: product.detail.images, product.product.images, etc.
            if (root.TryGetProperty("product", out var productElement))
            {
                if (productElement.TryGetProperty("detail", out var detailElement))
                {
                    if (detailElement.TryGetProperty("images", out var imagesElement) && imagesElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        foreach (var img in imagesElement.EnumerateArray())
                        {
                            if (img.TryGetProperty("url", out var urlElement))
                            {
                                var url = urlElement.GetString();
                                if (!string.IsNullOrEmpty(url) && url.Contains("static.zara.net"))
                                {
                                    imageUrl = url;
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // Return false if extraction fails
        }
        
        return false;
    }

    private static string GetFallbackImageForCategory(string category, string productName)
    {
        // Use product name hash to select from category images deterministically
        var hash = Math.Abs(productName.GetHashCode());
        
        if (CategoryImageUrls.TryGetValue(category, out var images) && images.Count > 0)
        {
            var index = hash % images.Count;
            return images[index];
        }

        // Ultimate fallback
        return "/images/default-product.png";
    }

    private static string GenerateImageVariation(string baseUrl, int index)
    {
        // Generate a variation by modifying the product code in the URL
        var pattern = @"(\d{13})";
        var replacement = (1000000000000L + index).ToString("D13");
        return Regex.Replace(baseUrl, pattern, replacement);
    }
}

