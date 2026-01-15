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

    private const string ZaraCdnBase = "https:

    private static readonly Dictionary<string, List<string>> CategoryImageUrls = new()
    {
        ["Outerwear"] = new List<string>
        {
            "https:
            "https:
            "https:
        },
        ["Tops"] = new List<string>
        {
            "https:
            "https:
            "https:
        },
        ["Bottoms"] = new List<string>
        {
            "https:
            "https:
            "https:
        },
        ["Dresses"] = new List<string>
        {
            "https:
            "https:
            "https:
        },
        ["Shoes"] = new List<string>
        {
            "https:
            "https:
        },
        ["Accessories"] = new List<string>
        {
            "https:
            "https:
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

            var searchUrl = $"https:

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
                : "https:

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

        var pattern = @"https:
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
