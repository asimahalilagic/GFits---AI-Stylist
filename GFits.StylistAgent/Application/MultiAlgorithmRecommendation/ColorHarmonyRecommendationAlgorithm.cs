using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Color harmony evaluation scoring outfit combinations using neutral, complementary, and analogous color principles.
/// </summary>
public sealed class ColorHarmonyRecommendationAlgorithm : IRecommendationAlgorithm
{
    public string AlgorithmName => "Color Harmony";
    public double Weight => 0.35; // Increased weight for color-based recommendations

    public Task<RecommendationResult> ScoreProductsAsync(
        IReadOnlyList<Product> products,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {
        var scores = new Dictionary<Guid, ProductScore>();

        foreach (var product in products)
        {
            var (score, harmonyType, explanation) = EvaluateColorHarmony(product, seedProduct, userProfile);
            
            scores[product.Id] = new ProductScore(
                product.Id,
                score,
                explanation,
                new Dictionary<string, object>
                {
                    { "HarmonyType", harmonyType },
                    { "HarmonyScore", score },
                    { "ProductColors", product.Colors.Select(c => c.Name).ToList() },
                    { "SeedColors", seedProduct?.Colors.Select(c => c.Name).ToList() ?? new List<string>() }
                });
        }

        return Task.FromResult(new RecommendationResult(AlgorithmName, scores, Weight));
    }

    private (double score, string harmonyType, string explanation) EvaluateColorHarmony(
        Product product,
        Product? seedProduct,
        UserProfile? userProfile)
    {
        if (seedProduct == null)
        {
            // Without seed, evaluate based on user preferences or neutral score
            if (userProfile != null && userProfile.ColorPreferences.Count > 0)
            {
                var matchingColors = product.Colors
                    .Count(c => userProfile.ColorPreferences.Any(up => up.Name.Equals(c.Name, StringComparison.OrdinalIgnoreCase)));
                
                if (matchingColors > 0)
                {
                    return (0.7, "Preference Match", 
                        $"Matches your preferred color palette ({matchingColors} colors)");
                }
            }
            return (0.5, "Neutral", "No color harmony evaluation (no reference product)");
        }

        var productColors = product.Colors.Select(c => NormalizeColor(c.Name)).ToList();
        var seedColors = seedProduct.Colors.Select(c => NormalizeColor(c.Name)).ToList();

        // Check for neutral harmony (black, white, gray, beige, navy)
        var neutralColors = new[] { "black", "white", "gray", "grey", "beige", "navy", "khaki", "tan" };
        var hasNeutralProduct = productColors.Any(c => neutralColors.Contains(c));
        var hasNeutralSeed = seedColors.Any(c => neutralColors.Contains(c));

        if (hasNeutralProduct || hasNeutralSeed)
        {
            return (0.9, "Neutral Harmony",
                "Neutral color creates versatile harmony - works with any color palette");
        }

        // Check for complementary colors (opposite on color wheel)
        var complementaryPairs = GetComplementaryPairs();
        foreach (var productColor in productColors)
        {
            foreach (var seedColor in seedColors)
            {
                if (IsComplementary(productColor, seedColor, complementaryPairs))
                {
                    return (0.85, "Complementary",
                        $"Complementary colors: {GetColorDisplay(productColor)} and {GetColorDisplay(seedColor)} create vibrant contrast");
                }
            }
        }

        // Check for analogous colors (adjacent on color wheel)
        var analogousGroups = GetAnalogousGroups();
        foreach (var productColor in productColors)
        {
            foreach (var seedColor in seedColors)
            {
                if (IsAnalogous(productColor, seedColor, analogousGroups))
                {
                    return (0.8, "Analogous",
                        $"Analogous colors: {GetColorDisplay(productColor)} and {GetColorDisplay(seedColor)} create harmonious blend");
                }
            }
        }

        // Check for monochromatic (same color family)
        foreach (var productColor in productColors)
        {
            foreach (var seedColor in seedColors)
            {
                if (IsMonochromatic(productColor, seedColor))
                {
                    return (0.75, "Monochromatic",
                        $"Monochromatic: Both items share the {GetColorFamily(productColor)} color family");
                }
            }
        }

        // Check for similar saturation/brightness
        var saturationMatch = EvaluateSaturationMatch(productColors, seedColors);
        if (saturationMatch >= 0.7)
        {
            return (0.7, "Saturation Harmony",
                "Colors have compatible saturation levels for cohesive look");
        }

        // Default: colors might clash
        return (0.5, "Unknown",
            "Color combination requires careful styling to ensure harmony");
    }

    private string NormalizeColor(string colorName)
    {
        return colorName.ToLowerInvariant().Trim();
    }

    private string GetColorDisplay(string colorName)
    {
        // Capitalize first letter for display
        return char.ToUpper(colorName[0]) + colorName.Substring(1);
    }

    private Dictionary<string, string[]> GetComplementaryPairs()
    {
        return new Dictionary<string, string[]>
        {
            { "red", new[] { "green", "cyan" } },
            { "green", new[] { "red", "magenta" } },
            { "blue", new[] { "orange" } },
            { "orange", new[] { "blue" } },
            { "yellow", new[] { "purple", "violet" } },
            { "purple", new[] { "yellow" } },
            { "violet", new[] { "yellow" } },
            { "pink", new[] { "green", "mint" } },
            { "cyan", new[] { "red" } },
            { "magenta", new[] { "green" } }
        };
    }

    private bool IsComplementary(string color1, string color2, Dictionary<string, string[]> complementaryPairs)
    {
        if (complementaryPairs.TryGetValue(color1, out var complements))
            return complements.Contains(color2);
        
        if (complementaryPairs.TryGetValue(color2, out var complements2))
            return complements2.Contains(color1);
        
        return false;
    }

    private List<string[]> GetAnalogousGroups()
    {
        return new List<string[]>
        {
            new[] { "red", "orange", "pink" },
            new[] { "orange", "yellow", "red" },
            new[] { "yellow", "green", "orange" },
            new[] { "green", "blue", "yellow" },
            new[] { "blue", "purple", "green", "cyan" },
            new[] { "purple", "pink", "blue", "violet" },
            new[] { "pink", "red", "purple" },
            new[] { "brown", "orange", "red", "beige" },
            new[] { "navy", "blue", "purple" },
            new[] { "mint", "green", "cyan" }
        };
    }

    private bool IsAnalogous(string color1, string color2, List<string[]> analogousGroups)
    {
        foreach (var group in analogousGroups)
        {
            if (group.Contains(color1) && group.Contains(color2))
                return true;
        }
        return false;
    }

    private bool IsMonochromatic(string color1, string color2)
    {
        // Check if colors are in the same family (e.g., light blue, dark blue, navy)
        var colorFamilies = new Dictionary<string, string[]>
        {
            { "blue", new[] { "blue", "navy", "cyan", "aqua", "teal", "sky" } },
            { "red", new[] { "red", "burgundy", "maroon", "crimson", "rose" } },
            { "green", new[] { "green", "olive", "emerald", "mint", "lime", "sage" } },
            { "yellow", new[] { "yellow", "gold", "amber", "mustard", "cream" } },
            { "purple", new[] { "purple", "violet", "lavender", "plum", "mauve" } },
            { "orange", new[] { "orange", "coral", "peach", "rust", "terracotta" } },
            { "pink", new[] { "pink", "rose", "salmon", "magenta", "fuchsia" } },
            { "brown", new[] { "brown", "tan", "beige", "khaki", "camel", "taupe" } },
            { "gray", new[] { "gray", "grey", "charcoal", "silver", "slate" } }
        };

        foreach (var family in colorFamilies)
        {
            if (family.Value.Contains(color1) && family.Value.Contains(color2))
                return true;
        }

        return color1 == color2;
    }

    private string GetColorFamily(string color)
    {
        var families = new Dictionary<string, string[]>
        {
            { "Blue", new[] { "blue", "navy", "cyan", "aqua", "teal", "sky" } },
            { "Red", new[] { "red", "burgundy", "maroon", "crimson", "rose" } },
            { "Green", new[] { "green", "olive", "emerald", "mint", "lime", "sage" } },
            { "Yellow", new[] { "yellow", "gold", "amber", "mustard", "cream" } },
            { "Purple", new[] { "purple", "violet", "lavender", "plum", "mauve" } },
            { "Orange", new[] { "orange", "coral", "peach", "rust", "terracotta" } },
            { "Pink", new[] { "pink", "rose", "salmon", "magenta", "fuchsia" } },
            { "Brown", new[] { "brown", "tan", "beige", "khaki", "camel", "taupe" } },
            { "Gray", new[] { "gray", "grey", "charcoal", "silver", "slate" } }
        };

        foreach (var family in families)
        {
            if (family.Value.Contains(color))
                return family.Key;
        }

        return "Unknown";
    }

    private double EvaluateSaturationMatch(List<string> colors1, List<string> colors2)
    {
        // Simplified: bright colors go with bright, muted with muted
        var brightKeywords = new[] { "bright", "vivid", "neon", "electric", "vibrant" };
        var mutedKeywords = new[] { "muted", "pastel", "soft", "dusty", "washed" };
        var darkKeywords = new[] { "dark", "deep", "rich" };
        var lightKeywords = new[] { "light", "pale", "soft" };

        var hasBright1 = colors1.Any(c => brightKeywords.Any(k => c.Contains(k)));
        var hasBright2 = colors2.Any(c => brightKeywords.Any(k => c.Contains(k)));
        var hasMuted1 = colors1.Any(c => mutedKeywords.Any(k => c.Contains(k)));
        var hasMuted2 = colors2.Any(c => mutedKeywords.Any(k => c.Contains(k)));
        var hasDark1 = colors1.Any(c => darkKeywords.Any(k => c.Contains(k)));
        var hasDark2 = colors2.Any(c => darkKeywords.Any(k => c.Contains(k)));
        var hasLight1 = colors1.Any(c => lightKeywords.Any(k => c.Contains(k)));
        var hasLight2 = colors2.Any(c => lightKeywords.Any(k => c.Contains(k)));

        if ((hasBright1 && hasBright2) || (hasMuted1 && hasMuted2) || 
            (hasDark1 && hasDark2) || (hasLight1 && hasLight2))
            return 0.8;

        return 0.5;
    }
}
