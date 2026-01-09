using System;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents an item of clothing owned by a user in their virtual wardrobe.
/// </summary>
public sealed class WardrobeItem
{
    public Guid Id { get; }
    public Guid UserId { get; }
    public Guid ProductId { get; }
    public WardrobeItemStatus Status { get; private set; }
    public DateTimeOffset? LastWornAt { get; private set; }

    #pragma warning disable CS8618 
    private WardrobeItem() { }
    #pragma warning restore CS8618

    public WardrobeItem(Guid id, Guid userId, Guid productId)
    {
        Id = id != Guid.Empty ? id : Guid.NewGuid();
        UserId = userId != Guid.Empty ? userId : throw new ArgumentException("User Id must not be empty.", nameof(userId));
        ProductId = productId != Guid.Empty ? productId : throw new ArgumentException("Product Id must not be empty.", nameof(productId));
        Status = WardrobeItemStatus.Ready;
    }

    public void MarkWorn()
    {
        LastWornAt = DateTimeOffset.UtcNow;
        Status = WardrobeItemStatus.InLaundry;
    }

    public void MarkCleaned()
    {
        Status = WardrobeItemStatus.Ready;
    }

    public void Retire()
    {
        Status = WardrobeItemStatus.Retired;
    }
}

public enum WardrobeItemStatus
{
    Ready,
    InLaundry,
    Retired
}
