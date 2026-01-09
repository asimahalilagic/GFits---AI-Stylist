using System;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents user feedback on an outfit recommendation for learning purposes.
/// </summary>
public sealed class UserFeedback
{
    public Guid Id { get; }
    public Guid OutfitRecommendationId { get; }
    public Guid UserId { get; }
    public FeedbackType Type { get; }
    public int Rating { get; } // 1-5 scale
    public string? Comment { get; }
    public DateTimeOffset CreatedAt { get; }

    public UserFeedback(
        Guid id,
        Guid outfitRecommendationId,
        Guid userId,
        FeedbackType type,
        int rating,
        string? comment,
        DateTimeOffset createdAt)
    {
        Id = id != Guid.Empty ? id : throw new ArgumentException("Feedback Id must not be empty.", nameof(id));
        OutfitRecommendationId = outfitRecommendationId != Guid.Empty 
            ? outfitRecommendationId 
            : throw new ArgumentException("Outfit recommendation Id must not be empty.", nameof(outfitRecommendationId));
        UserId = userId != Guid.Empty 
            ? userId 
            : throw new ArgumentException("User Id must not be empty.", nameof(userId));
        
        if (rating < 1 || rating > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(rating), rating, "Rating must be between 1 and 5.");
        }

        Type = type;
        Rating = rating;
        Comment = comment;
        CreatedAt = createdAt;
    }
}

public enum FeedbackType
{
    Liked = 0,
    Disliked = 1,
    Purchased = 2,
    Worn = 3
}

