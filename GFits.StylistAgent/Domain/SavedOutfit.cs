using System;
using System.Collections.Generic;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents a saved outfit (accepted recommendation) by a user.
/// </summary>
public sealed class SavedOutfit
{
    public Guid Id { get; }
    public Guid UserId { get; }
    public Guid? RecommendationId { get; } // Optional: link to original recommendation
    public Guid SeedProductId { get; } // The product that was styled
    public IReadOnlyCollection<Guid> ProductIds { get; } // All products in the outfit
    public string? Name { get; } // User-given name for the outfit
    public DateTimeOffset SavedAt { get; }
    public DateTimeOffset? LastWornAt { get; private set; }

    #pragma warning disable CS8618
    private SavedOutfit() { } // For EF Core
    #pragma warning restore CS8618

    public SavedOutfit(
        Guid id,
        Guid userId,
        Guid seedProductId,
        IEnumerable<Guid> productIds,
        Guid? recommendationId = null,
        string? name = null,
        DateTimeOffset? savedAt = null)
    {
        Id = id != Guid.Empty ? id : throw new ArgumentException("Saved outfit Id must not be empty.", nameof(id));
        UserId = userId != Guid.Empty ? userId : throw new ArgumentException("User Id must not be empty.", nameof(userId));
        SeedProductId = seedProductId != Guid.Empty 
            ? seedProductId 
            : throw new ArgumentException("Seed product Id must not be empty.", nameof(seedProductId));
        
        if (productIds is null)
        {
            throw new ArgumentNullException(nameof(productIds));
        }

        var productIdList = productIds is ICollection<Guid> collection
            ? new List<Guid>(collection)
            : new List<Guid>(productIds);

        if (productIdList.Count == 0)
        {
            throw new ArgumentException("At least one product is required for an outfit.", nameof(productIds));
        }

        ProductIds = productIdList;
        RecommendationId = recommendationId;
        Name = name;
        SavedAt = savedAt ?? DateTimeOffset.UtcNow;
    }

    public void MarkAsWorn()
    {
        LastWornAt = DateTimeOffset.UtcNow;
    }
}
