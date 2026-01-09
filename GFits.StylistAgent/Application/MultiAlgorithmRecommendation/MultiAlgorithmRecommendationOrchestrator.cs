using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Orchestrates multiple recommendation algorithms and combines their results
/// into a comprehensive, explainable recommendation.
/// </summary>
public sealed class MultiAlgorithmRecommendationOrchestrator
{
    private readonly IReadOnlyList<IRecommendationAlgorithm> _algorithms;
    private readonly IProductCatalog _productCatalog;
    private readonly IUserFeedbackRepository? _feedbackRepository;

    public MultiAlgorithmRecommendationOrchestrator(
        IEnumerable<IRecommendationAlgorithm> algorithms,
        IProductCatalog productCatalog,
        IUserFeedbackRepository? feedbackRepository = null)
    {
        _algorithms = algorithms?.ToList() ?? throw new ArgumentNullException(nameof(algorithms));
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
        _feedbackRepository = feedbackRepository;
    }

    /// <summary>
    /// Generates comprehensive recommendations using all available algorithms.
    /// Only generates recommendations on explicit user interaction - never autonomously.
    /// </summary>
    public async Task<ComprehensiveRecommendation> GenerateRecommendationsAsync(
        Product? seedProduct,
        Guid userId,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {
        // Get all available products for this user
        var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
        var productsList = allProducts.ToList();

        if (productsList.Count == 0)
        {
            throw new InvalidOperationException("No products available for recommendations.");
        }

        // Exclude seed product if provided
        var candidateProducts = seedProduct != null
            ? productsList.Where(p => p.Id != seedProduct.Id).ToList()
            : productsList;

        // Filter out incompatible categories and same category as seed product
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
                
                // Exclude products from the same category as seed product
                // If seed is "tops", don't show more "tops" - show only complementary categories
                if (IsSameCategory(seedCategory, productCategory))
                    return false;
                
                // CRITICAL: Joggers/Sport + Elegant/Formal incompatibility
                // This is a hard rule based on fashion principles
                bool seedIsSport = seedName.Contains("jogger") || seedStyles.Any(s => s.Contains("sport") || s.Contains("athletic") || s.Contains("casual"));
                bool productIsElegant = productStyles.Any(s => s.Contains("elegant") || s.Contains("formal")) || productName.Contains("elegant") || productName.Contains("formal");
                bool productIsSport = productName.Contains("jogger") || productStyles.Any(s => s.Contains("sport") || s.Contains("athletic") || s.Contains("casual"));
                bool seedIsElegant = seedStyles.Any(s => s.Contains("elegant") || s.Contains("formal")) || seedName.Contains("elegant") || seedName.Contains("formal");
                
                if ((seedIsSport && productIsElegant) || (productIsSport && seedIsElegant))
                {
                    return false; // Completely exclude incompatible combinations
                }
                
                // Dresses cannot be paired with Tops or Bottoms
                if (seedCategory.Contains("dress") && (productCategory.Contains("top") || productCategory.Contains("bottom") || productCategory.Contains("pant") || productCategory.Contains("jean") || productCategory.Contains("skirt")))
                    return false;
                if (productCategory.Contains("dress") && (seedCategory.Contains("top") || seedCategory.Contains("bottom") || seedCategory.Contains("pant") || productCategory.Contains("jean") || seedCategory.Contains("skirt")))
                    return false;
                
                // Jumpsuits/Rompers cannot be paired with Tops or Bottoms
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

        // Run all algorithms in parallel
        var algorithmTasks = _algorithms.Select(alg => 
            alg.ScoreProductsAsync(candidateProducts, seedProduct, userProfile, context, cancellationToken));
        
        var algorithmResults = await Task.WhenAll(algorithmTasks);
        
        // Debug: Check algorithm results
        Console.WriteLine($"Multi-algorithm: Running {algorithmResults.Length} algorithms on {candidateProducts.Count} products");
        foreach (var result in algorithmResults)
        {
            Console.WriteLine($"  - {result.AlgorithmName}: scored {result.ProductScores.Count} products (weight: {result.Weight})");
        }

        // Combine results from all algorithms
        var combinedScores = CombineAlgorithmResults(algorithmResults, candidateProducts);
        
        Console.WriteLine($"Combined scores dictionary contains {combinedScores.Count} products");

        // Ensure all candidate products have at least minimal score for ranking
        foreach (var product in candidateProducts)
        {
            if (!combinedScores.ContainsKey(product.Id))
            {
                combinedScores[product.Id] = new CombinedScore
                {
                    ProductId = product.Id,
                    OverallScore = 0.3, // Minimum baseline score
                    AlgorithmScores = new List<AlgorithmScoreData>()
                };
            }
            else if (combinedScores[product.Id].OverallScore <= 0.0)
            {
                // Ensure minimum baseline score
                combinedScores[product.Id].OverallScore = 0.3;
            }
        }

        // Rank products by combined score (only from candidate products)
        // Filter out products with very low scores (below 0.3) to avoid poor recommendations
        var rankedProducts = candidateProducts
            .Where(p => combinedScores.ContainsKey(p.Id) && combinedScores[p.Id].OverallScore >= 0.3)
            .OrderByDescending(p => combinedScores[p.Id].OverallScore)
            .Select(p => p.Id)
            .ToList();
        
        // If we filtered out too many, include some lower-scored items to ensure we have recommendations
        if (rankedProducts.Count < 3)
        {
            rankedProducts = candidateProducts
                .Where(p => combinedScores.ContainsKey(p.Id))
                .OrderByDescending(p => combinedScores[p.Id].OverallScore)
                .Select(p => p.Id)
                .Take(6)
                .ToList();
        }

        // Log for debugging
        Console.WriteLine($"Multi-algorithm orchestrator: Ranked {rankedProducts.Count} products");
        if (rankedProducts.Count > 0)
        {
            Console.WriteLine($"Top product ID: {rankedProducts[0]}, Score: {combinedScores[rankedProducts[0]].OverallScore}");
        }

        // Build explanations for each product
        var explanations = BuildExplanations(combinedScores, algorithmResults, seedProduct);

        // Generate summary
        var summary = GenerateSummary(rankedProducts, explanations, seedProduct, context);

        // Calculate overall recommendation score (score of top product)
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

        // Initialize scores for all products (start with 0.0)
        foreach (var product in products)
        {
            combinedScores[product.Id] = new CombinedScore
            {
                ProductId = product.Id,
                OverallScore = 0.0, // Start at 0.0, will be accumulated
                AlgorithmScores = new List<AlgorithmScoreData>()
            };
        }

        // Aggregate scores from all algorithms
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
                    // Add weighted score
                    var weightedScore = productScore.Score * normalizedWeight;
                    combined.OverallScore += weightedScore;

                    // Store algorithm contribution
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

            // Extract all reasons from algorithm explanations
            var reasons = combined.AlgorithmScores
                .Where(a => a.Score >= 0.6) // Only include positive reasons
                .Select(a => $"{a.AlgorithmName}: {a.Explanation}")
                .ToList();

            // Extract applied rules
            var appliedRules = combined.AlgorithmScores
                .SelectMany(a => 
                    a.Details.TryGetValue("AppliedRules", out var rules) && rules is List<string> rulesList
                        ? rulesList
                        : Enumerable.Empty<string>())
                .Distinct()
                .ToList();

            // Extract color harmony information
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

            // Build algorithm score objects for explanation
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

        // Add top algorithm contribution
        var topAlgorithm = topExplanation.AlgorithmScores
            .OrderByDescending(a => a.Score * a.Weight)
            .FirstOrDefault();

        if (topAlgorithm != null)
        {
            summaryParts.Add($"Primary factor: {topAlgorithm.AlgorithmName}");
        }

        // Add context info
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

    /// <summary>
    /// Helper method to check if two categories are the same.
    /// Used to filter out products from the same category as seed product.
    /// </summary>
    private static bool IsSameCategory(string category1, string category2)
    {
        // Normalize categories for comparison
        var normalized1 = category1.Trim().ToLowerInvariant();
        var normalized2 = category2.Trim().ToLowerInvariant();
        
        // Exact match
        if (normalized1.Equals(normalized2, StringComparison.OrdinalIgnoreCase))
            return true;
        
        // Check for common category keywords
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
