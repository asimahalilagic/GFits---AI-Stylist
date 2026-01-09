using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Coordinates creation and persistence of outfit recommendations.
/// </summary>
public sealed class RecommendationService
{
    private readonly IOutfitRecommendationRepository _recommendationRepository;

    public RecommendationService(IOutfitRecommendationRepository recommendationRepository)
    {
        _recommendationRepository = recommendationRepository ?? throw new ArgumentNullException(nameof(recommendationRepository));
    }

    public async Task<OutfitRecommendation> CreateAndSaveAsync(
        OutfitRequest request,
        IReadOnlyList<Guid> rankedProductIds,
        IReadOnlyCollection<Color> primaryColors,
        double score,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (rankedProductIds is null) throw new ArgumentNullException(nameof(rankedProductIds));
        if (rankedProductIds.Count == 0)
        {
            throw new ArgumentException("At least one product is required to create a recommendation.", nameof(rankedProductIds));
        }

        var recommendation = new OutfitRecommendation(
            Guid.NewGuid(),
            request.Id,
            rankedProductIds,
            primaryColors,
            score,
            createdAt);

        await _recommendationRepository.SaveAsync(recommendation, cancellationToken).ConfigureAwait(false);

        return recommendation;
    }
}



