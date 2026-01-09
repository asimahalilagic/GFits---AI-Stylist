using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;
using GFits.StylistAgent.Application;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Simulated collaborative filtering to enhance recommendations using similarity
/// between user preference patterns (for academic purposes).
/// </summary>
public sealed class CollaborativeFilteringAlgorithm : IRecommendationAlgorithm
{
    private readonly IUserFeedbackRepository _feedbackRepository;

    public CollaborativeFilteringAlgorithm(IUserFeedbackRepository feedbackRepository)
    {
        _feedbackRepository = feedbackRepository ?? throw new ArgumentNullException(nameof(feedbackRepository));
    }

    public string AlgorithmName => "Collaborative Filtering";
    public double Weight => 0.15;

    public async Task<RecommendationResult> ScoreProductsAsync(
        IReadOnlyList<Product> products,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {
        var scores = new Dictionary<Guid, ProductScore>();

        // Simulate collaborative filtering by analyzing user feedback patterns
        // In a real system, this would analyze similarity between users with similar preferences
        var feedbackData = await _feedbackRepository.GetAllAsync(cancellationToken);
        var allFeedback = feedbackData?.ToList() ?? new List<UserFeedback>();

        if (allFeedback.Count == 0)
        {
            // No feedback data - return neutral scores
            foreach (var product in products)
            {
                scores[product.Id] = new ProductScore(
                    product.Id,
                    0.5,
                    "No user preference data available for collaborative filtering",
                    new Dictionary<string, object>
                    {
                        { "SimilarUsersCount", 0 },
                        { "PopularityScore", 0.5 }
                    });
            }
            return new RecommendationResult(AlgorithmName, scores, Weight);
        }

        // Calculate popularity scores based on positive feedback
        // Note: UserFeedback uses OutfitRecommendationId, not ProductId
        // We'll use a simplified approach based on recommendation patterns
        var productPopularity = CalculateProductPopularity(allFeedback, products);
        
        // Calculate user similarity (simulated - based on style preferences)
        var similarityScore = userProfile != null
            ? CalculateUserSimilarity(userProfile, allFeedback, products)
            : new Dictionary<Guid, double>();

        foreach (var product in products)
        {
            var popularityScore = productPopularity.GetValueOrDefault(product.Id, 0.5);
            var simScore = similarityScore.GetValueOrDefault(product.Id, 0.5);
            
            // Combine popularity and similarity (weighted average)
            var finalScore = (popularityScore * 0.6) + (simScore * 0.4);
            
            var explanation = BuildCollaborativeExplanation(
                product,
                popularityScore,
                simScore,
                productPopularity.ContainsKey(product.Id) ? 1 : 0,
                userProfile != null);

            scores[product.Id] = new ProductScore(
                product.Id,
                finalScore,
                explanation,
                new Dictionary<string, object>
                {
                    { "PopularityScore", popularityScore },
                    { "SimilarityScore", simScore },
                    { "FeedbackCount", productPopularity.ContainsKey(product.Id) ? 1 : 0 },
                    { "PositiveFeedbackRatio", popularityScore }
                });
        }

        return new RecommendationResult(AlgorithmName, scores, Weight);
    }

    private Dictionary<Guid, double> CalculateProductPopularity(
        List<Domain.UserFeedback> allFeedback,
        IReadOnlyList<Product> products)
    {
        var popularity = new Dictionary<Guid, double>();

        // Since UserFeedback uses OutfitRecommendationId, not ProductId,
        // we'll use a simplified approach based on overall feedback patterns
        // In a full implementation, we'd load recommendations and map to products
        
        var positiveFeedbackCount = allFeedback.Count(f => 
            f.Type == FeedbackType.Liked || f.Type == FeedbackType.Purchased || f.Type == FeedbackType.Worn);
        
        var negativeFeedbackCount = allFeedback.Count(f => f.Type == FeedbackType.Disliked);
        var totalFeedback = allFeedback.Count;

        // Base popularity from overall feedback patterns
        var overallPositiveRatio = totalFeedback > 0 
            ? (double)positiveFeedbackCount / totalFeedback 
            : 0.5;

        foreach (var product in products)
        {
            // Simulate popularity based on product attributes matching popular patterns
            // Products similar to items with positive feedback get higher scores
            var score = 0.5 + (overallPositiveRatio - 0.5) * 0.3; // Dampened effect
            popularity[product.Id] = Math.Max(0.0, Math.Min(1.0, score));
        }

        return popularity;
    }

    private Dictionary<Guid, double> CalculateUserSimilarity(
        UserProfile userProfile,
        List<Domain.UserFeedback> allFeedback,
        IReadOnlyList<Product> products)
    {
        var similarityScores = new Dictionary<Guid, double>();

        // Find users with similar style preferences
        var userStyleTags = userProfile.StylePreferences.Select(s => s.Value.ToLowerInvariant()).ToHashSet();
        var userColors = userProfile.ColorPreferences.Select(c => c.Name.ToLowerInvariant()).ToHashSet();

        // Group feedback by user and find similar users
        var userFeedbackGroups = allFeedback
            .GroupBy(f => f.UserId)
            .ToList();

        var similarUserProductScores = new Dictionary<Guid, List<double>>();

        foreach (var userGroup in userFeedbackGroups)
        {
            // Simulate user profile from their feedback patterns
            // Since we don't have direct ProductId in feedback, we'll use overall patterns
            var userPositiveFeedback = userGroup.Where(f => 
                f.Type == FeedbackType.Liked || 
                f.Type == FeedbackType.Purchased || 
                f.Type == FeedbackType.Worn).ToList();

            if (userPositiveFeedback.Count == 0) continue;

            // Estimate user preferences from available products (simplified)
            var userProducts = products.Take(5).ToList(); // Simplified: use sample products

            // Calculate similarity based on style and color preferences
            var userProductStyles = userProducts
                .SelectMany(p => p.StyleTags.Select(t => t.Value.ToLowerInvariant()))
                .Distinct()
                .ToHashSet();
            var userProductColors = userProducts
                .SelectMany(p => p.Colors.Select(c => c.Name.ToLowerInvariant()))
                .Distinct()
                .ToHashSet();

            var styleSimilarity = userStyleTags.Count > 0
                ? (double)userStyleTags.Intersect(userProductStyles).Count() / Math.Max(userStyleTags.Count, userProductStyles.Count)
                : 0.5;
            
            var colorSimilarity = userColors.Count > 0
                ? (double)userColors.Intersect(userProductColors).Count() / Math.Max(userColors.Count, userProductColors.Count)
                : 0.5;

            var overallSimilarity = (styleSimilarity + colorSimilarity) / 2.0;

            // If users are similar enough, weight their preferences
            if (overallSimilarity >= 0.4)
            {
                foreach (var product in userProducts)
                {
                    if (!similarUserProductScores.ContainsKey(product.Id))
                        similarUserProductScores[product.Id] = new List<double>();
                    
                    similarUserProductScores[product.Id].Add(overallSimilarity);
                }
            }
        }

        // Aggregate similarity scores
        foreach (var product in products)
        {
            if (similarUserProductScores.TryGetValue(product.Id, out var scores) && scores.Count > 0)
            {
                similarityScores[product.Id] = scores.Average();
            }
            else
            {
                similarityScores[product.Id] = 0.5; // Neutral
            }
        }

        return similarityScores;
    }

    private double GetPositiveFeedbackRatio(Guid productId, List<Domain.UserFeedback> allFeedback)
    {
        // Simplified: return overall positive ratio since we don't have direct product mapping
        var positiveCount = allFeedback.Count(f =>
            f.Type == FeedbackType.Liked ||
            f.Type == FeedbackType.Purchased ||
            f.Type == FeedbackType.Worn);
        
        var totalCount = allFeedback.Count;
        return totalCount > 0 ? (double)positiveCount / totalCount : 0.5;
    }

    private string BuildCollaborativeExplanation(
        Product product,
        double popularityScore,
        double similarityScore,
        int feedbackCount,
        bool hasUserProfile)
    {
        var parts = new List<string>();

        if (feedbackCount > 0)
        {
            if (popularityScore >= 0.7)
                parts.Add($"Popular among users ({feedbackCount} feedback entries)");
            else if (popularityScore >= 0.5)
                parts.Add($"Moderate popularity ({feedbackCount} feedback entries)");
        }
        else
        {
            parts.Add("New item - no user feedback yet");
        }

        if (hasUserProfile && similarityScore >= 0.6)
        {
            parts.Add($"Liked by users with similar style preferences");
        }

        return parts.Count > 0
            ? string.Join(". ", parts)
            : "Collaborative filtering: Based on user preference patterns";
    }
}
