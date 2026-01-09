using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Main service for generating recommendations using the multi-algorithm architecture.
/// Ensures recommendations are only generated on explicit user interaction (never autonomously).
/// </summary>
public sealed class MultiAlgorithmRecommendationService
{
    private readonly MultiAlgorithmRecommendationOrchestrator _orchestrator;
    private readonly IProductCatalog _productCatalog;

    public MultiAlgorithmRecommendationService(
        MultiAlgorithmRecommendationOrchestrator orchestrator,
        IProductCatalog productCatalog)
    {
        _orchestrator = orchestrator ?? throw new ArgumentNullException(nameof(orchestrator));
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
    }

    /// <summary>
    /// Generates recommendations for a specific product (Style This feature).
    /// Only called on explicit user interaction - never autonomously.
    /// </summary>
    public async Task<ComprehensiveRecommendation> RecommendForProductAsync(
        Guid productId,
        Guid userId,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {
        var seedProduct = await _productCatalog.GetProductByIdAsync(productId, userId, cancellationToken);
        if (seedProduct == null)
            throw new InvalidOperationException($"Product {productId} not found for user {userId}.");

        return await _orchestrator.GenerateRecommendationsAsync(
            seedProduct,
            userId,
            userProfile,
            context,
            cancellationToken);
    }

    /// <summary>
    /// Generates recommendations based on user preferences and context.
    /// Only called on explicit user interaction - never autonomously.
    /// </summary>
    public async Task<ComprehensiveRecommendation> RecommendFromPreferencesAsync(
        Guid userId,
        UserProfile userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {
        return await _orchestrator.GenerateRecommendationsAsync(
            seedProduct: null,
            userId,
            userProfile,
            context,
            cancellationToken);
    }
}
