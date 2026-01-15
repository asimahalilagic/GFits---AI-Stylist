using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

public sealed class MultiAlgorithmRecommendationOrchestrator
{
    private readonly IReadOnlyList<IRecommendationAlgorithm> _algorithms;
    private readonly IProductCatalog _productCatalog;
    private readonly IUserFeedbackRepository? _feedbackRepository;
    private readonly LearnedPatternsCache? _patternsCache;

    public MultiAlgorithmRecommendationOrchestrator(
        IEnumerable<IRecommendationAlgorithm> algorithms,
        IProductCatalog productCatalog,
        IUserFeedbackRepository? feedbackRepository = null,
        LearnedPatternsCache? patternsCache = null)
    {
        _algorithms = algorithms?.ToList() ?? throw new ArgumentNullException(nameof(algorithms));
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
        _feedbackRepository = feedbackRepository;
        _patternsCache = patternsCache;
    }

    public async Task<ComprehensiveRecommendation> GenerateRecommendationsAsync(
        Product? seedProduct,
        Guid userId,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {

        var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
        var productsList = allProducts.ToList();

        if (productsList.Count == 0)
        {
            throw new InvalidOperationException("No products available for recommendations.");
        }

        var candidateProducts = seedProduct != null
            ? productsList.Where(p => p.Id != seedProduct.Id).ToList()
            : productsList;

        if (context.RequestedColors != null && context.RequestedColors.Count > 0)
        {
            var requestedColorsLower = context.RequestedColors.Select(c => c.ToLowerInvariant()).ToList();
            var colorFilteredCount = candidateProducts.Count;

            candidateProducts = candidateProducts.Where(p =>
            {
                var productColors = p.Colors.Select(c => c.Name.ToLowerInvariant()).ToList();

                return productColors.Any(c => requestedColorsLower.Contains(c));
            }).ToList();

            Console.WriteLine($"[ORCHESTRATOR] Color filter applied: {colorFilteredCount} -> {candidateProducts.Count} products (requested colors: {string.Join(", ", context.RequestedColors)})");

            if (candidateProducts.Count == 0)
            {
                Console.WriteLine($"[ORCHESTRATOR] WARNING: No products match requested colors. Using all products as fallback.");

                candidateProducts = seedProduct != null
                    ? productsList.Where(p => p.Id != seedProduct.Id).ToList()
                    : productsList;
            }
        }

        if (seedProduct != null)
        {
            var seedCategory = seedProduct.Category.ToLowerInvariant();
            var seedStyles = seedProduct.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();
            var seedName = seedProduct.Name.ToLowerInvariant();

            candidateProducts = candidateProducts.Where(p =>
            {
                var productCategory = p.Category.ToLowerInvariant();
                var productStyles = p.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();
                var productName = p.Name.ToLowerInvariant();

                if (IsSameCategory(seedCategory, productCategory))
                    return false;

                bool seedIsStronglySport = seedName.Contains("jogger") || seedStyles.Any(s => s.Contains("sport") || s.Contains("athletic"));
                bool productIsStronglyElegant = productStyles.Any(s => s.Contains("elegant") || s.Contains("formal")) || productName.Contains("elegant") || productName.Contains("formal");
                bool productIsStronglySport = productName.Contains("jogger") || productStyles.Any(s => s.Contains("sport") || s.Contains("athletic"));
                bool seedIsStronglyElegant = seedStyles.Any(s => s.Contains("elegant") || s.Contains("formal")) || seedName.Contains("elegant") || seedName.Contains("formal");

                if ((seedIsStronglySport && productIsStronglyElegant) || (productIsStronglySport && seedIsStronglyElegant))
                {
                    return false;
                }

                if (_patternsCache != null || _feedbackRepository != null)
                {
                    try
                    {
                        var learnedIncompatible = _patternsCache != null
                            ? _patternsCache.GetIncompatiblePairs().ToList()
                            : GetLearnedIncompatibleCombinationsFromFeedback().ToList();
                        foreach (var pair in learnedIncompatible)
                        {
                            var seedHasFirst = seedName.Contains(pair.Item1) || seedStyles.Any(s => s.Contains(pair.Item1));
                            var seedHasSecond = seedName.Contains(pair.Item2) || seedStyles.Any(s => s.Contains(pair.Item2));
                            var productHasFirst = productName.Contains(pair.Item1) || productStyles.Any(s => s.Contains(pair.Item1));
                            var productHasSecond = productName.Contains(pair.Item2) || productStyles.Any(s => s.Contains(pair.Item2));

                            if ((seedHasFirst && productHasSecond) || (seedHasSecond && productHasFirst))
                            {
                                Console.WriteLine($"[ORCHESTRATOR] Excluding {productName} due to learned incompatible combination: {pair.Item1} + {pair.Item2}");
                                return false;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[ORCHESTRATOR] Error checking learned incompatible combinations: {ex.Message}");
                    }
                }

                if (seedCategory.Contains("dress") && (productCategory.Contains("top") || productCategory.Contains("bottom") || productCategory.Contains("pant") || productCategory.Contains("jean") || productCategory.Contains("skirt")))
                    return false;
                if (productCategory.Contains("dress") && (seedCategory.Contains("top") || seedCategory.Contains("bottom") || seedCategory.Contains("pant") || productCategory.Contains("jean") || seedCategory.Contains("skirt")))
                    return false;

                if ((seedCategory.Contains("jumpsuit") || seedCategory.Contains("romper")) &&
                    (productCategory.Contains("top") || productCategory.Contains("bottom") || productCategory.Contains("pant") || productCategory.Contains("jean") || productCategory.Contains("skirt")))
                    return false;
                if ((productCategory.Contains("jumpsuit") || productCategory.Contains("romper")) &&
                    (seedCategory.Contains("top") || seedCategory.Contains("bottom") || seedCategory.Contains("pant") || seedCategory.Contains("jean") || seedCategory.Contains("skirt")))
                    return false;

                return true;
            }).ToList();
        }

        if (candidateProducts.Count == 0)
        {
            throw new InvalidOperationException("No candidate products available after filtering.");
        }

        var algorithmTasks = _algorithms.Select(alg =>
            alg.ScoreProductsAsync(candidateProducts, seedProduct, userProfile, context, cancellationToken));

        var algorithmResults = await Task.WhenAll(algorithmTasks);

        Console.WriteLine($"Multi-algorithm: Running {algorithmResults.Length} algorithms on {candidateProducts.Count} products");
        foreach (var result in algorithmResults)
        {
            Console.WriteLine($"  - {result.AlgorithmName}: scored {result.ProductScores.Count} products (weight: {result.Weight})");
        }

        var combinedScores = CombineAlgorithmResults(algorithmResults, candidateProducts);

        Console.WriteLine($"Combined scores dictionary contains {combinedScores.Count} products");

        foreach (var product in candidateProducts)
        {
            if (!combinedScores.ContainsKey(product.Id))
            {
                combinedScores[product.Id] = new CombinedScore
                {
                    ProductId = product.Id,
                    OverallScore = 0.3,
                    AlgorithmScores = new List<AlgorithmScoreData>()
                };
            }
            else if (combinedScores[product.Id].OverallScore <= 0.0)
            {

                combinedScores[product.Id].OverallScore = 0.3;
            }
        }

        var rankedProducts = candidateProducts
            .Where(p => combinedScores.ContainsKey(p.Id) && combinedScores[p.Id].OverallScore >= 0.3)
            .OrderByDescending(p => combinedScores[p.Id].OverallScore)
            .Select(p => p.Id)
            .ToList();

        if (rankedProducts.Count < 3)
        {
            rankedProducts = candidateProducts
                .Where(p => combinedScores.ContainsKey(p.Id))
                .OrderByDescending(p => combinedScores[p.Id].OverallScore)
                .Select(p => p.Id)
                .Take(6)
                .ToList();
        }

        Console.WriteLine($"Multi-algorithm orchestrator: Ranked {rankedProducts.Count} products");
        if (rankedProducts.Count > 0)
        {
            Console.WriteLine($"Top product ID: {rankedProducts[0]}, Score: {combinedScores[rankedProducts[0]].OverallScore}");
        }

        var explanations = BuildExplanations(combinedScores, algorithmResults, seedProduct);

        var summary = GenerateSummary(rankedProducts, explanations, seedProduct, context);

        var overallScore = rankedProducts.Count > 0
            ? combinedScores[rankedProducts[0]].OverallScore
            : 0.0;

        return new ComprehensiveRecommendation(
            rankedProducts,
            explanations,
            overallScore,
            summary);
    }

    private Dictionary<Guid, CombinedScore> CombineAlgorithmResults(
        RecommendationResult[] algorithmResults,
        IReadOnlyList<Product> products)
    {
        var combinedScores = new Dictionary<Guid, CombinedScore>();

        foreach (var product in products)
        {
            combinedScores[product.Id] = new CombinedScore
            {
                ProductId = product.Id,
                OverallScore = 0.0,
                AlgorithmScores = new List<AlgorithmScoreData>()
            };
        }

        var totalWeight = _algorithms.Sum(a => a.Weight);

        foreach (var algorithmResult in algorithmResults)
        {
            var normalizedWeight = totalWeight > 0 ? algorithmResult.Weight / totalWeight : 0.0;

            foreach (var kvp in algorithmResult.ProductScores)
            {
                var productId = kvp.Key;
                var productScore = kvp.Value;

                if (combinedScores.TryGetValue(productId, out var combined))
                {

                    var weightedScore = productScore.Score * normalizedWeight;
                    combined.OverallScore += weightedScore;

                    combined.AlgorithmScores.Add(new AlgorithmScoreData
                    {
                        AlgorithmName = algorithmResult.AlgorithmName,
                        Score = productScore.Score,
                        Weight = normalizedWeight,
                        Explanation = productScore.Explanation,
                        Details = productScore.Details
                    });
                }
            }
        }

        return combinedScores;
    }

    private Dictionary<Guid, RecommendationExplanation> BuildExplanations(
        Dictionary<Guid, CombinedScore> combinedScores,
        RecommendationResult[] algorithmResults,
        Product? seedProduct)
    {
        var explanations = new Dictionary<Guid, RecommendationExplanation>();

        foreach (var kvp in combinedScores)
        {
            var productId = kvp.Key;
            var combined = kvp.Value;

            var reasons = combined.AlgorithmScores
                .Where(a => a.Score >= 0.6)
                .Select(a => $"{a.AlgorithmName}: {a.Explanation}")
                .ToList();

            var appliedRules = combined.AlgorithmScores
                .SelectMany(a =>
                    a.Details.TryGetValue("AppliedRules", out var rules) && rules is List<string> rulesList
                        ? rulesList
                        : Enumerable.Empty<string>())
                .Distinct()
                .ToList();

            string? colorHarmonyType = null;
            double? colorHarmonyScore = null;

            var colorHarmonyAlg = combined.AlgorithmScores.FirstOrDefault(a => a.AlgorithmName == "Color Harmony");
            if (colorHarmonyAlg != null)
            {
                if (colorHarmonyAlg.Details.TryGetValue("HarmonyType", out var harmonyType))
                    colorHarmonyType = harmonyType?.ToString();
                if (colorHarmonyAlg.Details.TryGetValue("HarmonyScore", out var harmonyScore) && harmonyScore is double score)
                    colorHarmonyScore = score;
            }

            var algorithmScoreObjects = combined.AlgorithmScores.Select(a =>
                new AlgorithmScore(a.AlgorithmName, a.Score, a.Weight, a.Explanation)).ToList();

            explanations[productId] = new RecommendationExplanation(
                productId,
                combined.OverallScore,
                algorithmScoreObjects,
                reasons,
                appliedRules,
                colorHarmonyType,
                colorHarmonyScore);
        }

        return explanations;
    }

    private string GenerateSummary(
        IReadOnlyList<Guid> rankedProducts,
        Dictionary<Guid, RecommendationExplanation> explanations,
        Product? seedProduct,
        RecommendationContext context)
    {
        if (rankedProducts.Count == 0)
            return "No recommendations generated.";

        var topProductId = rankedProducts[0];
        if (!explanations.TryGetValue(topProductId, out var topExplanation))
            return "Recommendations generated successfully.";

        var summaryParts = new List<string>();

        if (seedProduct != null)
        {
            summaryParts.Add($"Generated {rankedProducts.Count} complementary items for '{seedProduct.Name}'");
        }
        else
        {
            summaryParts.Add($"Generated {rankedProducts.Count} recommendations");
        }

        var topAlgorithm = topExplanation.AlgorithmScores
            .OrderByDescending(a => a.Score * a.Weight)
            .FirstOrDefault();

        if (topAlgorithm != null)
        {
            summaryParts.Add($"Primary factor: {topAlgorithm.AlgorithmName}");
        }

        if (!string.IsNullOrWhiteSpace(context.Occasion))
        {
            summaryParts.Add($"Occasion: {context.Occasion}");
        }

        if (!string.IsNullOrWhiteSpace(context.Season))
        {
            summaryParts.Add($"Season: {context.Season}");
        }

        return string.Join(". ", summaryParts);
    }

    private static bool IsSameCategory(string category1, string category2)
    {

        var normalized1 = category1.Trim().ToLowerInvariant();
        var normalized2 = category2.Trim().ToLowerInvariant();

        if (normalized1.Equals(normalized2, StringComparison.OrdinalIgnoreCase))
            return true;

        var categoryKeywords = new[]
        {
            new[] { "top", "shirt", "blouse", "t-shirt", "tshirt", "sweater", "hoodie", "polo" },
            new[] { "bottom", "pant", "jean", "trouser", "skirt", "short", "legging" },
            new[] { "dress", "gown" },
            new[] { "shoe", "boot", "sneaker", "sandal", "heel", "flat" },
            new[] { "outerwear", "jacket", "coat", "blazer", "cardigan" },
            new[] { "accessor", "bag", "hat", "belt", "jewelry", "watch" }
        };

        foreach (var keywordGroup in categoryKeywords)
        {
            var hasCategory1 = keywordGroup.Any(kw => normalized1.Contains(kw, StringComparison.OrdinalIgnoreCase));
            var hasCategory2 = keywordGroup.Any(kw => normalized2.Contains(kw, StringComparison.OrdinalIgnoreCase));

            if (hasCategory1 && hasCategory2)
                return true;
        }

        return false;
    }

    private IEnumerable<(string, string)> GetLearnedIncompatibleCombinationsFromFeedback()
    {
        if (_feedbackRepository == null)
            return Enumerable.Empty<(string, string)>();

        var incompatiblePairs = new HashSet<(string, string)>();

        try
        {
            var allFeedback = _feedbackRepository.GetAllAsync(CancellationToken.None).GetAwaiter().GetResult();
            var negativeFeedback = allFeedback.Where(f =>
                f.Type == FeedbackType.Disliked ||
                f.Rating <= 2);

            foreach (var feedback in negativeFeedback)
            {
                if (string.IsNullOrWhiteSpace(feedback.Comment))
                    continue;

                var comment = feedback.Comment.ToLowerInvariant();

                var patterns = new[]
                {
                    @"(\w+)\s+ne\s+ide\s+(?:uz|sa|s)\s+(\w+)",
                    @"(\w+)\s+(?:doesn'?t|does\s+not)\s+go\s+with\s+(\w+)",
                    @"(\w+)\s+and\s+(\w+)\s+(?:don'?t|do\s+not)\s+(?:go|match)",
                    @"(\w+)\s+(?:and|i)\s+(\w+)\s+ne\s+idu\s+(?:uz|sa|s|zajedno)"
                };

                foreach (var pattern in patterns)
                {
                    var matches = System.Text.RegularExpressions.Regex.Matches(comment, pattern);
                    foreach (System.Text.RegularExpressions.Match match in matches)
                    {
                        if (match.Groups.Count >= 3)
                        {
                            var item1 = match.Groups[1].Value.Trim();
                            var item2 = match.Groups[2].Value.Trim();
                            if (!string.IsNullOrEmpty(item1) && !string.IsNullOrEmpty(item2) && item1.Length > 2 && item2.Length > 2)
                            {

                                var pair = item1.CompareTo(item2) < 0
                                    ? (item1, item2)
                                    : (item2, item1);
                                incompatiblePairs.Add(pair);
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ORCHESTRATOR] Error getting learned incompatible combinations: {ex.Message}");
        }

        return incompatiblePairs;
    }

    private class CombinedScore
    {
        public Guid ProductId { get; set; }
        public double OverallScore { get; set; }
        public List<AlgorithmScoreData> AlgorithmScores { get; set; } = new();
    }

    private class AlgorithmScoreData
    {
        public string AlgorithmName { get; set; } = string.Empty;
        public double Score { get; set; }
        public double Weight { get; set; }
        public string Explanation { get; set; } = string.Empty;
        public IReadOnlyDictionary<string, object> Details { get; set; } = new Dictionary<string, object>();
    }
}
