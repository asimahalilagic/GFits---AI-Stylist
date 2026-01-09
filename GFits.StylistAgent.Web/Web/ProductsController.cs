using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using GFits.StylistAgent.Infrastructure;
using GFits.StylistAgent.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductCatalog _productCatalog;
    private readonly IZaraScraperService _zaraScraper;
    private readonly OutfitRecommendationService _recommendationService;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly ImageStorageService _imageStorage;
    private readonly GFits.StylistAgent.Application.MultiAlgorithmRecommendation.MultiAlgorithmRecommendationService _multiAlgorithmService;

    public ProductsController(
        IProductCatalog productCatalog, 
        IZaraScraperService zaraScraper,
        OutfitRecommendationService recommendationService,
        IUserProfileRepository userProfileRepository,
        ImageStorageService imageStorage,
        GFits.StylistAgent.Application.MultiAlgorithmRecommendation.MultiAlgorithmRecommendationService multiAlgorithmService)
    {
        _productCatalog = productCatalog ?? throw new ArgumentNullException(nameof(productCatalog));
        _zaraScraper = zaraScraper ?? throw new ArgumentNullException(nameof(zaraScraper));
        _recommendationService = recommendationService ?? throw new ArgumentNullException(nameof(recommendationService));
        _userProfileRepository = userProfileRepository ?? throw new ArgumentNullException(nameof(userProfileRepository));
        _imageStorage = imageStorage ?? throw new ArgumentNullException(nameof(imageStorage));
        _multiAlgorithmService = multiAlgorithmService ?? throw new ArgumentNullException(nameof(multiAlgorithmService));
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

    /// <summary>
    /// Gets all products with their images for catalog display.
    /// Requires authentication.
    /// </summary>
    [HttpGet]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var products = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
        
        var productDtos = products.Select(p => new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Brand = p.Brand,
            Category = p.Category,
            ImageUrl = ProductImageHelper.GetImageForProduct(p), // Use helper for diverse images
            Colors = p.Colors.Select(c => c.Name).ToList(),
            StyleTags = p.StyleTags.Select(t => t.Value).ToList(),
            TrendTags = p.TrendTags.Select(t => t.Value).ToList()
        });

        return Ok(productDtos);
    }

    /// <summary>
    /// Gets a single product by ID with its image.
    /// </summary>
    [HttpGet("{id:guid}")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<ActionResult<ProductDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var product = await _productCatalog.GetProductByIdAsync(id, userId, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        var productDto = new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Brand = product.Brand,
            Category = product.Category,
            ImageUrl = ProductImageHelper.GetImageForProduct(product), // Use helper for diverse images
            Colors = product.Colors.Select(c => c.Name).ToList(),
            StyleTags = product.StyleTags.Select(t => t.Value).ToList(),
            TrendTags = product.TrendTags.Select(t => t.Value).ToList()
        };

        return Ok(productDto);
    }

    /// <summary>
    /// Gets styling recommendations for a specific product (Style This feature).
    /// Uses AI agent to find matching items that can be styled with the selected product.
    /// </summary>
    [HttpPost("{id:guid}/style-this")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<ActionResult<StyleThisResponse>> StyleThis(Guid id, [FromBody] StyleThisRequest? request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var product = await _productCatalog.GetProductByIdAsync(id, userId, cancellationToken);
            if (product == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            // Get user profile for current user
            UserProfile? userProfile = await _userProfileRepository.GetByIdAsync(userId, cancellationToken);

            // Check if we have enough products to make recommendations
            var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
            var availableProducts = allProducts.Where(p => p.Id != id).ToList();
            
            if (availableProducts.Count == 0)
            {
                // If there are no other products, return empty recommendations with a helpful message
                Console.WriteLine($"[STYLE-THIS] No products available for user {userId} (only seed product exists)");
                return Ok(new StyleThisResponse
                {
                    SeedProduct = new ProductDto
                    {
                        Id = product.Id,
                        Name = product.Name,
                        Brand = product.Brand,
                        Category = product.Category,
                        ImageUrl = ProductImageHelper.GetImageForProduct(product),
                        Colors = product.Colors.Select(c => c.Name).ToList(),
                        StyleTags = product.StyleTags.Select(t => t.Value).ToList(),
                        TrendTags = product.TrendTags.Select(t => t.Value).ToList()
                    },
                    RecommendedProducts = new List<ProductDto>(),
                    Score = 0
                });
            }
            
            Console.WriteLine($"[STYLE-THIS] Found {availableProducts.Count} products for recommendations (user: {userId}, seed: {id})");

            // Use Multi-Algorithm Recommendation System
            GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ComprehensiveRecommendation comprehensiveRecommendation;
            try
            {
                var context = new GFits.StylistAgent.Application.MultiAlgorithmRecommendation.RecommendationContext
                {
                    // Can be extended with user preferences, occasion, season, etc.
                };

                comprehensiveRecommendation = await _multiAlgorithmService.RecommendForProductAsync(
                    id,
                    userId,
                    userProfile, 
                    context, 
                    cancellationToken);
                
                // Log for debugging
                Console.WriteLine($"Multi-algorithm recommendation: {comprehensiveRecommendation.RankedProductIds.Count} products ranked");
            }
            catch (Microsoft.Data.Sqlite.SqliteException dbEx) when (dbEx.Message.Contains("no such column: p.UserId") || dbEx.Message.Contains("UserId"))
            {
                Console.WriteLine($"[STYLE-THIS] Database schema error: {dbEx.Message}");
                return StatusCode(500, new { 
                    message = "Database schema is out of date. Please restart the application to apply migrations.",
                    details = "The UserId column is missing from the Products table."
                });
            }
            catch (InvalidOperationException ioEx)
            {
                Console.WriteLine($"[STYLE-THIS] Invalid operation: {ioEx.Message}");
                // If no products available, return empty recommendations
                return Ok(new StyleThisResponse
                {
                    SeedProduct = new ProductDto
                    {
                        Id = product.Id,
                        Name = product.Name,
                        Brand = product.Brand,
                        Category = product.Category,
                        ImageUrl = ProductImageHelper.GetImageForProduct(product),
                        Colors = product.Colors.Select(c => c.Name).ToList(),
                        StyleTags = product.StyleTags.Select(t => t.Value).ToList(),
                        TrendTags = product.TrendTags.Select(t => t.Value).ToList()
                    },
                    RecommendedProducts = new List<ProductDto>(),
                    Score = 0
                });
            }
            catch (Exception ex)
            {
                // Log error for debugging
                Console.WriteLine($"[STYLE-THIS] Multi-algorithm recommendation error: {ex.Message}");
                Console.WriteLine($"[STYLE-THIS] Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"[STYLE-THIS] Inner exception: {ex.InnerException.Message}");
                }
                // If multi-algorithm fails, try fallback
                try
                {
                    var fallbackRecommendation = await _recommendationService.RecommendForProductAsync(id, userId, userProfile, cancellationToken);
                    var fallbackProducts = fallbackRecommendation.ProductIds
                        .Select(productId => allProducts.FirstOrDefault(p => p.Id == productId))
                        .Where(p => p != null)
                        .Take(6)
                        .ToList();

                    return Ok(new StyleThisResponse
                    {
                        SeedProduct = new ProductDto
                        {
                            Id = product.Id,
                            Name = product.Name,
                            Brand = product.Brand,
                            Category = product.Category,
                            ImageUrl = ProductImageHelper.GetImageForProduct(product),
                            Colors = product.Colors.Select(c => c.Name).ToList(),
                            StyleTags = product.StyleTags.Select(t => t.Value).ToList(),
                            TrendTags = product.TrendTags.Select(t => t.Value).ToList()
                        },
                        RecommendedProducts = fallbackProducts.Select(p => new ProductDto
                        {
                            Id = p!.Id,
                            Name = p.Name,
                            Brand = p.Brand,
                            Category = p.Category,
                            ImageUrl = ProductImageHelper.GetImageForProduct(p),
                            Colors = p.Colors.Select(c => c.Name).ToList(),
                            StyleTags = p.StyleTags.Select(t => t.Value).ToList(),
                            TrendTags = p.TrendTags.Select(t => t.Value).ToList()
                        }).ToList(),
                        Score = fallbackRecommendation.Score
                    });
                }
                catch (Exception fallbackEx)
                {
                    Console.WriteLine($"[STYLE-THIS] Fallback also failed: {fallbackEx.Message}");
                    // Both failed, return empty recommendations
                    return Ok(new StyleThisResponse
                    {
                        SeedProduct = new ProductDto
                        {
                            Id = product.Id,
                            Name = product.Name,
                            Brand = product.Brand,
                            Category = product.Category,
                            ImageUrl = ProductImageHelper.GetImageForProduct(product),
                            Colors = product.Colors.Select(c => c.Name).ToList(),
                            StyleTags = product.StyleTags.Select(t => t.Value).ToList(),
                            TrendTags = product.TrendTags.Select(t => t.Value).ToList()
                        },
                        RecommendedProducts = new List<ProductDto>(),
                        Score = 0
                    });
                }
            }

            // Get the recommended products from multi-algorithm result
            var recommendedProducts = comprehensiveRecommendation.RankedProductIds
                .Select(productId => allProducts.FirstOrDefault(p => p.Id == productId))
                .Where(p => p != null)
                .Take(6) // Return top 6 recommendations
                .ToList();

            var response = new StyleThisResponse
            {
                SeedProduct = new ProductDto
                {
                    Id = product.Id,
                    Name = product.Name,
                    Brand = product.Brand,
                    Category = product.Category,
                    ImageUrl = ProductImageHelper.GetImageForProduct(product),
                    Colors = product.Colors.Select(c => c.Name).ToList(),
                    StyleTags = product.StyleTags.Select(t => t.Value).ToList(),
                    TrendTags = product.TrendTags.Select(t => t.Value).ToList()
                },
                RecommendedProducts = recommendedProducts.Select(p => new ProductDto
                {
                    Id = p!.Id,
                    Name = p.Name,
                    Brand = p.Brand,
                    Category = p.Category,
                    ImageUrl = ProductImageHelper.GetImageForProduct(p),
                    Colors = p.Colors.Select(c => c.Name).ToList(),
                    StyleTags = p.StyleTags.Select(t => t.Value).ToList(),
                    TrendTags = p.TrendTags.Select(t => t.Value).ToList()
                }).ToList(),
                Score = comprehensiveRecommendation.OverallScore
            };

            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"[STYLE-THIS] Authentication error: {ex.Message}");
            return Unauthorized(new { message = "You must be logged in to get styling recommendations." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[STYLE-THIS] Error generating recommendations: {ex.Message}");
            Console.WriteLine($"[STYLE-THIS] Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[STYLE-THIS] Inner exception: {ex.InnerException.Message}");
            }
            return StatusCode(500, new { 
                message = $"Error generating recommendations: {ex.Message}",
                details = ex.InnerException?.Message ?? ex.ToString()
            });
        }
    }

    /// <summary>
    /// Uploads a new product manually with image, color, brand, and other details.
    /// </summary>
    [HttpPost("manual")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [RequestSizeLimit(10_000_000)] // 10MB limit
    public async Task<ActionResult<ProductDto>> UploadManualProduct(
        [FromForm] ManualProductRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null) 
            return BadRequest(new { message = "Request is required." });
        
        if (string.IsNullOrWhiteSpace(request.Name)) 
            return BadRequest(new { message = "Name is required." });
        
        if (string.IsNullOrWhiteSpace(request.Brand)) 
            return BadRequest(new { message = "Brand is required." });
        
        if (string.IsNullOrWhiteSpace(request.Category)) 
            return BadRequest(new { message = "Category is required." });
        
        if (request.ImageFile == null || request.ImageFile.Length == 0)
        {
            return BadRequest(new { message = "Image file is required. Please select an image file." });
        }

        try
        {
            // Validate file type
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var fileExtension = Path.GetExtension(request.ImageFile.FileName)?.ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(fileExtension) || !allowedExtensions.Contains(fileExtension))
            {
                return BadRequest(new { message = $"Invalid file type. Allowed: {string.Join(", ", allowedExtensions)}" });
            }

            // Validate file size (max 5MB)
            if (request.ImageFile.Length > 5_000_000)
            {
                return BadRequest(new { message = "Image file is too large. Maximum size is 5MB." });
            }

            // Save the uploaded image
            string imageUrl;
            var fileName = request.ImageFile.FileName ?? "upload.jpg";
            
            // Create a memory stream copy to avoid stream position issues
            await using (var imageStream = request.ImageFile.OpenReadStream())
            {
                using var memoryStream = new MemoryStream();
                await imageStream.CopyToAsync(memoryStream, cancellationToken);
                memoryStream.Position = 0;
                
                imageUrl = await _imageStorage.SaveImageAsync(
                    memoryStream, 
                    fileName, 
                    cancellationToken);
            }

            // Parse colors from comma-separated string
            // Product requires at least one color, so use default if none provided
            var colors = string.IsNullOrWhiteSpace(request.Colors)
                ? new List<Color> { new Color("White") } // Default color
                : request.Colors.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(c => c.Trim())
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Select(c => new Color(c))
                    .ToList();
            
            // Ensure at least one color
            if (colors.Count == 0)
            {
                colors = new List<Color> { new Color("White") };
            }

            // Parse style tags (empty list is allowed)
            var styleTags = string.IsNullOrWhiteSpace(request.StyleTags)
                ? new List<StyleTag>()
                : request.StyleTags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Select(t => new StyleTag(t))
                    .ToList();

            // Parse trend tags (empty list is allowed)
            var trendTags = string.IsNullOrWhiteSpace(request.TrendTags)
                ? new List<TrendTag>()
                : request.TrendTags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Select(t => new TrendTag(t))
                    .ToList();

            // Get current user ID
            var userId = GetCurrentUserId();
            
            // Create the product
            var product = new Product(
                Guid.NewGuid(),
                userId,
                request.Name,
                request.Brand,
                colors,
                request.Category,
                styleTags,
                trendTags,
                imageUrl);

            // Save to catalog
            await _productCatalog.AddProductAsync(product, cancellationToken);

            // Return as DTO - use the uploaded image URL directly
            var productDto = new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Category = product.Category,
                ImageUrl = imageUrl, // Use the actual uploaded image URL, not helper
                Colors = product.Colors.Select(c => c.Name).ToList(),
                StyleTags = product.StyleTags.Select(t => t.Value).ToList(),
                TrendTags = product.TrendTags.Select(t => t.Value).ToList()
            };

            return Ok(productDto);
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"[PRODUCT UPLOAD] Authentication error: {ex.Message}");
            return Unauthorized(new { message = "You must be logged in to upload products." });
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.Message.Contains("no such column: p.UserId") || ex.Message.Contains("UserId"))
        {
            Console.WriteLine($"[PRODUCT UPLOAD] Database schema error: {ex.Message}");
            return StatusCode(500, new { 
                message = "Database schema is out of date. Please restart the application to apply migrations.",
                details = "The UserId column is missing from the Products table. This will be fixed automatically when the application restarts."
            });
        }
        catch (Exception ex)
        {
            // Log the full exception for debugging
            Console.WriteLine($"[PRODUCT UPLOAD] Error uploading product: {ex}");
            Console.WriteLine($"[PRODUCT UPLOAD] Stack trace: {ex.StackTrace}");
            
            return StatusCode(500, new { 
                message = $"Error uploading product: {ex.Message}",
                details = ex.InnerException?.Message ?? ex.ToString()
            });
        }
    }

    [HttpPost("import")]
    public async Task<ActionResult<Product>> Import([FromBody] ImportRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.Url)) return BadRequest("URL is required.");

        var product = await _zaraScraper.ScrapeAsync(request.Url, cancellationToken);
        if (product == null) return NotFound("Could not extract product from URL.");

        await _productCatalog.AddProductAsync(product, cancellationToken);
        return Ok(product);
    }

    public record ImportRequest(string Url);
    public record StyleThisRequest(Guid? UserId);
    
    public sealed class ManualProductRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Colors { get; set; } // Comma-separated: "Red, Blue, White"
        public string? StyleTags { get; set; } // Comma-separated: "Casual, Streetwear"
        public string? TrendTags { get; set; } // Comma-separated: "Spring 2024, Minimalist"
        public IFormFile? ImageFile { get; set; }
    }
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

public sealed class StyleThisResponse
{
    public ProductDto SeedProduct { get; set; } = null!;
    public List<ProductDto> RecommendedProducts { get; set; } = new();
    public double Score { get; set; }
}
