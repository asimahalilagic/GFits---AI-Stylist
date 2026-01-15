using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

public sealed class ContentBasedRecommendationAlgorithm : IRecommendationAlgorithm
{
    public string AlgorithmName => "Content-Based Filtering";
    public double Weight => 0.3;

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
            var productScore = CalculateContentScore(product, seedProduct, userProfile, context);
            var explanation = BuildContentExplanation(product, seedProduct, userProfile, context, productScore);

            scores[product.Id] = new ProductScore(
                product.Id,
                productScore,
                explanation,
                new Dictionary<string, object>
                {
                    { "CategoryMatch", GetCategoryMatch(product, seedProduct) },
                    { "StyleMatch", GetStyleMatch(product, seedProduct, userProfile, context) },
                    { "ColorMatch", GetColorMatch(product, seedProduct, userProfile, context) },
                    { "SeasonMatch", GetSeasonMatch(product, context) }
                });
        }

        return Task.FromResult(new RecommendationResult(AlgorithmName, scores, Weight));
    }

    private double CalculateContentScore(
        Product product,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context)
    {
        double score = 0.0;
        double maxScore = 0.0;

        if (seedProduct != null)
        {
            var categoryScore = GetCategoryMatch(product, seedProduct);
            score += categoryScore * 0.2;
            maxScore += 0.2;
        }

        var styleScore = GetStyleMatch(product, seedProduct, userProfile, context);

        if (userProfile != null && userProfile.StylePreferences.Count > 0)
        {
            var userMatchBoost = GetUserPreferenceMatch(product, userProfile);
            styleScore = Math.Max(styleScore, userMatchBoost * 1.2);
        }
        score += styleScore * 0.35;
        maxScore += 0.35;

        var colorScore = GetColorMatch(product, seedProduct, userProfile, context);

        if (userProfile != null && userProfile.ColorPreferences.Count > 0)
        {
            var userColorMatch = GetUserColorMatch(product, userProfile);
            colorScore = Math.Max(colorScore, userColorMatch * 1.3);
        }
        score += colorScore * 0.3;
        maxScore += 0.3;

        var seasonScore = GetSeasonMatch(product, context);
        score += seasonScore * 0.15;
        maxScore += 0.15;

        return maxScore > 0 ? score / maxScore : 0.0;
    }

    private double GetCategoryMatch(Product product, Product? seedProduct)
    {
        if (seedProduct == null) return 0.5;

        var complementaryPairs = new Dictionary<string, string[]>
        {
            { "Tops", new[] { "Bottoms", "Outerwear" } },
            { "Bottoms", new[] { "Tops", "Outerwear" } },
            { "Dresses", new[] { "Outerwear", "Shoes", "Accessories" } },
            { "Outerwear", new[] { "Tops", "Bottoms", "Dresses" } },
            { "Shoes", new[] { "Bottoms", "Dresses" } },
            { "Accessories", new[] { "Tops", "Dresses", "Outerwear" } }
        };

        if (product.Category.Equals(seedProduct.Category, StringComparison.OrdinalIgnoreCase))
            return 0.3;

        if (complementaryPairs.TryGetValue(seedProduct.Category, out var complements) &&
            complements.Contains(product.Category, StringComparer.OrdinalIgnoreCase))
            return 1.0;

        return 0.5;
    }

    private double GetStyleMatch(Product product, Product? seedProduct, UserProfile? userProfile, RecommendationContext context)
    {
        double score = 0.0;
        int matches = 0;
        int total = 0;

        if (seedProduct != null && seedProduct.StyleTags.Count > 0)
        {
            total += seedProduct.StyleTags.Count;
            foreach (var seedTag in seedProduct.StyleTags)
            {
                if (product.StyleTags.Any(t => t.Value.Equals(seedTag.Value, StringComparison.OrdinalIgnoreCase)))
                {
                    matches++;
                    score += 1.0;
                }
            }
        }

        if (userProfile != null && userProfile.StylePreferences.Count > 0)
        {
            total += userProfile.StylePreferences.Count;
            foreach (var userTag in userProfile.StylePreferences)
            {
                if (product.StyleTags.Any(t => t.Value.Equals(userTag.Value, StringComparison.OrdinalIgnoreCase)))
                {
                    matches++;
                    score += 1.0;
                }
            }
        }

        if (context.RequestedStyles != null && context.RequestedStyles.Count > 0)
        {
            total += context.RequestedStyles.Count;
            foreach (var requestedStyle in context.RequestedStyles)
            {
                if (product.StyleTags.Any(t => t.Value.Equals(requestedStyle, StringComparison.OrdinalIgnoreCase)))
                {
                    matches++;
                    score += 1.0;
                }
            }
        }

        return total > 0 ? score / total : 0.5;
    }

    private double GetColorMatch(
        Product product,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context)
    {
        var productColors = product.Colors.Select(c => c.Name.ToLowerInvariant()).ToList();

        if (userProfile != null && userProfile.ColorPreferences.Count > 0)
        {
            var userColors = userProfile.ColorPreferences.Select(c => c.Name.ToLowerInvariant()).ToList();
            var matchingColors = productColors.Count(c => userColors.Contains(c));
            if (matchingColors > 0)
            {

                var matchRatio = (double)matchingColors / Math.Max(productColors.Count, userColors.Count);
                return 0.7 + (matchRatio * 0.3);
            }
        }

        if (context.RequestedColors != null && context.RequestedColors.Count > 0)
        {
            var requestedColors = context.RequestedColors.Select(c => c.ToLowerInvariant()).ToList();
            if (productColors.Any(c => requestedColors.Contains(c)))
                return 0.9;
        }

        if (seedProduct != null)
        {
            var seedColors = seedProduct.Colors.Select(c => c.Name.ToLowerInvariant()).ToList();

            var neutralColors = new[] { "black", "white", "gray", "grey", "beige", "navy", "khaki", "tan", "camel" };
            if (seedColors.Any(c => neutralColors.Contains(c)) || productColors.Any(c => neutralColors.Contains(c)))
                return 0.8;

            if (productColors.Any(c => seedColors.Contains(c)))
                return 0.65;
        }

        return 0.4;
    }

    private double GetUserPreferenceMatch(Product product, UserProfile userProfile)
    {
        if (userProfile.StylePreferences.Count == 0) return 0.0;

        var productStyleTags = product.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();
        var userStyles = userProfile.StylePreferences.Select(s => s.Value.ToLowerInvariant()).ToList();

        var matches = productStyleTags.Count(t => userStyles.Contains(t));
        return (double)matches / Math.Max(userStyles.Count, 1);
    }

    private double GetUserColorMatch(Product product, UserProfile userProfile)
    {
        if (userProfile.ColorPreferences.Count == 0) return 0.0;

        var productColors = product.Colors.Select(c => c.Name.ToLowerInvariant()).ToList();
        var userColors = userProfile.ColorPreferences.Select(c => c.Name.ToLowerInvariant()).ToList();

        var matches = productColors.Count(c => userColors.Contains(c));
        return (double)matches / Math.Max(userColors.Count, 1);
    }

    private double GetSeasonMatch(Product product, RecommendationContext context)
    {
        if (string.IsNullOrWhiteSpace(context.Season))
            return 0.5;

        var season = context.Season.ToLowerInvariant();

        var productTrends = product.TrendTags.Select(t => t.Value.ToLowerInvariant()).ToList();

        if (productTrends.Any(t => t.Contains(season)))
            return 1.0;

        if ((season.Contains("spring") || season.Contains("summer")) &&
            product.Colors.Any(c => IsLightColor(c.Name)))
            return 0.8;

        if ((season.Contains("fall") || season.Contains("autumn") || season.Contains("winter")) &&
            product.Colors.Any(c => IsDarkColor(c.Name)))
            return 0.8;

        return 0.5;
    }

    private bool IsLightColor(string colorName)
    {
        var lightColors = new[] { "white", "beige", "light", "pastel", "cream", "ivory", "yellow", "pink" };
        return lightColors.Any(c => colorName.ToLowerInvariant().Contains(c));
    }

    private bool IsDarkColor(string colorName)
    {
        var darkColors = new[] { "black", "navy", "dark", "burgundy", "brown", "charcoal", "maroon" };
        return darkColors.Any(c => colorName.ToLowerInvariant().Contains(c));
    }

    private string BuildContentExplanation(
        Product product,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context,
        double score)
    {
        var reasons = new List<string>();

        if (seedProduct != null)
        {
            var categoryMatch = GetCategoryMatch(product, seedProduct);
            if (categoryMatch >= 0.8)
                reasons.Add($"Complements {seedProduct.Category.ToLower()} category");
            else if (categoryMatch >= 0.5)
                reasons.Add($"Compatible category with {seedProduct.Category.ToLower()}");
        }

        var styleMatch = GetStyleMatch(product, seedProduct, userProfile, context);
        if (styleMatch >= 0.7)
        {
            var matchingStyles = product.StyleTags
                .Where(t => seedProduct?.StyleTags.Any(s => s.Value.Equals(t.Value, StringComparison.OrdinalIgnoreCase)) == true ||
                           userProfile?.StylePreferences.Any(s => s.Value.Equals(t.Value, StringComparison.OrdinalIgnoreCase)) == true)
                .Select(t => t.Value)
                .Take(2);
            if (matchingStyles.Any())
                reasons.Add($"Matches style: {string.Join(", ", matchingStyles)}");
        }

        var colorMatch = GetColorMatch(product, seedProduct, userProfile, context);
        if (colorMatch >= 0.7)
        {
            if (userProfile?.ColorPreferences.Any(c => product.Colors.Any(pc => pc.Name.Equals(c.Name, StringComparison.OrdinalIgnoreCase))) == true)
                reasons.Add("Matches your color preferences");
            else if (seedProduct != null)
                reasons.Add("Color-compatible with selected item");
        }

        if (!string.IsNullOrWhiteSpace(context.Season))
        {
            var seasonMatch = GetSeasonMatch(product, context);
            if (seasonMatch >= 0.7)
                reasons.Add($"Suitable for {context.Season}");
        }

        return reasons.Count > 0
            ? string.Join(". ", reasons)
            : "Content-based match based on product attributes";
    }
}
