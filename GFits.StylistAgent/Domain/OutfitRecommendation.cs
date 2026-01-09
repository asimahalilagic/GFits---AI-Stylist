using System;
using System.Collections.Generic;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents a concrete outfit recommendation for a given request.
/// </summary>
public sealed class OutfitRecommendation
{
    public Guid Id { get; }
    public Guid OutfitRequestId { get; }
    public IReadOnlyCollection<Guid> ProductIds { get; }
    public IReadOnlyCollection<Color> PrimaryColors { get; }
    public double Score { get; }
    public DateTimeOffset CreatedAt { get; }

    #pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    private OutfitRecommendation() { }
    #pragma warning restore CS8618

    public OutfitRecommendation(
        Guid id,
        Guid outfitRequestId,
        IEnumerable<Guid> productIds,
        IEnumerable<Color> primaryColors,
        double score,
        DateTimeOffset createdAt)
    {
        Id = id != Guid.Empty ? id : throw new ArgumentException("Outfit recommendation Id must not be empty.", nameof(id));
        OutfitRequestId = outfitRequestId != Guid.Empty ? outfitRequestId : throw new ArgumentException("Outfit request Id must not be empty.", nameof(outfitRequestId));

        if (productIds is null)
        {
            throw new ArgumentNullException(nameof(productIds));
        }

        var productIdList = productIds is ICollection<Guid> collection
            ? new List<Guid>(collection)
            : new List<Guid>(productIds);

        if (productIdList.Count == 0)
        {
            throw new ArgumentException("At least one product is required for a recommendation.", nameof(productIds));
        }

        ProductIds = productIdList;

        if (primaryColors is null)
        {
            throw new ArgumentNullException(nameof(primaryColors));
        }

        var colorList = primaryColors is ICollection<Color> colorCollection
            ? new List<Color>(colorCollection)
            : new List<Color>(primaryColors);

        PrimaryColors = colorList;

        if (double.IsNaN(score) || double.IsInfinity(score))
        {
            throw new ArgumentOutOfRangeException(nameof(score), score, "Score must be a finite number.");
        }

        Score = score;
        CreatedAt = createdAt;
    }
}



