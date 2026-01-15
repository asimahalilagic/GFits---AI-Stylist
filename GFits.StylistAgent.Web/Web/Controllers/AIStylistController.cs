using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Application.MultiAlgorithmRecommendation;
using GFits.StylistAgent.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/stylist")]
[Authorize]
public sealed class AIStylistController : ControllerBase
{
    private readonly IGeminiAiClient _geminiClient;
    private readonly IProductCatalog _productCatalog;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly MultiAlgorithmRecommendationService _recommendationService;
    private readonly IPythonAiClient _pythonAiClient;

    public AIStylistController(
        IGeminiAiClient geminiClient,
        IProductCatalog productCatalog,
        IUserProfileRepository userProfileRepository,
        MultiAlgorithmRecommendationService recommendationService,
        IPythonAiClient pythonAiClient)
    {
        _geminiClient = geminiClient ?? throw new ArgumentNullException(nameof(geminiClient));
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
        _userProfileRepository = userProfileRepository ?? throw new ArgumentNullException(nameof(userProfileRepository));
        _recommendationService = recommendationService ?? throw new ArgumentNullException(nameof(recommendationService));
        _pythonAiClient = pythonAiClient ?? throw new ArgumentNullException(nameof(pythonAiClient));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("User ID not found in token.");
        }
        return userId;
    }

    [HttpPost("chat")]
    public async Task<ActionResult<StylistChatResponse>> Chat(
        [FromBody] StylistChatRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { message = "Message is required." });
        }

        try
        {
            var userId = GetCurrentUserId();
            var userProfile = await _userProfileRepository.GetByIdAsync(userId, cancellationToken);

            var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
            var productsList = allProducts.ToList();

            var availableStyleTags = productsList
                .SelectMany(p => p.StyleTags ?? Enumerable.Empty<StyleTag>())
                .Select(t => t.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var availableTrendTags = productsList
                .SelectMany(p => p.TrendTags ?? Enumerable.Empty<TrendTag>())
                .Select(t => t.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            Console.WriteLine($"[AI STYLIST] Found {availableStyleTags.Count} unique style tags and {availableTrendTags.Count} trend tags in user's wardrobe");
            Console.WriteLine($"[AI STYLIST] Style tags: {string.Join(", ", availableStyleTags.Take(20))}");

            var parseResult = await _pythonAiClient.ParseStylingRequestAsync(
                request.Message,
                availableStyleTags,
                availableTrendTags,
                cancellationToken);

            if (productsList.Count == 0)
            {
                return Ok(new StylistChatResponse
                {
                    Message = "I'd love to help you create an outfit, but you don't have any products in your wardrobe yet. Please add some products first!",
                    Outfits = new List<OutfitRecommendationDto>(),
                    Suggestions = new List<string> { "Add products to your catalog", "Upload product images" }
                });
            }

            var filteredProducts = FilterProductsByRequest(productsList, parseResult);

            Console.WriteLine($"[AI STYLIST] Parsed request: Colors={string.Join(",", parseResult.Colors)}, Styles={string.Join(",", parseResult.StyleTags)}, Categories={string.Join(",", parseResult.Categories)}");
            Console.WriteLine($"[AI STYLIST] Total products: {productsList.Count}, Filtered products: {filteredProducts.Count}");

            if (parseResult.Colors.Count > 0 && filteredProducts.Count > 0)
            {
                var strictColorFiltered = filteredProducts.Where(p =>
                    p.Colors.Any(c => parseResult.Colors.Any(rc =>
                        c.Name.Equals(rc, StringComparison.OrdinalIgnoreCase)))).ToList();

                if (strictColorFiltered.Count >= 3)
                {
                    Console.WriteLine($"[AI STYLIST] Applying strict color filter: {strictColorFiltered.Count} products match requested colors");
                    filteredProducts = strictColorFiltered;
                }
                else if (strictColorFiltered.Count > 0)
                {
                    Console.WriteLine($"[AI STYLIST] Not enough strict color matches ({strictColorFiltered.Count}), but will prioritize them in ranking");

                }
            }

            var context = new RecommendationContext
            {
                Occasion = parseResult.Occasion,
                Season = parseResult.Season,
                RequestedStyles = parseResult.StyleTags,
                RequestedColors = parseResult.Colors
            };

            Product? seedProduct = null;
            if (filteredProducts.Count > 0)
            {

                seedProduct = filteredProducts
                    .OrderByDescending(p =>
                        (parseResult.Colors.Count > 0 && p.Colors.Any(c => parseResult.Colors.Any(rc => c.Name.Equals(rc, StringComparison.OrdinalIgnoreCase))) ? 2 : 0) +
                        (parseResult.StyleTags.Count > 0 && p.StyleTags.Any(st => parseResult.StyleTags.Any(rst => st.Value.Equals(rst, StringComparison.OrdinalIgnoreCase))) ? 2 : 0) +
                        (parseResult.Categories.Count > 0 && parseResult.Categories.Any(cat => p.Category.Equals(cat, StringComparison.OrdinalIgnoreCase)) ? 1 : 0)
                    )
                    .First();

                Console.WriteLine($"[AI STYLIST] Selected seed product: {seedProduct.Name} ({seedProduct.Category})");
            }
            else if (productsList.Count > 0)
            {

                Console.WriteLine($"[AI STYLIST] No exact matches found, using all products with context filters");
            }

            ComprehensiveRecommendation recommendation;
            if (seedProduct != null)
            {
                recommendation = await _recommendationService.RecommendForProductAsync(
                    seedProduct.Id,
                    userId,
                    userProfile,
                    context,
                    cancellationToken);
            }
            else
            {

                if (userProfile == null)
                {
                    return BadRequest(new { message = "User profile not found." });
                }

                recommendation = await _recommendationService.RecommendFromPreferencesAsync(
                    userId,
                    userProfile,
                    context,
                    cancellationToken);
            }

            Console.WriteLine($"[AI STYLIST] Recommendation generated: {recommendation.RankedProductIds.Count} products ranked, top score: {recommendation.OverallScore}");

            var recommendedProductIds = recommendation.RankedProductIds.ToList();

            var productsForPythonAI = (parseResult.Colors.Count > 0 || parseResult.StyleTags.Count > 0)
                && filteredProducts.Count >= 3
                ? filteredProducts
                : productsList;

            try
            {

                var preferenceParts = new List<string>();
                if (parseResult.Colors.Count > 0)
                {
                    preferenceParts.Add($"all {string.Join(" and ", parseResult.Colors)}");
                }
                if (parseResult.StyleTags.Count > 0)
                {
                    preferenceParts.Add(string.Join(", ", parseResult.StyleTags));
                }
                if (!string.IsNullOrWhiteSpace(parseResult.Occasion))
                {
                    preferenceParts.Add($"for {parseResult.Occasion}");
                }
                if (!string.IsNullOrWhiteSpace(parseResult.Season))
                {
                    preferenceParts.Add($"for {parseResult.Season}");
                }

                var preferences = preferenceParts.Count > 0
                    ? string.Join(" ", preferenceParts)
                    : parseResult.Description ?? "fashion outfit";

                Console.WriteLine($"[AI STYLIST] Python AI preferences string: {preferences}");
                Console.WriteLine($"[AI STYLIST] Using {productsForPythonAI.Count} products for Python AI (filtered: {productsForPythonAI != productsList})");

                var (pythonRecommendedIds, pythonScore) = await _pythonAiClient.GetRecommendationAsync(
                    preferences,
                    productsForPythonAI.ToList(),
                    seedProduct?.Id,
                    cancellationToken);

                if (pythonRecommendedIds.Count > 0)
                {
                    Console.WriteLine($"[AI STYLIST] Python AI provided {pythonRecommendedIds.Count} recommendations with score {pythonScore:F2}");

                    var mergedIds = new List<Guid>();

                    foreach (var id in pythonRecommendedIds)
                    {
                        if (!mergedIds.Contains(id))
                        {
                            mergedIds.Add(id);
                        }
                    }

                    foreach (var id in recommendedProductIds)
                    {
                        if (!mergedIds.Contains(id) && mergedIds.Count < 10)
                        {
                            mergedIds.Add(id);
                        }
                    }

                    recommendedProductIds = mergedIds;
                    Console.WriteLine($"[AI STYLIST] Merged recommendations: {recommendedProductIds.Count} products");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AI STYLIST] Python AI unavailable, using multi-algorithm only: {ex.Message}");
            }

            var outfits = new List<OutfitRecommendationDto>();

            bool IsProductSporty(Product product)
            {
                var nameLower = product.Name.ToLowerInvariant();
                var styleTags = product.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();

                var sportyKeywords = new[] { "sneaker", "trainer", "running", "athletic", "sport", "gym", "training", "jogger" };
                if (sportyKeywords.Any(keyword => nameLower.Contains(keyword)))
                    return true;

                var sportyStyleTags = new[] { "sporty", "athletic", "sport", "streetwear", "athleisure" };
                if (styleTags.Any(tag => sportyStyleTags.Any(st => tag.Contains(st))))
                    return true;

                return false;
            }

            bool OccasionRequiresFormal()
            {
                if (string.IsNullOrWhiteSpace(parseResult.Occasion))
                    return false;

                var occasionLower = parseResult.Occasion.ToLowerInvariant();
                var formalOccasions = new[] { "going out", "going-out", "go out", "party", "night out", "night-out",
                    "club", "bar", "dinner", "date", "wedding", "formal", "gala", "event", "celebration" };

                return formalOccasions.Any(occ => occasionLower.Contains(occ));
            }

            var strictlyMatchingProducts = recommendedProductIds
                .Select(id => productsList.FirstOrDefault(p => p.Id == id))
                .Where(p => p != null)
                .Where(p =>
                {

                    if (OccasionRequiresFormal() && IsProductSporty(p!))
                    {
                        Console.WriteLine($"[AI STYLIST] Excluding sporty product '{p!.Name}' for formal occasion '{parseResult.Occasion}'");
                        return false;
                    }

                    if (parseResult.Colors.Count > 0)
                    {
                        var hasMatchingColor = p!.Colors.Any(c =>
                            parseResult.Colors.Any(rc => c.Name.Equals(rc, StringComparison.OrdinalIgnoreCase)));
                        if (!hasMatchingColor)
                        {
                            return false;
                        }
                    }

                    if (parseResult.StyleTags.Count > 0)
                    {
                        var hasMatchingStyle = p!.StyleTags.Any(st =>
                            parseResult.StyleTags.Any(rst => st.Value.Equals(rst, StringComparison.OrdinalIgnoreCase)));
                        if (!hasMatchingStyle)
                        {

                        }
                    }

                    return true;
                })
                .ToList();

            var prioritizedProductIds = new List<Guid>();

            if (strictlyMatchingProducts.Count >= 3)
            {

                Console.WriteLine($"[AI STYLIST] Using strictly matching products: {strictlyMatchingProducts.Count}");

                var categoryGroups = strictlyMatchingProducts
                    .GroupBy(p => GetCategoryType(p.Category))
                    .ToList();

                prioritizedProductIds = strictlyMatchingProducts
                    .OrderByDescending(p =>
                    {
                        var matchScore = 0.0;

                        var categoryType = GetCategoryType(p.Category);
                        if (categoryType == "Dress")
                            matchScore += 5.0;
                        else if (categoryType == "Top" || categoryType == "Bottom")
                            matchScore += 3.0;
                        else if (categoryType == "Shoes")
                            matchScore += 2.0;
                        else if (categoryType == "Accessories")
                            matchScore += 1.5;
                        else if (categoryType == "Outerwear")
                            matchScore += 1.0;

                        if (parseResult.Colors.Count > 0 && p.Colors.Any(c =>
                            parseResult.Colors.Any(rc => c.Name.Equals(rc, StringComparison.OrdinalIgnoreCase))))
                        {
                            matchScore += 2.0;
                        }

                        if (parseResult.StyleTags.Count > 0 && p.StyleTags.Any(st =>
                            parseResult.StyleTags.Any(rst => st.Value.Equals(rst, StringComparison.OrdinalIgnoreCase))))
                        {
                            matchScore += 1.0;
                        }

                        var originalIndex = recommendedProductIds.IndexOf(p.Id);
                        matchScore += (1000.0 - originalIndex) / 1000.0;
                        return matchScore;
                    })
                    .Select(p => p.Id)
                    .Take(12)
                    .ToList();
            }
            else
            {

                Console.WriteLine($"[AI STYLIST] Not enough strict matches ({strictlyMatchingProducts.Count}), using relaxed filtering");

                prioritizedProductIds = recommendedProductIds
                    .OrderByDescending(id =>
                    {
                        var product = productsList.FirstOrDefault(p => p.Id == id);
                        if (product == null) return 0.0;

                        var matchScore = 0.0;

                        var categoryType = GetCategoryType(product.Category);
                        if (categoryType == "Dress")
                            matchScore += 5.0;
                        else if (categoryType == "Top" || categoryType == "Bottom")
                            matchScore += 3.0;
                        else if (categoryType == "Shoes")
                            matchScore += 2.0;
                        else if (categoryType == "Accessories")
                            matchScore += 1.5;
                        else if (categoryType == "Outerwear")
                            matchScore += 1.0;

                        if (parseResult.Colors.Count > 0 && product.Colors.Any(c =>
                            parseResult.Colors.Any(rc => c.Name.Equals(rc, StringComparison.OrdinalIgnoreCase))))
                        {
                            matchScore += 10.0;
                        }
                        else if (parseResult.Colors.Count > 0)
                        {
                            matchScore -= 5.0;
                        }

                        if (parseResult.StyleTags.Count > 0 && product.StyleTags.Any(st =>
                            parseResult.StyleTags.Any(rst => st.Value.Equals(rst, StringComparison.OrdinalIgnoreCase))))
                        {
                            matchScore += 1.0;
                        }

                        if (parseResult.Categories.Count > 0 && parseResult.Categories.Any(cat =>
                            product.Category.Equals(cat, StringComparison.OrdinalIgnoreCase)))
                        {
                            matchScore += 0.5;
                        }

                        var originalIndex = recommendedProductIds.IndexOf(id);
                        matchScore += (1000.0 - originalIndex) / 1000.0;

                        return matchScore;
                    })
                    .Take(12)
                    .ToList();
            }

            if (prioritizedProductIds.Count > 0)
            {

                var completeOutfit = BuildCompleteOutfit(
                    productsList,
                    prioritizedProductIds,
                    parseResult);

                if (completeOutfit.Count > 0)
                {
                    var outfitProducts = completeOutfit
                        .Select(p => new ProductDto
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Brand = p.Brand,
                            Category = p.Category,
                            ImageUrl = p.ImageUrl ?? "/images/placeholder.jpg",
                            Colors = p.Colors.Select(c => c.Name).ToList(),
                            StyleTags = p.StyleTags.Select(t => t.Value).ToList(),
                            TrendTags = p.TrendTags.Select(t => t.Value).ToList()
                        })
                        .ToList();

                    outfits.Add(new OutfitRecommendationDto
                    {
                        Products = outfitProducts,
                        Score = recommendation.OverallScore,
                        Explanation = recommendation.Summary ?? GenerateOutfitExplanation(parseResult, outfitProducts)
                    });

                    Console.WriteLine($"[AI STYLIST] Created complete outfit with {outfitProducts.Count} products: {string.Join(", ", outfitProducts.Select(p => p.Category))}");
                }
                else
                {

                    var outfitProducts = productsList
                        .Where(p => prioritizedProductIds.Contains(p.Id))
                        .OrderBy(p => prioritizedProductIds.IndexOf(p.Id))
                        .Take(6)
                        .Select(p => new ProductDto
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Brand = p.Brand,
                            Category = p.Category,
                            ImageUrl = p.ImageUrl ?? "/images/placeholder.jpg",
                            Colors = p.Colors.Select(c => c.Name).ToList(),
                            StyleTags = p.StyleTags.Select(t => t.Value).ToList(),
                            TrendTags = p.TrendTags.Select(t => t.Value).ToList()
                        })
                        .ToList();

                    outfits.Add(new OutfitRecommendationDto
                    {
                        Products = outfitProducts,
                        Score = recommendation.OverallScore,
                        Explanation = recommendation.Summary ?? GenerateOutfitExplanation(parseResult, outfitProducts)
                    });

                    Console.WriteLine($"[AI STYLIST] Created outfit with {outfitProducts.Count} products (fallback - incomplete)");
                }
            }

            var responseMessage = GenerateResponseMessage(parseResult, outfits.Count, recommendation.OverallScore);

            return Ok(new StylistChatResponse
            {
                Message = responseMessage,
                Outfits = outfits,
                Suggestions = GenerateSuggestions(parseResult, productsList)
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[STYLIST CHAT] Error: {ex.Message}");
            Console.WriteLine($"[STYLIST CHAT] Stack trace: {ex.StackTrace}");
            return StatusCode(500, new { message = $"Error processing styling request: {ex.Message}" });
        }
    }

    private string GetCategoryType(string category)
    {
        var categoryLower = category.ToLowerInvariant();

        if (categoryLower.Contains("dress") || categoryLower.Contains("gown"))
            return "Dress";
        if (categoryLower.Contains("top") || categoryLower.Contains("shirt") || categoryLower.Contains("blouse") ||
            categoryLower.Contains("t-shirt") || categoryLower.Contains("tshirt") || categoryLower.Contains("sweater") ||
            categoryLower.Contains("hoodie") || categoryLower.Contains("polo") || categoryLower.Contains("tank") ||
            categoryLower.Contains("crop"))
            return "Top";
        if (categoryLower.Contains("bottom") || categoryLower.Contains("pant") || categoryLower.Contains("jean") ||
            categoryLower.Contains("trouser") || categoryLower.Contains("skirt") || categoryLower.Contains("short") ||
            categoryLower.Contains("legging"))
            return "Bottom";
        if (categoryLower.Contains("shoe") || categoryLower.Contains("boot") || categoryLower.Contains("sneaker") ||
            categoryLower.Contains("sandal") || categoryLower.Contains("heel") || categoryLower.Contains("flat") ||
            categoryLower.Contains("loafer") || categoryLower.Contains("moccasin"))
            return "Shoes";
        if (categoryLower.Contains("accessor") || categoryLower.Contains("bag") || categoryLower.Contains("hat") ||
            categoryLower.Contains("belt") || categoryLower.Contains("jewelry") || categoryLower.Contains("watch") ||
            categoryLower.Contains("scarf") || categoryLower.Contains("sunglasses"))
            return "Accessories";
        if (categoryLower.Contains("outerwear") || categoryLower.Contains("jacket") || categoryLower.Contains("coat") ||
            categoryLower.Contains("blazer") || categoryLower.Contains("cardigan") || categoryLower.Contains("vest") ||
            categoryLower.Contains("waistcoat"))
            return "Outerwear";

        return "Other";
    }

    private List<Product> BuildCompleteOutfit(
        List<Product> allProducts,
        List<Guid> prioritizedProductIds,
        StylingRequestParseResult parseResult)
    {
        var availableProducts = allProducts
            .Where(p => prioritizedProductIds.Contains(p.Id))
            .OrderBy(p => prioritizedProductIds.IndexOf(p.Id))
            .ToList();

        var outfit = new List<Product>();

        bool IsCategory(Product product, params string[] categoryKeywords)
        {
            var categoryLower = product.Category.ToLowerInvariant();
            return categoryKeywords.Any(keyword => categoryLower.Contains(keyword.ToLowerInvariant()));
        }

        bool IsSportyProduct(Product product)
        {
            var nameLower = product.Name.ToLowerInvariant();
            var categoryLower = product.Category.ToLowerInvariant();
            var styleTags = product.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();

            var sportyKeywords = new[] { "sneaker", "trainer", "running", "athletic", "sport", "gym", "training", "jogger" };
            if (sportyKeywords.Any(keyword => nameLower.Contains(keyword)))
                return true;

            var sportyStyleTags = new[] { "sporty", "athletic", "sport", "casual", "streetwear", "athleisure" };
            if (styleTags.Any(tag => sportyStyleTags.Any(st => tag.Contains(st))))
                return true;

            if (categoryLower.Contains("shoe") && nameLower.Contains("sneaker"))
                return true;

            return false;
        }

        bool RequiresFormalItems()
        {
            if (string.IsNullOrWhiteSpace(parseResult.Occasion))
                return false;

            var occasionLower = parseResult.Occasion.ToLowerInvariant();
            var formalOccasions = new[] { "going out", "going-out", "go out", "party", "night out", "night-out",
                "club", "bar", "dinner", "date", "wedding", "formal", "gala", "event", "celebration" };

            return formalOccasions.Any(occ => occasionLower.Contains(occ));
        }

        Product? FindBestProductFromCategory(
            List<Product> pool,
            string[] categoryKeywords,
            HashSet<Guid> usedIds)
        {
            return pool
                .Where(p => !usedIds.Contains(p.Id) && IsCategory(p, categoryKeywords))
                .Where(p =>
                {

                    if (parseResult.Colors.Count > 0)
                    {
                        var hasMatchingColor = p.Colors.Any(c =>
                            parseResult.Colors.Any(rc => c.Name.Equals(rc, StringComparison.OrdinalIgnoreCase)));
                        if (!hasMatchingColor) return false;
                    }

                    if (RequiresFormalItems() && IsSportyProduct(p))
                    {
                        Console.WriteLine($"[AI STYLIST] Excluding sporty product '{p.Name}' for occasion '{parseResult.Occasion}'");
                        return false;
                    }

                    return true;
                })
                .FirstOrDefault();
        }

        var dress = FindBestProductFromCategory(availableProducts,
            new[] { "dress", "gown" },
            new HashSet<Guid>());

        if (dress != null)
        {
            outfit.Add(dress);
            var usedIds = new HashSet<Guid> { dress.Id };

            var shoes = FindBestProductFromCategory(availableProducts,
                new[] { "shoes", "shoe", "boot", "sneaker", "sandal", "heel", "flat" },
                usedIds);
            if (shoes != null)
            {
                outfit.Add(shoes);
                usedIds.Add(shoes.Id);
            }

            var accessories = FindBestProductFromCategory(availableProducts,
                new[] { "accessories", "accessor", "bag", "bag", "hat", "belt", "jewelry", "watch", "scarf" },
                usedIds);
            if (accessories != null)
            {
                outfit.Add(accessories);
                usedIds.Add(accessories.Id);
            }

            var outerwear = FindBestProductFromCategory(availableProducts,
                new[] { "outerwear", "jacket", "coat", "blazer", "cardigan" },
                usedIds);
            if (outerwear != null)
            {
                outfit.Add(outerwear);
            }

            Console.WriteLine($"[AI STYLIST] Built dress-based outfit: {string.Join(", ", outfit.Select(p => p.Category))}");
            return outfit;
        }

        var usedProductIds = new HashSet<Guid>();

        var top = FindBestProductFromCategory(availableProducts,
            new[] { "top", "tops", "shirt", "blouse", "t-shirt", "tshirt", "sweater", "hoodie", "polo", "tank", "crop" },
            usedProductIds);
        if (top != null)
        {
            outfit.Add(top);
            usedProductIds.Add(top.Id);
        }

        var bottom = FindBestProductFromCategory(availableProducts,
            new[] { "bottom", "bottoms", "pant", "pants", "jean", "jeans", "trouser", "skirt", "short", "shorts", "legging", "leggings" },
            usedProductIds);
        if (bottom != null)
        {
            outfit.Add(bottom);
            usedProductIds.Add(bottom.Id);
        }

        var outfitShoes = FindBestProductFromCategory(availableProducts,
            new[] { "shoes", "shoe", "boot", "sneaker", "sandal", "heel", "flat", "loafer", "moccasin" },
            usedProductIds);
        if (outfitShoes != null)
        {
            outfit.Add(outfitShoes);
            usedProductIds.Add(outfitShoes.Id);
        }

        var outfitAccessories = FindBestProductFromCategory(availableProducts,
            new[] { "accessories", "accessor", "bag", "handbag", "backpack", "hat", "cap", "belt", "jewelry", "watch", "scarf", "sunglasses" },
            usedProductIds);
        if (outfitAccessories != null)
        {
            outfit.Add(outfitAccessories);
            usedProductIds.Add(outfitAccessories.Id);
        }

        if (outfit.Count >= 2)
        {
            var outfitOuterwear = FindBestProductFromCategory(availableProducts,
                new[] { "outerwear", "jacket", "coat", "blazer", "cardigan", "vest", "waistcoat" },
                usedProductIds);
            if (outfitOuterwear != null)
            {
                outfit.Add(outfitOuterwear);
            }
        }

        if (outfit.Count >= 2)
        {
            Console.WriteLine($"[AI STYLIST] Built outfit with {outfit.Count} items: {string.Join(", ", outfit.Select(p => p.Category))}");
            return outfit;
        }

        else if (outfit.Count == 1 && IsCategory(outfit[0], new[] { "dress", "gown" }))
        {
            Console.WriteLine($"[AI STYLIST] Built outfit with dress only: {outfit[0].Category}");
            return outfit;
        }

        Console.WriteLine($"[AI STYLIST] Could not build complete outfit (only {outfit.Count} items), returning empty");
        return new List<Product>();
    }

    private List<Product> FilterProductsByRequest(List<Product> products, StylingRequestParseResult parseResult)
    {

        if (parseResult.Colors.Count == 0 && parseResult.StyleTags.Count == 0 && parseResult.Categories.Count == 0)
        {
            return products;
        }

        var filtered = products.AsEnumerable();

        if (parseResult.Colors.Count > 0)
        {
            filtered = filtered.Where(p =>
                p.Colors.Any(c => parseResult.Colors.Any(rc =>
                    c.Name.Equals(rc, StringComparison.OrdinalIgnoreCase))));
            Console.WriteLine($"[AI STYLIST] Applied color filter: {parseResult.Colors.Count} color(s) specified");
        }

        if (parseResult.StyleTags.Count > 0)
        {
            filtered = filtered.Where(p =>
                p.StyleTags.Any(st => parseResult.StyleTags.Any(rst =>
                    st.Value.Equals(rst, StringComparison.OrdinalIgnoreCase))));
            Console.WriteLine($"[AI STYLIST] Applied style filter: {parseResult.StyleTags.Count} style(s) specified");
        }

        if (parseResult.Categories.Count > 0)
        {
            filtered = filtered.Where(p =>
                parseResult.Categories.Any(cat =>
                    p.Category.Equals(cat, StringComparison.OrdinalIgnoreCase)));
            Console.WriteLine($"[AI STYLIST] Applied category filter: {parseResult.Categories.Count} category(ies) specified");
        }

        var result = filtered.ToList();
        Console.WriteLine($"[AI STYLIST] Filter result: {result.Count} products after filtering from {products.Count} total");

        if (result.Count < 3 && products.Count >= 3 && parseResult.Colors.Count == 0)
        {

            var relaxedFilter = products.Where(p =>
            {
                var matches = 0;

                if (parseResult.StyleTags.Count > 0 && p.StyleTags.Any(st => parseResult.StyleTags.Any(rst => st.Value.Equals(rst, StringComparison.OrdinalIgnoreCase))))
                    matches++;
                if (parseResult.Categories.Count > 0 && parseResult.Categories.Any(cat => p.Category.Equals(cat, StringComparison.OrdinalIgnoreCase)))
                    matches++;
                return matches > 0;
            }).ToList();

            if (relaxedFilter.Count > result.Count)
            {
                Console.WriteLine($"[AI STYLIST] Using relaxed filtering (no color filter): {relaxedFilter.Count} products (was {result.Count})");
                return relaxedFilter;
            }
        }
        else if (result.Count < 3 && parseResult.Colors.Count > 0)
        {
            Console.WriteLine($"[AI STYLIST] WARNING: Only {result.Count} products match requested colors. Strict filtering maintained - colors are mandatory.");
        }

        return result;
    }

    private string GenerateOutfitExplanation(StylingRequestParseResult parseResult, List<ProductDto> products)
    {
        var parts = new List<string>();

        if (parseResult.Colors.Count > 0)
        {
            parts.Add($"{string.Join(" and ", parseResult.Colors)}");
        }

        if (parseResult.StyleTags.Count > 0)
        {
            parts.Add($"{string.Join(", ", parseResult.StyleTags)}");
        }

        var baseExplanation = parts.Count > 0
            ? $"A {string.Join(", ", parts)} outfit"
            : "A curated outfit";

        var categories = products.Select(p => p.Category).Distinct().ToList();
        if (categories.Count > 0)
        {
            baseExplanation += $" featuring {string.Join(", ", categories)}";
        }

        return baseExplanation;
    }

    private string GenerateResponseMessage(StylingRequestParseResult parseResult, int outfitCount, double score)
    {
        if (outfitCount == 0)
        {
            return "I couldn't find a perfect match in your wardrobe, but here are some suggestions!";
        }

        var parts = new List<string>();

        if (parseResult.Colors.Count > 0)
        {
            parts.Add($"{string.Join(" and ", parseResult.Colors)}");
        }

        if (parseResult.StyleTags.Count > 0)
        {
            parts.Add($"{string.Join(", ", parseResult.StyleTags)}");
        }

        var baseMessage = parts.Count > 0
            ? $"Here's a {string.Join(", ", parts)} outfit from your wardrobe!"
            : "Here's an outfit recommendation from your wardrobe!";

        if (score > 0.7)
        {
            baseMessage += " This is a great match! ✨";
        }

        return baseMessage;
    }

    private List<string> GenerateSuggestions(StylingRequestParseResult parseResult, List<Product> availableProducts)
    {
        var suggestions = new List<string>();

        if (parseResult.Colors.Count == 0)
        {
            var availableColors = availableProducts
                .SelectMany(p => p.Colors)
                .Select(c => c.Name)
                .Distinct()
                .Take(3)
                .ToList();

            if (availableColors.Count > 0)
            {
                suggestions.Add($"Try requesting colors like: {string.Join(", ", availableColors)}");
            }
        }

        if (parseResult.StyleTags.Count == 0)
        {
            suggestions.Add("Try adding style preferences like: elegant, casual, formal, streetwear");
        }

        if (availableProducts.Count < 5)
        {
            suggestions.Add("Add more products to your wardrobe for better recommendations!");
        }

        return suggestions;
    }

    public sealed class StylistChatRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public sealed class StylistChatResponse
    {
        public string Message { get; set; } = string.Empty;
        public List<OutfitRecommendationDto> Outfits { get; set; } = new();
        public List<string> Suggestions { get; set; } = new();
    }

    public sealed class OutfitRecommendationDto
    {
        public List<ProductDto> Products { get; set; } = new();
        public double Score { get; set; }
        public string Explanation { get; set; } = string.Empty;
    }

    public sealed class ProductDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public List<string> Colors { get; set; } = new();
        public List<string> StyleTags { get; set; } = new();
        public List<string> TrendTags { get; set; } = new();
    }
}
