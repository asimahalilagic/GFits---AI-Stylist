using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

public interface IRecommendationAlgorithm
{

    string AlgorithmName { get; }

    double Weight { get; }

    Task<RecommendationResult> ScoreProductsAsync(
        IReadOnlyList<Product> products,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default);
}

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
