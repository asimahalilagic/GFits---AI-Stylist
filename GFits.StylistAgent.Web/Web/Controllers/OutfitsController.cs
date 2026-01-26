using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OutfitsController : ControllerBase
{
    private readonly ISavedOutfitRepository _outfitRepository;
    private readonly IProductCatalog _productCatalog;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly IUserFeedbackRepository _feedbackRepository;
    private readonly LearningService _learningService;
    private readonly IOutfitRecommendationRepository _recommendationRepository;
    private readonly IOutfitRequestQueue _requestQueue;

    public OutfitsController(
        ISavedOutfitRepository outfitRepository,
        IProductCatalog productCatalog,
        IUserProfileRepository userProfileRepository,
        IUserFeedbackRepository feedbackRepository,
        LearningService learningService,
        IOutfitRecommendationRepository recommendationRepository,
        IOutfitRequestQueue requestQueue)
    {
        _outfitRepository = outfitRepository ?? throw new ArgumentNullException(nameof(outfitRepository));
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
        _userProfileRepository = userProfileRepository ?? throw new ArgumentNullException(nameof(userProfileRepository));
        _feedbackRepository = feedbackRepository ?? throw new ArgumentNullException(nameof(feedbackRepository));
        _learningService = learningService ?? throw new ArgumentNullException(nameof(learningService));
        _recommendationRepository = recommendationRepository ?? throw new ArgumentNullException(nameof(recommendationRepository));
        _requestQueue = requestQueue ?? throw new ArgumentNullException(nameof(requestQueue));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user token.");
        }
        return userId;
    }

    [HttpPost("accept")]
    public async Task<ActionResult<OutfitDto>> AcceptRecommendation([FromBody] AcceptRecommendationRequest request, CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest(new { message = "Request is required." });
        if (request.SeedProductId == Guid.Empty)
            return BadRequest(new { message = "Seed product ID is required." });
        if (request.ProductIds == null || request.ProductIds.Count == 0)
            return BadRequest(new { message = "At least one product ID is required." });

        try
        {
            var userId = GetCurrentUserId();

            var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
            var productIds = new List<Guid> { request.SeedProductId };
            productIds.AddRange(request.ProductIds);

            foreach (var productId in productIds)
            {
                if (!allProducts.Any(p => p.Id == productId))
                {
                    return BadRequest(new { message = $"Product {productId} not found." });
                }
            }

            var outfit = new SavedOutfit(
                Guid.NewGuid(),
                userId,
                request.SeedProductId,
                productIds,
                request.RecommendationId,
                request.Name);

            await _outfitRepository.SaveAsync(outfit, cancellationToken);

            var products = productIds
                .Select(id => allProducts.First(p => p.Id == id))
                .ToList();

            return Ok(new OutfitDto
            {
                Id = outfit.Id,
                Name = outfit.Name,
                SeedProduct = MapProduct(products.First(p => p.Id == request.SeedProductId)),
                Products = products.Select(MapProduct).ToList(),
                SavedAt = outfit.SavedAt
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to save outfits." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFITS] Error saving outfit: {ex.Message}");
            return StatusCode(500, new { message = $"Error saving outfit: {ex.Message}" });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OutfitDto>>> GetMyOutfits(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var outfits = await _outfitRepository.GetByUserIdAsync(userId, cancellationToken);

            var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
            var productDict = allProducts.ToDictionary(p => p.Id);

            var outfitDtos = new List<OutfitDto>();

            foreach (var outfit in outfits)
            {
                try
                {
                    var products = outfit.ProductIds
                        .Where(id => productDict.ContainsKey(id))
                        .Select(id => productDict[id])
                        .ToList();

                    if (products.Count > 0)
                    {
                        var seedProduct = products.FirstOrDefault(p => p.Id == outfit.SeedProductId)
                            ?? products.First();

                        outfitDtos.Add(new OutfitDto
                        {
                            Id = outfit.Id,
                            Name = outfit.Name,
                            SeedProduct = MapProduct(seedProduct),
                            Products = products.Select(MapProduct).ToList(),
                            SavedAt = outfit.SavedAt,
                            LastWornAt = outfit.LastWornAt
                        });
                    }
                }
                catch (Exception outfitEx)
                {
                    Console.WriteLine($"[OUTFITS] Error processing outfit {outfit.Id}: {outfitEx.Message}");
                    Console.WriteLine($"[OUTFITS] Stack trace: {outfitEx.StackTrace}");
                }
            }

            return Ok(outfitDtos);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to view outfits." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFITS] Error retrieving outfits: {ex.Message}");
            Console.WriteLine($"[OUTFITS] Stack trace: {ex.StackTrace}");
            return StatusCode(500, new { message = $"Error retrieving outfits: {ex.Message}" });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OutfitDto>> GetOutfit(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var outfit = await _outfitRepository.GetByIdAsync(id, cancellationToken);

            if (outfit == null)
                return NotFound(new { message = "Outfit not found." });

            if (outfit.UserId != userId)
                return Forbid();

            var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
            var products = outfit.ProductIds
                .Select(id => allProducts.FirstOrDefault(p => p.Id == id))
                .Where(p => p != null)
                .Select(p => p!)
                .ToList();

            if (products.Count == 0)
                return NotFound(new { message = "Products not found for this outfit." });

            var seedProduct = products.FirstOrDefault(p => p.Id == outfit.SeedProductId) ?? products.First();

            return Ok(new OutfitDto
            {
                Id = outfit.Id,
                Name = outfit.Name,
                SeedProduct = MapProduct(seedProduct),
                Products = products.Select(MapProduct).ToList(),
                SavedAt = outfit.SavedAt,
                LastWornAt = outfit.LastWornAt
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to view outfits." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFITS] Error retrieving outfit: {ex.Message}");
            return StatusCode(500, new { message = $"Error retrieving outfit: {ex.Message}" });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteOutfit(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var outfit = await _outfitRepository.GetByIdAsync(id, cancellationToken);

            if (outfit == null)
                return NotFound(new { message = "Outfit not found." });

            if (outfit.UserId != userId)
                return Forbid();

            await _outfitRepository.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to delete outfits." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFITS] Error deleting outfit: {ex.Message}");
            return StatusCode(500, new { message = $"Error deleting outfit: {ex.Message}" });
        }
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> ConfirmOutfit(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var outfit = await _outfitRepository.GetByIdAsync(id, cancellationToken);

            if (outfit == null)
                return NotFound(new { message = "Outfit not found." });

            if (outfit.UserId != userId)
                return Forbid();

            outfit.MarkAsWorn();
            await _outfitRepository.SaveAsync(outfit, cancellationToken);

            Guid recommendationId;

            if (outfit.RecommendationId.HasValue)
            {
                var existingRecommendation = await _recommendationRepository.GetByIdAsync(outfit.RecommendationId.Value, cancellationToken);
                if (existingRecommendation != null)
                {
                    recommendationId = outfit.RecommendationId.Value;
                }
                else
                {
                    recommendationId = await EnsureRecommendationExistsAsync(outfit, cancellationToken);
                }
            }
            else
            {
                recommendationId = await EnsureRecommendationExistsAsync(outfit, cancellationToken);
            }

            var feedback = new UserFeedback(
                Guid.NewGuid(),
                recommendationId,
                userId,
                FeedbackType.Worn,
                5,
                "Outfit confirmed and worn",
                DateTimeOffset.UtcNow);

            try
            {
                await _learningService.LearnFromFeedbackAsync(feedback, cancellationToken);
            }
            catch (Exception learnEx)
            {

                Console.WriteLine($"[OUTFITS CONTROLLER] Learning failed in ConfirmOutfit: {learnEx.Message}");
                try
                {
                    await _feedbackRepository.SaveAsync(feedback, cancellationToken);
                }
                catch (Exception saveEx)
                {
                    Console.WriteLine($"[OUTFITS CONTROLLER] Save failed (may already be saved): {saveEx.Message}");
                }
            }

            return Ok(new { message = "Outfit confirmed and saved to history." });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to confirm outfits." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFITS] Error confirming outfit: {ex.Message}");
            return StatusCode(500, new { message = $"Error confirming outfit: {ex.Message}" });
        }
    }

    [HttpPost("{id:guid}/feedback")]
    public async Task<IActionResult> SubmitFeedback(Guid id, [FromBody] OutfitFeedbackRequest request, CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest(new { message = "Request is required." });
        if (request.Rating < 1 || request.Rating > 5)
            return BadRequest(new { message = "Rating must be between 1 and 5." });

        try
        {
            var userId = GetCurrentUserId();
            var outfit = await _outfitRepository.GetByIdAsync(id, cancellationToken);

            if (outfit == null)
                return NotFound(new { message = "Outfit not found." });

            if (outfit.UserId != userId)
                return Forbid();

            FeedbackType feedbackType;
            if (!Enum.TryParse<FeedbackType>(request.FeedbackType, ignoreCase: true, out feedbackType))
            {
                return BadRequest(new { message = $"Invalid feedback type: {request.FeedbackType}. Valid values: Liked, Disliked, Purchased, Worn" });
            }

            Guid recommendationId;

            if (outfit.RecommendationId.HasValue)
            {

                var existingRecommendation = await _recommendationRepository.GetByIdAsync(outfit.RecommendationId.Value, cancellationToken);
                if (existingRecommendation != null)
                {
                    recommendationId = outfit.RecommendationId.Value;
                }
                else
                {

                    recommendationId = await EnsureRecommendationExistsAsync(outfit, cancellationToken);
                }
            }
            else
            {

                recommendationId = await EnsureRecommendationExistsAsync(outfit, cancellationToken);
            }

            var feedback = new UserFeedback(
                Guid.NewGuid(),
                recommendationId,
                userId,
                feedbackType,
                request.Rating,
                request.Comment,
                DateTimeOffset.UtcNow);

            try
            {
                await _learningService.LearnFromFeedbackAsync(feedback, cancellationToken);
            }
            catch (Exception learnEx)
            {

                Console.WriteLine($"[OUTFITS CONTROLLER] Learning failed: {learnEx.Message}");
                await _feedbackRepository.SaveAsync(feedback, cancellationToken);

            }

            return Ok(new { message = "Feedback submitted successfully." });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to submit feedback." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFITS CONTROLLER] Error submitting feedback: {ex.Message}");
            Console.WriteLine($"[OUTFITS CONTROLLER] Stack trace: {ex.StackTrace}");
            return StatusCode(500, new { message = $"Error submitting feedback: {ex.Message}" });
        }
    }

    private async Task<Guid> EnsureRecommendationExistsAsync(SavedOutfit outfit, CancellationToken cancellationToken)
    {

        var existingRecommendation = await _recommendationRepository.GetByIdAsync(outfit.Id, cancellationToken);
        if (existingRecommendation != null)
        {
            return existingRecommendation.Id;
        }

        var outfitRequest = new OutfitRequest(
            Guid.NewGuid(),
            outfit.UserId,
            new BodyMeasurements(175, 95, 80, 95),
            $"User-created outfit: {outfit.Name ?? "Untitled"}",
            outfit.SavedAt);

        await _requestQueue.EnqueueAsync(outfitRequest, cancellationToken);

        var userId = GetCurrentUserId();
        var seedProduct = await _productCatalog.GetProductByIdAsync(outfit.SeedProductId, userId, cancellationToken);
        var primaryColors = seedProduct?.Colors ?? Array.Empty<Color>();

        var recommendation = new OutfitRecommendation(
            outfit.Id,
            outfitRequest.Id,
            outfit.ProductIds,
            primaryColors,
            0.75,
            outfit.SavedAt);

        await _recommendationRepository.SaveAsync(recommendation, cancellationToken);

        return recommendation.Id;
    }

    private ProductDto MapProduct(Product product)
    {
        if (product == null)
        {
            throw new ArgumentNullException(nameof(product));
        }

        try
        {
            var colors = new List<string>();
            if (product.Colors != null)
            {
                foreach (var color in product.Colors)
                {
                    if (color != null && !string.IsNullOrEmpty(color.Name))
                    {
                        colors.Add(color.Name);
                    }
                }
            }

            var styleTags = new List<string>();
            if (product.StyleTags != null)
            {
                foreach (var tag in product.StyleTags)
                {
                    if (tag != null && !string.IsNullOrEmpty(tag.Value))
                    {
                        styleTags.Add(tag.Value);
                    }
                }
            }

            var trendTags = new List<string>();
            if (product.TrendTags != null)
            {
                foreach (var tag in product.TrendTags)
                {
                    if (tag != null && !string.IsNullOrEmpty(tag.Value))
                    {
                        trendTags.Add(tag.Value);
                    }
                }
            }

            return new ProductDto
            {
                Id = product.Id,
                Name = product.Name ?? string.Empty,
                Brand = product.Brand ?? string.Empty,
                Category = product.Category ?? string.Empty,
                ImageUrl = ProductImageHelper.GetImageForProduct(product),
                Colors = colors,
                StyleTags = styleTags,
                TrendTags = trendTags
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFITS] Error mapping product {product.Id}: {ex.Message}");
            Console.WriteLine($"[OUTFITS] Stack trace: {ex.StackTrace}");
            throw;
        }
    }
}

public record AcceptRecommendationRequest(
    Guid SeedProductId,
    List<Guid> ProductIds,
    Guid? RecommendationId = null,
    string? Name = null);

public record OutfitFeedbackRequest(
    string FeedbackType,
    int Rating,
    string? Comment = null);

public sealed class OutfitDto
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public ProductDto SeedProduct { get; set; } = null!;
    public List<ProductDto> Products { get; set; } = new();
    public DateTimeOffset SavedAt { get; set; }
    public DateTimeOffset? LastWornAt { get; set; }
}
