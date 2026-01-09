using System;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents a user's request for an outfit recommendation.
/// </summary>
public sealed class OutfitRequest
{
    public Guid Id { get; }
    public Guid UserId { get; }
    public BodyMeasurements BodyMeasurements { get; }
    public string Preferences { get; }
    public OutfitRequestStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    #pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    private OutfitRequest() { }
    #pragma warning restore CS8618

    public OutfitRequest(
        Guid id,
        Guid userId,
        BodyMeasurements bodyMeasurements,
        string preferences,
        DateTimeOffset createdAt)
    {
        Id = id != Guid.Empty ? id : throw new ArgumentException("Outfit request Id must not be empty.", nameof(id));
        UserId = userId != Guid.Empty ? userId : throw new ArgumentException("User Id must not be empty.", nameof(userId));
        BodyMeasurements = bodyMeasurements ?? throw new ArgumentNullException(nameof(bodyMeasurements));
        Preferences = preferences ?? string.Empty;
        CreatedAt = createdAt;
        Status = OutfitRequestStatus.Queued;
    }

    public void MarkProcessing()
    {
        EnsureTransitionAllowed(OutfitRequestStatus.Processing);
        Status = OutfitRequestStatus.Processing;
    }

    public void MarkRecommended()
    {
        EnsureTransitionAllowed(OutfitRequestStatus.Recommended);
        Status = OutfitRequestStatus.Recommended;
    }

    public void MarkFailed()
    {
        EnsureTransitionAllowed(OutfitRequestStatus.Failed);
        Status = OutfitRequestStatus.Failed;
    }

    public void MarkReviewed()
    {
        if (Status != OutfitRequestStatus.Recommended)
        {
            throw new InvalidOperationException(
                $"Outfit request can be marked as '{OutfitRequestStatus.Reviewed}' only from '{OutfitRequestStatus.Recommended}'. Current status: '{Status}'.");
        }

        Status = OutfitRequestStatus.Reviewed;
    }

    private void EnsureTransitionAllowed(OutfitRequestStatus targetStatus)
    {
        if (!IsTransitionAllowed(Status, targetStatus))
        {
            throw new InvalidOperationException(
                $"Illegal outfit request status transition from '{Status}' to '{targetStatus}'.");
        }
    }

    internal static bool IsTransitionAllowed(OutfitRequestStatus from, OutfitRequestStatus to) =>
        from switch
        {
            OutfitRequestStatus.Queued when to == OutfitRequestStatus.Processing => true,
            OutfitRequestStatus.Processing when to is OutfitRequestStatus.Recommended or OutfitRequestStatus.Failed => true,
            _ => false
        };
}



