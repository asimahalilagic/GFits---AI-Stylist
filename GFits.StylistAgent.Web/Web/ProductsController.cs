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

    [HttpGet]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            Console.WriteLine($"[PRODUCTS GET] Starting GetAll...");

            Guid userId;
            try
            {
                userId = GetCurrentUserId();
                Console.WriteLine($"[PRODUCTS GET] User ID: {userId}");
            }
            catch (UnauthorizedAccessException authEx)
            {
                Console.WriteLine($"[PRODUCTS GET] Authentication failed: {authEx.Message}");
                return Unauthorized(new { message = "You must be logged in to view products." });
            }

            Console.WriteLine($"[PRODUCTS GET] Fetching products from catalog...");
            IReadOnlyCollection<Product> products;
            try
            {
                products = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
                Console.WriteLine($"[PRODUCTS GET] Found {products.Count} products");
            }
            catch (Exception dbEx)
            {
                Console.WriteLine($"[PRODUCTS GET] Database error: {dbEx.Message}");
                Console.WriteLine($"[PRODUCTS GET] Database error type: {dbEx.GetType().Name}");
                Console.WriteLine($"[PRODUCTS GET] Stack trace: {dbEx.StackTrace}");
                if (dbEx.InnerException != null)
                {
                    Console.WriteLine($"[PRODUCTS GET] Inner exception: {dbEx.InnerException.Message}");
                }
                throw;
            }

            Console.WriteLine($"[PRODUCTS GET] Converting to DTOs...");
            var productDtos = new List<ProductDto>();

            foreach (var p in products)
            {
                try
                {
                    Console.WriteLine($"[PRODUCTS GET] Processing product: {p.Id} - {p.Name}");

                    var dto = new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Brand = p.Brand,
            Category = p.Category,
            ImageUrl = ProductImageHelper.GetImageForProduct(p),
                        Colors = p.Colors?.Select(c => c.Name).ToList() ?? new List<string>(),
                        StyleTags = p.StyleTags?.Select(t => t.Value).ToList() ?? new List<string>(),
                        TrendTags = p.TrendTags?.Select(t => t.Value).ToList() ?? new List<string>()
                    };

                    productDtos.Add(dto);
                    Console.WriteLine($"[PRODUCTS GET] Product {p.Id} converted successfully");
                }
                catch (Exception dtoEx)
                {
                    Console.WriteLine($"[PRODUCTS GET] Error converting product {p.Id}: {dtoEx.Message}");
                    Console.WriteLine($"[PRODUCTS GET] DTO conversion stack trace: {dtoEx.StackTrace}");

                }
            }

            Console.WriteLine($"[PRODUCTS GET] Returning {productDtos.Count} product DTOs");
        return Ok(productDtos);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to view products." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PRODUCTS GET] Error getting products: {ex.Message}");
            Console.WriteLine($"[PRODUCTS GET] Error type: {ex.GetType().Name}");
            Console.WriteLine($"[PRODUCTS GET] Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[PRODUCTS GET] Inner exception: {ex.InnerException.Message}");
                Console.WriteLine($"[PRODUCTS GET] Inner exception type: {ex.InnerException.GetType().Name}");
            }
            return StatusCode(500, new {
                message = $"Error getting products: {ex.Message}",
                details = ex.InnerException?.Message ?? ex.ToString(),
                exceptionType = ex.GetType().Name
            });
        }
    }

    [HttpGet("{id:guid}")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<ActionResult<ProductDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        try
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
            ImageUrl = ProductImageHelper.GetImageForProduct(product),
            Colors = product.Colors?.Select(c => c?.Name).Where(n => !string.IsNullOrEmpty(n)).ToList() ?? new List<string>(),
            StyleTags = product.StyleTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>(),
            TrendTags = product.TrendTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>()
        };

        return Ok(productDto);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "You must be logged in to view products." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PRODUCTS] Error getting product: {ex.Message}");
            return StatusCode(500, new { message = $"Error getting product: {ex.Message}" });
        }
    }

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

            UserProfile? userProfile = await _userProfileRepository.GetByIdAsync(userId, cancellationToken);

            var allProducts = await _productCatalog.GetAvailableProductsAsync(userId, cancellationToken);
            var availableProducts = allProducts.Where(p => p.Id != id).ToList();

            if (availableProducts.Count == 0)
            {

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
                        Colors = product.Colors?.Select(c => c?.Name).Where(n => !string.IsNullOrEmpty(n)).ToList() ?? new List<string>(),
                        StyleTags = product.StyleTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>(),
                        TrendTags = product.TrendTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>()
                    },
                    RecommendedProducts = new List<ProductDto>(),
                    Score = 0
                });
            }

            Console.WriteLine($"[STYLE-THIS] Found {availableProducts.Count} products for recommendations (user: {userId}, seed: {id})");

            GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ComprehensiveRecommendation comprehensiveRecommendation;
            try
            {
                var context = new GFits.StylistAgent.Application.MultiAlgorithmRecommendation.RecommendationContext
                {

                };

                comprehensiveRecommendation = await _multiAlgorithmService.RecommendForProductAsync(
                    id,
                    userId,
                    userProfile,
                    context,
                    cancellationToken);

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

                return Ok(new StyleThisResponse
                {
                    SeedProduct = new ProductDto
                    {
                        Id = product.Id,
                        Name = product.Name,
                        Brand = product.Brand,
                        Category = product.Category,
                        ImageUrl = ProductImageHelper.GetImageForProduct(product),
                        Colors = product.Colors?.Select(c => c?.Name).Where(n => !string.IsNullOrEmpty(n)).ToList() ?? new List<string>(),
                        StyleTags = product.StyleTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>(),
                        TrendTags = product.TrendTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>()
                    },
                    RecommendedProducts = new List<ProductDto>(),
                    Score = 0
                });
            }
            catch (Exception ex)
            {

                Console.WriteLine($"[STYLE-THIS] Multi-algorithm recommendation error: {ex.Message}");
                Console.WriteLine($"[STYLE-THIS] Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"[STYLE-THIS] Inner exception: {ex.InnerException.Message}");
                }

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
                            Colors = p.Colors?.Select(c => c?.Name).Where(n => !string.IsNullOrEmpty(n)).ToList() ?? new List<string>(),
                            StyleTags = p.StyleTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>(),
                            TrendTags = p.TrendTags?.Select(t => t?.Value).Where(v => !string.IsNullOrEmpty(v)).ToList() ?? new List<string>()
                        }).ToList(),
                        Score = fallbackRecommendation.Score
                    });
                }
                catch (Exception fallbackEx)
                {
                    Console.WriteLine($"[STYLE-THIS] Fallback also failed: {fallbackEx.Message}");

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

            var recommendedProducts = comprehensiveRecommendation.RankedProductIds
                .Select(productId => allProducts.FirstOrDefault(p => p.Id == productId))
                .Where(p => p != null)
                .Take(6)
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

    [HttpPost("manual")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [RequestSizeLimit(10_000_000)]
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
            Console.WriteLine($"[PRODUCT UPLOAD] Starting upload process...");
            Console.WriteLine($"[PRODUCT UPLOAD] Product Name: {request.Name}");
            Console.WriteLine($"[PRODUCT UPLOAD] Brand: {request.Brand}");
            Console.WriteLine($"[PRODUCT UPLOAD] Category: {request.Category}");
            Console.WriteLine($"[PRODUCT UPLOAD] Image file name: {request.ImageFile?.FileName}");
            Console.WriteLine($"[PRODUCT UPLOAD] Image file size: {request.ImageFile?.Length} bytes");

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var fileExtension = Path.GetExtension(request.ImageFile.FileName)?.ToLowerInvariant();
            Console.WriteLine($"[PRODUCT UPLOAD] File extension: {fileExtension}");

            if (string.IsNullOrWhiteSpace(fileExtension) || !allowedExtensions.Contains(fileExtension))
            {
                Console.WriteLine($"[PRODUCT UPLOAD] Invalid file type: {fileExtension}");
                return BadRequest(new { message = $"Invalid file type. Allowed: {string.Join(", ", allowedExtensions)}" });
            }

            if (request.ImageFile.Length > 5_000_000)
            {
                Console.WriteLine($"[PRODUCT UPLOAD] File too large: {request.ImageFile.Length} bytes");
                return BadRequest(new { message = "Image file is too large. Maximum size is 5MB." });
            }

            Console.WriteLine($"[PRODUCT UPLOAD] Saving image...");
            string imageUrl;
            var fileName = request.ImageFile.FileName ?? "upload.jpg";

            try
            {

            await using (var imageStream = request.ImageFile.OpenReadStream())
            {
                using var memoryStream = new MemoryStream();
                await imageStream.CopyToAsync(memoryStream, cancellationToken);
                memoryStream.Position = 0;

                    Console.WriteLine($"[PRODUCT UPLOAD] Calling SaveImageAsync...");
                imageUrl = await _imageStorage.SaveImageAsync(
                    memoryStream,
                    fileName,
                    cancellationToken);
                    Console.WriteLine($"[PRODUCT UPLOAD] Image saved successfully. URL: {imageUrl}");
                }
            }
            catch (Exception imgEx)
            {
                Console.WriteLine($"[PRODUCT UPLOAD] Error saving image: {imgEx.Message}");
                Console.WriteLine($"[PRODUCT UPLOAD] Image save stack trace: {imgEx.StackTrace}");
                throw;
            }

            var colors = string.IsNullOrWhiteSpace(request.Colors)
                ? new List<Color> { new Color("White") }
                : request.Colors.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(c => c.Trim())
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Select(c => new Color(c))
                    .ToList();

            if (colors.Count == 0)
            {
                colors = new List<Color> { new Color("White") };
            }

            var styleTags = string.IsNullOrWhiteSpace(request.StyleTags)
                ? new List<StyleTag>()
                : request.StyleTags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Select(t => new StyleTag(t))
                    .ToList();

            var trendTags = string.IsNullOrWhiteSpace(request.TrendTags)
                ? new List<TrendTag>()
                : request.TrendTags.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Select(t => new TrendTag(t))
                    .ToList();

            Guid userId;
            try
            {
                userId = GetCurrentUserId();
                Console.WriteLine($"[PRODUCT UPLOAD] User ID: {userId}");
            }
            catch (UnauthorizedAccessException authEx)
            {
                Console.WriteLine($"[PRODUCT UPLOAD] Authentication failed: {authEx.Message}");
                return Unauthorized(new { message = "You must be logged in to upload products." });
            }

            Console.WriteLine($"[PRODUCT UPLOAD] Creating Product object...");
            Product product;
            try
            {
                product = new Product(
                Guid.NewGuid(),
                userId,
                request.Name,
                request.Brand,
                colors,
                request.Category,
                styleTags,
                trendTags,
                imageUrl);
                Console.WriteLine($"[PRODUCT UPLOAD] Product object created. ID: {product.Id}");
            }
            catch (Exception prodEx)
            {
                Console.WriteLine($"[PRODUCT UPLOAD] Error creating Product object: {prodEx.Message}");
                Console.WriteLine($"[PRODUCT UPLOAD] Product creation stack trace: {prodEx.StackTrace}");
                throw;
            }

            Console.WriteLine($"[PRODUCT UPLOAD] Saving product to database...");
            try
            {
            await _productCatalog.AddProductAsync(product, cancellationToken);
                Console.WriteLine($"[PRODUCT UPLOAD] Product saved to database successfully.");
            }
            catch (Exception dbEx)
            {
                Console.WriteLine($"[PRODUCT UPLOAD] Error saving to database: {dbEx.Message}");
                Console.WriteLine($"[PRODUCT UPLOAD] Database error type: {dbEx.GetType().Name}");
                Console.WriteLine($"[PRODUCT UPLOAD] Database error stack trace: {dbEx.StackTrace}");
                if (dbEx.InnerException != null)
                {
                    Console.WriteLine($"[PRODUCT UPLOAD] Inner exception: {dbEx.InnerException.Message}");
                }
                throw;
            }

            var productDto = new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Category = product.Category,
                ImageUrl = imageUrl,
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
        catch (System.Security.SecurityException ex)
        {
            Console.WriteLine($"[PRODUCT UPLOAD] Security error: {ex.Message}");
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

            Console.WriteLine($"[PRODUCT UPLOAD] Error uploading product: {ex}");
            Console.WriteLine($"[PRODUCT UPLOAD] Exception type: {ex.GetType().Name}");
            Console.WriteLine($"[PRODUCT UPLOAD] Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[PRODUCT UPLOAD] Inner exception: {ex.InnerException.Message}");
                Console.WriteLine($"[PRODUCT UPLOAD] Inner exception type: {ex.InnerException.GetType().Name}");
            }

            return StatusCode(500, new {
                message = $"Error uploading product: {ex.Message}",
                details = ex.InnerException?.Message ?? ex.ToString(),
                exceptionType = ex.GetType().Name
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
        public string? Colors { get; set; }
        public string? StyleTags { get; set; }
        public string? TrendTags { get; set; }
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
