using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Interface for a recommendation algorithm that can score products and provide explanations.
/// </summary>
public interface IRecommendationAlgorithm
{
    /// <summary>
    /// Name of the algorithm for identification and explanation.
    /// </summary>
    string AlgorithmName { get; }

    /// <summary>
    /// Weight of this algorithm in the final score (0.0 to 1.0).
    /// </summary>
    double Weight { get; }

    /// <summary>
    /// Generates recommendation scores for products based on the context.
    /// </summary>
    Task<RecommendationResult> ScoreProductsAsync(
        IReadOnlyList<Product> products,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Context information for generating recommendations.
/// </summary>
public sealed class RecommendationContext
{
    public string? Occasion { get; set; }
    public string? Season { get; set; }
    public string? PreferredFit { get; set; }
    public string? BodyType { get; set; }
    public IReadOnlyList<string>? RequestedStyles { get; set; }
    public IReadOnlyList<string>? RequestedColors { get; set; }
    public bool ImageBasedRecommendation { get; set; }
    public Dictionary<string, object>? ImageAnalysisResults { get; set; }

    public RecommendationContext()
    {
    }
}
