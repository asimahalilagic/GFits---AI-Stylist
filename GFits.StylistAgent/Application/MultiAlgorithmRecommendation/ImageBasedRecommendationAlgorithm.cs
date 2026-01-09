using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Image-based recommendation extracting dominant colors and garment type
/// from user-provided images to suggest matching items.
/// </summary>
public sealed class ImageBasedRecommendationAlgorithm : IRecommendationAlgorithm
{
    public string AlgorithmName => "Image-Based Analysis";
    public double Weight => 0.1; // Lower weight as it's optional/auxiliary

    public Task<RecommendationResult> ScoreProductsAsync(
        IReadOnlyList<Product> products,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {
        var scores = new Dictionary<Guid, ProductScore>();

        // Only process if image analysis results are available
        if (!context.ImageBasedRecommendation || context.ImageAnalysisResults == null || context.ImageAnalysisResults.Count == 0)
        {
            // Return neutral scores if no image data
            foreach (var product in products)
            {
                scores[product.Id] = new ProductScore(
                    product.Id,
                    0.5,
                    "No image analysis data available",
                    new Dictionary<string, object>
                    {
                        { "ImageAnalyzed", false }
                    });
            }
            return Task.FromResult(new RecommendationResult(AlgorithmName, scores, Weight));
        }

        // Extract image analysis results
        var dominantColors = ExtractDominantColors(context.ImageAnalysisResults);
        var garmentType = ExtractGarmentType(context.ImageAnalysisResults);
        var imageStyle = ExtractStyleFromImage(context.ImageAnalysisResults);

        foreach (var product in products)
        {
            var (score, explanation) = ScoreProductFromImage(
                product,
                dominantColors,
                garmentType,
                imageStyle);

            scores[product.Id] = new ProductScore(
                product.Id,
                score,
                explanation,
                new Dictionary<string, object>
                {
                    { "ImageAnalyzed", true },
                    { "DetectedColors", dominantColors },
                    { "DetectedGarmentType", garmentType ?? (object)"Unknown" },
                    { "DetectedStyle", imageStyle ?? (object)"Unknown" },
                    { "ColorMatchScore", CalculateColorMatch(product, dominantColors) },
                    { "CategoryMatchScore", CalculateCategoryMatch(product, garmentType) }
                });
        }

        return Task.FromResult(new RecommendationResult(AlgorithmName, scores, Weight));
    }

    private List<string> ExtractDominantColors(Dictionary<string, object> analysisResults)
    {
        var colors = new List<string>();

        if (analysisResults.TryGetValue("dominantColors", out var colorsObj))
        {
            if (colorsObj is List<string> colorList)
                colors.AddRange(colorList);
            else if (colorsObj is string colorStr)
                colors.AddRange(colorStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        if (analysisResults.TryGetValue("primaryColor", out var primaryColor))
        {
            if (primaryColor is string primaryStr && !colors.Contains(primaryStr, StringComparer.OrdinalIgnoreCase))
                colors.Insert(0, primaryStr);
        }

        return colors.Select(c => NormalizeColor(c)).ToList();
    }

    private string? ExtractGarmentType(Dictionary<string, object> analysisResults)
    {
        if (analysisResults.TryGetValue("garmentType", out var typeObj))
            return typeObj?.ToString();

        if (analysisResults.TryGetValue("category", out var categoryObj))
            return categoryObj?.ToString();

        if (analysisResults.TryGetValue("detectedItem", out var itemObj))
            return itemObj?.ToString();

        return null;
    }

    private string? ExtractStyleFromImage(Dictionary<string, object> analysisResults)
    {
        if (analysisResults.TryGetValue("style", out var styleObj))
            return styleObj?.ToString();

        if (analysisResults.TryGetValue("fashionStyle", out var fashionStyleObj))
            return fashionStyleObj?.ToString();

        return null;
    }

    private (double score, string explanation) ScoreProductFromImage(
        Product product,
        List<string> dominantColors,
        string? garmentType,
        string? imageStyle)
    {
        double score = 0.0;
        var reasons = new List<string>();
        int factors = 0;

        // Color matching
        if (dominantColors.Count > 0)
        {
            var colorMatch = CalculateColorMatch(product, dominantColors);
            score += colorMatch;
            factors++;
            
            if (colorMatch >= 0.7)
            {
                var matchingColors = product.Colors
                    .Where(c => dominantColors.Any(dc => 
                        c.Name.Equals(dc, StringComparison.OrdinalIgnoreCase) ||
                        IsColorSimilar(c.Name, dc)))
                    .Select(c => c.Name)
                    .Take(2);
                
                if (matchingColors.Any())
                    reasons.Add($"Matches image colors: {string.Join(", ", matchingColors)}");
            }
        }

        // Category/garment type matching
        if (!string.IsNullOrWhiteSpace(garmentType))
        {
            var categoryMatch = CalculateCategoryMatch(product, garmentType);
            score += categoryMatch;
            factors++;

            if (categoryMatch >= 0.8)
                reasons.Add($"Similar garment type: {garmentType}");
            else if (categoryMatch >= 0.5)
                reasons.Add($"Compatible with detected {garmentType}");
        }

        // Style matching
        if (!string.IsNullOrWhiteSpace(imageStyle))
        {
            var styleMatch = product.StyleTags.Any(t => 
                t.Value.Equals(imageStyle, StringComparison.OrdinalIgnoreCase) ||
                imageStyle.Contains(t.Value, StringComparison.OrdinalIgnoreCase));
            
            score += styleMatch ? 0.8 : 0.5;
            factors++;

            if (styleMatch)
                reasons.Add($"Matches detected style: {imageStyle}");
        }

        var finalScore = factors > 0 ? score / factors : 0.5;
        var explanation = reasons.Count > 0
            ? $"Image analysis: {string.Join(". ", reasons)}"
            : "Product matches some attributes from the uploaded image";

        return (finalScore, explanation);
    }

    private double CalculateColorMatch(Product product, List<string> dominantColors)
    {
        if (dominantColors.Count == 0) return 0.5;

        var productColors = product.Colors.Select(c => NormalizeColor(c.Name)).ToList();
        var matches = 0;

        foreach (var imageColor in dominantColors)
        {
            if (productColors.Any(pc => 
                pc.Equals(imageColor, StringComparison.OrdinalIgnoreCase) ||
                IsColorSimilar(pc, imageColor)))
            {
                matches++;
            }
        }

        return (double)matches / Math.Max(dominantColors.Count, 1);
    }

    private double CalculateCategoryMatch(Product product, string? detectedType)
    {
        if (string.IsNullOrWhiteSpace(detectedType)) return 0.5;

        var detected = detectedType.ToLowerInvariant();
        var productCategory = product.Category.ToLowerInvariant();

        // Exact match
        if (productCategory.Contains(detected) || detected.Contains(productCategory))
            return 1.0;

        // Category mappings
        var categoryMappings = new Dictionary<string, string[]>
        {
            { "shirt", new[] { "tops", "blouse", "shirt" } },
            { "pants", new[] { "bottoms", "trousers", "jeans" } },
            { "dress", new[] { "dresses", "gown" } },
            { "jacket", new[] { "outerwear", "coat", "blazer" } },
            { "shoes", new[] { "shoes", "footwear", "sneakers", "boots" } },
            { "top", new[] { "tops", "shirt", "blouse", "t-shirt" } },
            { "bottom", new[] { "bottoms", "pants", "skirt" } }
        };

        foreach (var mapping in categoryMappings)
        {
            if (detected.Contains(mapping.Key))
            {
                if (mapping.Value.Any(cat => productCategory.Contains(cat)))
                    return 0.9;
            }
        }

        return 0.3; // Low match
    }

    private bool IsColorSimilar(string color1, string color2)
    {
        var color1Norm = NormalizeColor(color1);
        var color2Norm = NormalizeColor(color2);

        // Check if one contains the other (e.g., "dark blue" contains "blue")
        if (color1Norm.Contains(color2Norm) || color2Norm.Contains(color1Norm))
            return true;

        // Color family similarities
        var similarGroups = new[]
        {
            new[] { "blue", "navy", "cyan", "aqua" },
            new[] { "red", "pink", "rose", "coral" },
            new[] { "green", "mint", "emerald", "lime" },
            new[] { "yellow", "gold", "amber", "cream" },
            new[] { "purple", "violet", "lavender", "plum" },
            new[] { "brown", "tan", "beige", "khaki", "camel" },
            new[] { "gray", "grey", "charcoal", "silver" },
            new[] { "black", "charcoal", "navy" },
            new[] { "white", "cream", "ivory", "beige" }
        };

        foreach (var group in similarGroups)
        {
            if (group.Contains(color1Norm) && group.Contains(color2Norm))
                return true;
        }

        return false;
    }

    private string NormalizeColor(string colorName)
    {
        return colorName.ToLowerInvariant().Trim();
    }
}
