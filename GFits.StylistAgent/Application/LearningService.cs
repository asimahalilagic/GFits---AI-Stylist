using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

public interface IUserFeedbackRepository
{
    Task SaveAsync(UserFeedback feedback, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserFeedback>> GetByRecommendationIdAsync(Guid recommendationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserFeedback>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UserFeedback>> GetAllAsync(CancellationToken cancellationToken = default);
}

public sealed class LearningService
{
    private readonly IUserFeedbackRepository _feedbackRepository;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly IOutfitRecommendationRepository _recommendationRepository;
    private readonly IProductCatalog _productCatalog;
    private readonly IPythonAiClient _aiClient;
    private readonly LearnedPatternsCache? _patternsCache;

    public LearningService(
        IUserFeedbackRepository feedbackRepository,
        IUserProfileRepository userProfileRepository,
        IOutfitRecommendationRepository recommendationRepository,
        IProductCatalog productCatalog,
        IPythonAiClient aiClient,
        LearnedPatternsCache? patternsCache = null)
    {
        _feedbackRepository = feedbackRepository ?? throw new ArgumentNullException(nameof(feedbackRepository));
        _userProfileRepository = userProfileRepository ?? throw new ArgumentNullException(nameof(userProfileRepository));
        _recommendationRepository = recommendationRepository ?? throw new ArgumentNullException(nameof(recommendationRepository));
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
        _aiClient = aiClient ?? throw new ArgumentNullException(nameof(aiClient));
        _patternsCache = patternsCache;
    }

    public async Task LearnFromFeedbackAsync(
        UserFeedback feedback,
        CancellationToken cancellationToken = default)
    {
        if (feedback is null) throw new ArgumentNullException(nameof(feedback));

        await _feedbackRepository.SaveAsync(feedback, cancellationToken).ConfigureAwait(false);

        if (_patternsCache != null && (feedback.Rating <= 2 || feedback.Type == FeedbackType.Disliked))
        {
            try
            {

                var recommendation = await _recommendationRepository.GetByIdAsync(feedback.OutfitRecommendationId, cancellationToken).ConfigureAwait(false);
                var allProducts = await _productCatalog.GetAvailableProductsAsync(feedback.UserId, cancellationToken).ConfigureAwait(false);

                var productNames = new List<string>();
                var productCategories = new List<string>();

                if (recommendation != null && recommendation.ProductIds != null)
                {
                    foreach (var productId in recommendation.ProductIds)
                    {
                        var product = allProducts.FirstOrDefault(p => p.Id == productId);
                        if (product != null)
                        {
                            productNames.Add(product.Name);
                            productCategories.Add(product.Category);
                        }
                    }
                }

                _patternsCache.ExtractAndAddFromComment(feedback.Comment, productNames, productCategories);
                Console.WriteLine($"[LEARNING SERVICE] ✓ Updated learned patterns cache in real-time");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LEARNING SERVICE] Error updating patterns cache: {ex.Message}");
            }
        }

        try
        {

            var feedbackData = await PrepareFeedbackDataAsync(feedback, cancellationToken).ConfigureAwait(false);

            try
            {
                Console.WriteLine($"[LEARNING SERVICE] Sending feedback to Python AI...");
                Console.WriteLine($"[LEARNING SERVICE] Feedback data: UserId={feedback.UserId}, Rating={feedback.Rating}, Type={feedback.Type}, Comment={feedback.Comment}");
                Console.WriteLine($"[LEARNING SERVICE] Feedback data JSON: {System.Text.Json.JsonSerializer.Serialize(feedbackData)}");

                var success = await _aiClient.LearnFromFeedbackAsync(feedbackData, cancellationToken).ConfigureAwait(false);
                if (success)
                {
                    Console.WriteLine($"[LEARNING SERVICE] ✓ Feedback successfully sent to AI for user {feedback.UserId}, rating: {feedback.Rating}, type: {feedback.Type}");
                }
                else
                {
                    Console.WriteLine($"[LEARNING SERVICE] ⚠ Warning: Failed to send feedback to AI (Python service may not be running on http://localhost:8000)");
                }
            }
            catch (Exception ex)
            {

                Console.WriteLine($"[LEARNING SERVICE] ✗ Failed to send feedback to AI: {ex.Message}");
                Console.WriteLine($"[LEARNING SERVICE] Stack trace: {ex.StackTrace}");
            }

            if (feedback.Rating >= 4 && feedback.Type == FeedbackType.Liked)
            {
                try
                {
                    await UpdateUserPreferencesFromFeedbackAsync(feedback, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {

                    Console.WriteLine($"[LEARNING SERVICE] Failed to update user preferences: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {

            Console.WriteLine($"[LEARNING SERVICE] Error in learning process: {ex.Message}");
            throw;
        }
    }

    private async Task<object> PrepareFeedbackDataAsync(
        UserFeedback feedback,
        CancellationToken cancellationToken)
    {

        var recommendation = await _recommendationRepository.GetByIdAsync(feedback.OutfitRecommendationId, cancellationToken).ConfigureAwait(false);
        var allProducts = await _productCatalog.GetAvailableProductsAsync(feedback.UserId, cancellationToken).ConfigureAwait(false);

        var userProfile = await _userProfileRepository.GetByIdAsync(feedback.UserId, cancellationToken).ConfigureAwait(false);
        var preferences = userProfile != null
            ? string.Join(", ", userProfile.StylePreferences.Select(t => t.Value))
            : "general fashion preferences";

        var products = new List<object>();
        if (recommendation != null && recommendation.ProductIds != null)
        {

            foreach (var productId in recommendation.ProductIds)
            {
                var product = allProducts.FirstOrDefault(p => p.Id == productId);
                if (product != null)
                {
                    products.Add(new
                    {
                        id = product.Id.ToString(),
                        name = product.Name,
                        brand = product.Brand,
                        category = product.Category,
                        styleTags = product.StyleTags.Select(t => new { value = t.Value }).ToList()
                    });
                }
            }
        }

        if (products.Count == 0)
        {
            products = allProducts
                .Take(5)
                .Select(p => new
                {
                    id = p.Id.ToString(),
                    name = p.Name,
                    brand = p.Brand,
                    category = p.Category,
                    styleTags = p.StyleTags.Select(t => new { value = t.Value }).ToList()
                })
                .ToList<object>();
        }

        return new
        {
            userId = feedback.UserId.ToString(),
            recommendationId = feedback.OutfitRecommendationId.ToString(),
            rating = feedback.Rating,
            feedbackType = feedback.Type.ToString(),
            comment = feedback.Comment ?? string.Empty,
            timestamp = feedback.CreatedAt.ToString("O"),
            preferences = preferences,
            products = products
        };
    }

    public async Task TrainAiFromDatasetAsync(CancellationToken cancellationToken = default)
    {

        var allFeedback = await GetAllFeedbackAsync(cancellationToken).ConfigureAwait(false);

        if (allFeedback.Count == 0)
        {
            return;
        }

        var dataset = new List<object>();
        foreach (var feedback in allFeedback)
        {
            var feedbackData = await PrepareFeedbackDataAsync(feedback, cancellationToken).ConfigureAwait(false);
            dataset.Add(feedbackData);
        }

        await _aiClient.TrainFromDatasetAsync(dataset, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyCollection<UserFeedback>> GetAllFeedbackAsync(CancellationToken cancellationToken)
    {
        return await _feedbackRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task UpdateUserPreferencesFromFeedbackAsync(
        UserFeedback feedback,
        CancellationToken cancellationToken)
    {

        var userProfile = await _userProfileRepository.GetByIdAsync(feedback.UserId, cancellationToken).ConfigureAwait(false);

        if (userProfile == null)
        {

            userProfile = new UserProfile(
                feedback.UserId,
                new BodyMeasurements(175, 95, 80, 95),
                new List<Color> { new Color("White") },
                new List<StyleTag>());
        }

        await _userProfileRepository.SaveAsync(userProfile, cancellationToken).ConfigureAwait(false);
    }
}
