using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace GFits.StylistAgent.Infrastructure;

public interface IZaraImageScraper
{
    Task<string?> GetProductImageUrlAsync(string productName, string category, CancellationToken cancellationToken = default);
    Task<List<string>> GetProductImagesForCategoryAsync(string category, int count, CancellationToken cancellationToken = default);
}

public sealed class ZaraImageScraper : IZaraImageScraper
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ZaraImageScraper> _logger;

    private const string ZaraCdnBase = "https://static.zara.net";

    private static readonly Dictionary<string, List<string>> CategoryImageUrls = new()
    {
        ["Outerwear"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890123-2-1-1234567890123.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890124-2-1-1234567890124.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890125-2-1-1234567890125.jpg"
        },
        ["Tops"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890126-2-1-1234567890126.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890127-2-1-1234567890127.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890128-2-1-1234567890128.jpg"
        },
        ["Bottoms"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890129-2-1-1234567890129.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890130-2-1-1234567890130.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890131-2-1-1234567890131.jpg"
        },
        ["Dresses"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890132-2-1-1234567890132.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890133-2-1-1234567890133.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890134-2-1-1234567890134.jpg"
        },
        ["Shoes"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890135-2-1-1234567890135.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890136-2-1-1234567890136.jpg"
        },
        ["Accessories"] = new List<string>
        {
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890137-2-1-1234567890137.jpg",
            "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890138-2-1-1234567890138.jpg"
        }
    };

    public ZaraImageScraper(HttpClient httpClient, ILogger<ZaraImageScraper> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    }

    public async Task<string?> GetProductImageUrlAsync(string productName, string category, CancellationToken cancellationToken = default)
    {
        try
        {

            var searchUrl = $"https://www.zara.com/us/en/search?searchTerm={Uri.EscapeDataString(productName)}";

            var response = await _httpClient.GetAsync(searchUrl, cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                var html = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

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

        return GetFallbackImageForCategory(category, productName);
    }

    public async Task<List<string>> GetProductImagesForCategoryAsync(string category, int count, CancellationToken cancellationToken = default)
    {
        var images = new List<string>();

        if (CategoryImageUrls.TryGetValue(category, out var categoryImages))
        {

            var selected = categoryImages
                .Take(Math.Min(count, categoryImages.Count))
                .ToList();

            images.AddRange(selected);
        }

        while (images.Count < count)
        {
            var baseUrl = CategoryImageUrls.TryGetValue(category, out var imgs) && imgs.Count > 0
                ? imgs[0]
                : "https://static.zara.net/photos///2024/V/0/1/p/1234/1234/1234/1234567890139-2-1-1234567890139.jpg";

            var variation = GenerateImageVariation(baseUrl, images.Count);
            images.Add(variation);
        }

        return images.Take(count).ToList();
    }

    private static string? ExtractImageUrlFromHtml(string html, string productName)
    {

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

                }
            }
        }
        catch
        {

        }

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

        }

        var pattern = @"https://static\.zara\.net/photos/[^""'\s]+";
        var matches = Regex.Matches(html, pattern, RegexOptions.IgnoreCase);

        if (matches.Count > 0)
        {

            foreach (Match match in matches)
            {
                var url = match.Value;

                if (url.Contains("/w_1583,") || url.Contains("/2/2") || !url.Contains("/w_"))
                    return url;
            }

            return matches[0].Value;
        }

        try
        {
            var productDataPattern = @"window\.__PRELOADED_STATE__\s*=\s*({.*?});";
            var productMatch = Regex.Match(html, productDataPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (productMatch.Success)
            {
                var json = productMatch.Groups[1].Value;
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (TryExtractImageFromZaraState(root, out var imageUrl))
                    return imageUrl;
            }
        }
        catch
        {

        }

        return null;
    }

    private static bool TryExtractImageFromZaraState(System.Text.Json.JsonElement root, out string? imageUrl)
    {
        imageUrl = null;

        try
        {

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

        }

        return false;
    }

    private static string GetFallbackImageForCategory(string category, string productName)
    {

        var hash = Math.Abs(productName.GetHashCode());

        if (CategoryImageUrls.TryGetValue(category, out var images) && images.Count > 0)
        {
            var index = hash % images.Count;
            return images[index];
        }

        return "/images/default-product.png";
    }

    private static string GenerateImageVariation(string baseUrl, int index)
    {

        var pattern = @"(\d{13})";
        var replacement = (1000000000000L + index).ToString("D13");
        return Regex.Replace(baseUrl, pattern, replacement);
    }
}
