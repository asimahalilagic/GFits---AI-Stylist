using System;
using System.Collections.Generic;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Result from a recommendation algorithm containing product scores and explanations.
/// </summary>
public sealed class RecommendationResult
{
    public string AlgorithmName { get; }
    public Dictionary<Guid, ProductScore> ProductScores { get; }
    public double Weight { get; }

    public RecommendationResult(string algorithmName, Dictionary<Guid, ProductScore> productScores, double weight = 1.0)
    {
        AlgorithmName = algorithmName;
        ProductScores = productScores;
        Weight = weight;
    }
}

/// <summary>
/// Score and explanation for a single product from an algorithm.
/// </summary>
public sealed class ProductScore
{
    public Guid ProductId { get; }
    public double Score { get; }
    public string Explanation { get; }
    public IReadOnlyDictionary<string, object> Details { get; }

    public ProductScore(Guid productId, double score, string explanation, IDictionary<string, object>? details = null)
    {
        ProductId = productId;
        Score = score;
        Explanation = explanation;
        Details = details != null
            ? new Dictionary<string, object>(details)
            : new Dictionary<string, object>();
    }
}

/// <summary>
/// Comprehensive recommendation with explanations from all algorithms.
/// </summary>
public sealed class ComprehensiveRecommendation
{
    public IReadOnlyList<Guid> RankedProductIds { get; }
    public Dictionary<Guid, RecommendationExplanation> Explanations { get; }
    public double OverallScore { get; }
    public string Summary { get; }

    public ComprehensiveRecommendation(
        IReadOnlyList<Guid> rankedProductIds,
        Dictionary<Guid, RecommendationExplanation> explanations,
        double overallScore,
        string summary)
    {
        RankedProductIds = rankedProductIds;
        Explanations = explanations;
        OverallScore = overallScore;
        Summary = summary;
    }
}
