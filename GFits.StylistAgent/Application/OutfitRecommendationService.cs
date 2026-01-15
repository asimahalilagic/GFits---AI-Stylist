using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

public sealed class OutfitRecommendationService
{
    private readonly IProductCatalog _productCatalog;
    private readonly StylingPolicy _stylingPolicy;
    private readonly RecommendationService _recommendationService;
    private readonly QueueService _queueService;
    private readonly IPythonAiClient _aiClient;

    public OutfitRecommendationService(
        IProductCatalog productCatalog,
        StylingPolicy stylingPolicy,
        RecommendationService recommendationService,
        QueueService queueService,
        IPythonAiClient aiClient)
    {
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
        _stylingPolicy = stylingPolicy ?? throw new ArgumentNullException(nameof(stylingPolicy));
        _recommendationService = recommendationService ?? throw new ArgumentNullException(nameof(recommendationService));
        _queueService = queueService ?? throw new ArgumentNullException(nameof(queueService));
        _aiClient = aiClient ?? throw new ArgumentNullException(nameof(aiClient));
    }

    public async Task<StylingTickResult?> RecommendAsync(
        OutfitRequest request,
        UserProfile userProfile,
        CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (userProfile is null) throw new ArgumentNullException(nameof(userProfile));

        var products = await _productCatalog.GetAvailableProductsAsync(userProfile.UserId, cancellationToken).ConfigureAwait(false);

        var (rankedProductIds, bestScore) = await _aiClient.GetRecommendationAsync(
            request.Preferences,
            products.ToList(),
            seedProductId: null,
            cancellationToken);

        if (rankedProductIds.Count == 0)
        {
            await _queueService.MarkAsFailedAsync(request, cancellationToken).ConfigureAwait(false);
            return null;
        }

        var topProduct = products.FirstOrDefault(p => p.Id == rankedProductIds[0]);
        var primaryColors = topProduct?.Colors ?? Array.Empty<Color>();

        var timestamp = DateTimeOffset.UtcNow;

        var recommendation = await _recommendationService.CreateAndSaveAsync(
            request,
            rankedProductIds,
            primaryColors,
            bestScore,
            timestamp,
            cancellationToken).ConfigureAwait(false);

        await _queueService.MarkAsCompletedAsync(request, cancellationToken).ConfigureAwait(false);

        return new StylingTickResult(
            request.Id,
            recommendation.Id,
            rankedProductIds,
            recommendation.Score,
            recommendation.CreatedAt);
    }

    public async Task<OutfitRecommendation> RecommendForProductAsync(
        Guid productId,
        Guid userId,
        UserProfile? userProfile = null,
        CancellationToken cancellationToken = default)
    {
        var seedProduct = await _productCatalog.GetProductByIdAsync(productId, userId, cancellationToken);
        if (seedProduct == null) throw new InvalidOperationException("Product not found.");

        var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
        var availableProducts = allProducts.Where(p => p.Id != productId).ToList();

        if (availableProducts.Count == 0)
        {
            throw new InvalidOperationException("No products available for recommendations. Please add more products to the catalog.");
        }

        var complementaryProducts = FilterComplementaryProducts(seedProduct, availableProducts).ToList();

        var productsToRank = complementaryProducts.Count >= 3
            ? complementaryProducts
            : availableProducts;

        string preferences = userProfile != null
            ? string.Join(", ", userProfile.StylePreferences.Select(t => t.Value))
            : CreateStylePreferencesForProduct(seedProduct);

        try
        {
            var (rankedProductIds, score) = await _aiClient.GetRecommendationAsync(
                preferences,
                productsToRank,
                productId,
                cancellationToken);

            var finalProductIds = rankedProductIds.Where(id => id != productId).Take(6).ToList();

            if (finalProductIds.Count == 0)
            {

                finalProductIds = productsToRank.Take(6).Select(p => p.Id).ToList();
            }
            else if (finalProductIds.Count < 6 && productsToRank.Count > finalProductIds.Count)
            {

                var additionalIds = productsToRank
                    .Where(p => !finalProductIds.Contains(p.Id))
                    .Take(6 - finalProductIds.Count)
                    .Select(p => p.Id)
                    .ToList();
                finalProductIds.AddRange(additionalIds);
            }

            if (finalProductIds.Count > 0)
            {
                var timestamp = DateTimeOffset.UtcNow;
                var transientRequest = new OutfitRequest(
                    Guid.NewGuid(),
                    userProfile?.UserId ?? Guid.Empty,
                    userProfile?.BodyMeasurements ?? new BodyMeasurements(175, 95, 80, 95),
                    preferences,
                    timestamp);

                return await _recommendationService.CreateAndSaveAsync(
                    transientRequest,
                    finalProductIds,
                    seedProduct.Colors,
                    score,
                    timestamp,
                    cancellationToken);
            }
        }
        catch (Exception)
        {

        }

        return await RecommendForProductFallbackAsync(seedProduct, productsToRank, userProfile, cancellationToken);
    }

    private IEnumerable<Product> FilterComplementaryProducts(Product seedProduct, IReadOnlyCollection<Product> allProducts)
    {

        var seedCategory = seedProduct.Category.ToLowerInvariant();

        var complementaryCategories = seedCategory switch
        {
            var s when s.Contains("top") || s.Contains("shirt") || s.Contains("blouse") => new[] { "Bottoms", "Shoes", "Accessories", "Outerwear" },
            var s when s.Contains("bottom") || s.Contains("pants") || s.Contains("jeans") || s.Contains("skirt") => new[] { "Tops", "Shoes", "Accessories", "Outerwear" },
            var s when s.Contains("dress") => new[] { "Shoes", "Accessories", "Outerwear" },
            var s when s.Contains("outerwear") || s.Contains("jacket") || s.Contains("coat") => new[] { "Tops", "Bottoms", "Shoes", "Accessories" },
            var s when s.Contains("shoe") || s.Contains("boot") => new[] { "Tops", "Bottoms", "Dresses", "Accessories", "Outerwear" },
            var s when s.Contains("accessor") || s.Contains("bag") || s.Contains("hat") => new[] { "Tops", "Bottoms", "Dresses", "Shoes", "Outerwear" },
            _ => new[] { "Tops", "Bottoms", "Shoes", "Accessories", "Outerwear", "Dresses", "Clothes", "Clothing" }
        };

        var filtered = allProducts
            .Where(p => complementaryCategories.Any(cat => p.Category.Contains(cat, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        return filtered.Count > 0 ? filtered : allProducts;
    }

    private string CreateStylePreferencesForProduct(Product seedProduct)
    {

        var styleTags = string.Join(", ", seedProduct.StyleTags.Select(t => t.Value));
        var trendTags = string.Join(", ", seedProduct.TrendTags.Select(t => t.Value));
        var colors = string.Join(", ", seedProduct.Colors.Select(c => c.Name));

        return $"Complements {seedProduct.Name} with {styleTags} style, {trendTags} trends, colors: {colors}";
    }

    private async Task<OutfitRecommendation> RecommendForProductFallbackAsync(
        Product seedProduct,
        IReadOnlyList<Product> products,
        UserProfile? userProfile,
        CancellationToken cancellationToken)
    {

        if (products.Count == 0)
        {
            throw new InvalidOperationException("No products available for recommendations.");
        }

        var defaultProfile = userProfile ?? new UserProfile(
            Guid.NewGuid(),
            new BodyMeasurements(175, 95, 80, 95),
            seedProduct.Colors,
            seedProduct.StyleTags.Select(t => new StyleTag(t.Value)).ToList());

        var rankedIds = _stylingPolicy.RankProducts(
            defaultProfile,
            defaultProfile.BodyMeasurements,
            products);

        var finalProductIds = rankedIds
            .Where(id => id != seedProduct.Id)
            .Take(6)
            .ToList();

        if (finalProductIds.Count == 0)
        {
            finalProductIds = products
                .Where(p => p.Id != seedProduct.Id)
                .Take(6)
                .Select(p => p.Id)
                .ToList();
        }

        if (finalProductIds.Count == 0)
        {
            throw new InvalidOperationException("No complementary products found. Please add more products to the catalog.");
        }

        var timestamp = DateTimeOffset.UtcNow;
        var transientRequest = new OutfitRequest(
            Guid.NewGuid(),
            userProfile?.UserId ?? Guid.Empty,
            userProfile?.BodyMeasurements ?? new BodyMeasurements(175, 95, 80, 95),
            CreateStylePreferencesForProduct(seedProduct),
            timestamp);

        return await _recommendationService.CreateAndSaveAsync(
            transientRequest,
            finalProductIds,
            seedProduct.Colors,
            0.75,
            timestamp,
            cancellationToken);
    }
}
