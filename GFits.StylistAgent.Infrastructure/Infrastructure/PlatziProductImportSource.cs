using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// Imports products from Platzi Fake Store API (https://api.escuelajs.co/api/v1/products)
/// </summary>
public sealed class PlatziProductImportSource : IProductImportSource
{
    private readonly GFitsDbContext _dbContext;
    private readonly HttpClient _httpClient;
    private readonly ILogger<PlatziProductImportSource> _logger;
    private const string ApiBaseUrl = "https://api.escuelajs.co/api/v1";

    public string Name => "Platzi Fake Store";

    public PlatziProductImportSource(GFitsDbContext dbContext, HttpClient httpClient, ILogger<PlatziProductImportSource> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task ImportAsync(CancellationToken cancellationToken = default)
    {
        // DISABLED: Products must be added manually by users with their UserId.
        // Automatic product import is disabled - users create their own product catalog.
        await Task.CompletedTask;
        
        /* OLD CODE - DISABLED (needs userId parameter):
        _logger.LogInformation("Starting import from Platzi Fake Store API");

        try
        {
            // Step 1: Delete all existing products
            _logger.LogInformation("Deleting all existing products...");
            var existingProducts = await _dbContext.Products.ToListAsync(cancellationToken).ConfigureAwait(false);
            _dbContext.Products.RemoveRange(existingProducts);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Deleted {Count} existing products", existingProducts.Count);

            // Step 2: Get clothing category IDs from Platzi API
            _logger.LogInformation("Fetching categories from Platzi Fake Store API...");
            var clothingCategoryIds = await GetClothingCategoryIdsAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Found {Count} clothing category IDs: {CategoryIds}", clothingCategoryIds.Count, string.Join(", ", clothingCategoryIds));

            // Step 3: Fetch products from Platzi API
            _logger.LogInformation("Fetching products from Platzi Fake Store API...");
            var products = await FetchProductsFromApiAsync(cancellationToken).ConfigureAwait(false);
            
            if (products.Count == 0)
            {
                _logger.LogWarning("No products fetched from Platzi API");
                return;
            }

            _logger.LogInformation("Fetched {Count} products from API", products.Count);

            // Step 4: Filter to only clothing products
            var clothingProducts = products.Where(p => IsClothingProduct(p, clothingCategoryIds)).ToList();
            _logger.LogInformation("Filtered to {Count} clothing products out of {Total} total products", clothingProducts.Count, products.Count);

            // Step 5: Map and save products
            var mappedProducts = MapToDomainProducts(clothingProducts);
            _logger.LogInformation("Mapped {Count} products to domain entities", mappedProducts.Count);

            await _dbContext.Products.AddRangeAsync(mappedProducts, cancellationToken).ConfigureAwait(false);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Successfully imported {Count} clothing products from Platzi Fake Store", mappedProducts.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing products from Platzi Fake Store API");
            throw;
        }
    }

    private async Task<List<PlatziProduct>> FetchProductsFromApiAsync(CancellationToken cancellationToken)
    {
        var products = new List<PlatziProduct>();
        var offset = 0;
        const int limit = 100; // API supports pagination
        
        while (true)
        {
            var url = $"{ApiBaseUrl}/products?offset={offset}&limit={limit}";
            _logger.LogDebug("Fetching products from: {Url}", url);

            try
            {
                var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Failed to fetch products: {StatusCode}", response.StatusCode);
                    break;
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var batch = JsonSerializer.Deserialize<List<PlatziProduct>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (batch == null || batch.Count == 0)
                {
                    break; // No more products
                }

                products.AddRange(batch);
                _logger.LogDebug("Fetched {Count} products in this batch (total: {Total})", batch.Count, products.Count);

                // If we got less than the limit, we've reached the end
                if (batch.Count < limit)
                {
                    break;
                }

                offset += limit;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching products batch at offset {Offset}", offset);
                break;
            }
        }

        return products;
    }

    private async Task<List<int>> GetClothingCategoryIdsAsync(CancellationToken cancellationToken)
    {
        var clothingCategoryIds = new List<int>();
        
        try
        {
            var url = $"{ApiBaseUrl}/categories";
            _logger.LogDebug("Fetching categories from: {Url}", url);

            var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var categories = JsonSerializer.Deserialize<List<PlatziCategory>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (categories != null)
                {
                    // Filter categories that are clothing-related
                    var clothingKeywords = new[] { "clothes", "clothing", "fashion", "apparel", "wear" };
                    
                    foreach (var category in categories)
                    {
                        var categoryName = category.Name?.ToLowerInvariant() ?? "";
                        
                        // Check if category name contains clothing keywords
                        if (clothingKeywords.Any(keyword => categoryName.Contains(keyword)))
                        {
                            clothingCategoryIds.Add(category.Id);
                            _logger.LogDebug("Found clothing category: {CategoryId} - {CategoryName}", category.Id, category.Name);
                        }
                    }
                }
            }
            else
            {
                _logger.LogWarning("Failed to fetch categories: {StatusCode}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error fetching categories, will use keyword-based filtering");
        }

        // If no categories found via API, use default clothing category IDs (Platzi typically uses 1 for Clothes)
        if (clothingCategoryIds.Count == 0)
        {
            _logger.LogInformation("No clothing categories found via API, using default category ID 1");
            clothingCategoryIds.Add(1); // Default: Clothes category in Platzi API
        }

        return clothingCategoryIds;
    }

    private bool IsClothingProduct(PlatziProduct product, List<int> clothingCategoryIds)
    {
        var categoryName = product.Category?.Name?.ToLowerInvariant() ?? "";
        var title = product.Title?.ToLowerInvariant() ?? "";
        var description = product.Description?.ToLowerInvariant() ?? "";
        var combined = $"{categoryName} {title} {description}";

        // PRIORITY 0: Exclude memes and non-clothing items FIRST (before any inclusion logic)
        var strictExcludeKeywords = new[]
        {
            // Memes and internet content
            "meme", "memes", "gif", "gifs", "image", "images", "picture", "pictures", 
            "photo", "photos", "photography", "wallpaper", "wallpapers", "poster", "posters", 
            "sticker", "stickers", "decoration", "art", "print", "canvas",
            
            // Electronics
            "laptop", "computer", "pc", "macbook", "notebook", "desktop",
            "phone", "smartphone", "iphone", "android", "mobile phone", "cell phone",
            "tablet", "ipad", "kindle", "e-reader",
            "tv", "television", "monitor", "screen", "display",
            "camera", "gopro", "dslr", "digital camera",
            "headphone", "earbuds", "speaker", "sound system", "audio",
            "smartwatch", "fitness tracker",
            "gaming console", "playstation", "xbox", "nintendo", "switch",
            "usb", "cable", "charger", "power bank", "battery",
            
            // Furniture & Home
            "furniture", "chair", "table", "desk", "sofa", "couch", "bed", "mattress",
            "lamp", "lighting", "bulb", "light fixture",
            "curtain", "rug", "carpet", "blanket", "pillow",
            "shelf", "cabinet", "drawer", "wardrobe",
            
            // Kitchen & Appliances
            "kitchen", "appliance", "refrigerator", "fridge", "microwave", "oven",
            "blender", "mixer", "toaster", "coffee maker", "kettle",
            "cutlery", "utensil", "knife", "fork", "spoon",
            
            // Other non-clothing
            "textbook", "novel", "magazine", "book", "ebook",
            "toy", "doll", "puzzle", "board game", "game",
            "tool", "hardware", "screwdriver", "hammer", "drill",
            "vehicle", "bike", "motorcycle", "car", "bicycle",
            "gym equipment", "fitness equipment", "dumbbell", "barbell",
            "makeup", "perfume", "skincare", "cosmetic", "lipstick",
            "food", "beverage", "snack", "grocery", "drink",
            "cd", "dvd", "vinyl", "record", "album",
            "software", "app", "application", "program"
        };
        
        // If it contains ANY strict exclude keyword, immediately exclude it
        if (strictExcludeKeywords.Any(keyword => combined.Contains(keyword)))
        {
            return false;
        }

        // PRIORITY 1: If it's in a clothing category ID, check if it has clothing keywords
        var isInClothingCategory = product.Category?.Id != null && clothingCategoryIds.Contains(product.Category.Id);
        
        if (isInClothingCategory)
        {
            // Even if in clothing category, require at least ONE clothing keyword in TITLE or DESCRIPTION
            // (not just category name) to be sure it's actually clothing
            var titleAndDescription = $"{title} {description}";
            var hasClothingKeywordInContent = HasClothingKeywords(titleAndDescription);
            if (!hasClothingKeywordInContent)
            {
                return false; // In clothing category but no clothing keywords in title/description = likely misclassified (meme, etc.)
            }
            
            return true; // In clothing category AND has clothing keywords in title/description
        }

        // PRIORITY 2: Must have clothing keywords to be included
        var hasClothingKeywords = HasClothingKeywords(combined);
        if (!hasClothingKeywords)
        {
            return false; // No clothing keywords = not clothing
        }

        // PRIORITY 3: If category name suggests clothing AND has keywords, include it
        if (categoryName.Contains("clothes") || categoryName.Contains("clothing") || 
            categoryName.Contains("fashion") || categoryName.Contains("apparel"))
        {
            return true;
        }

        // If it has clothing keywords but category doesn't match, still include (might be miscategorized)
        return true;
    }

    private bool HasClothingKeywords(string text)
    {
        var clothingKeywords = new[]
        {
            // General clothing terms
            "clothes", "clothing", "apparel", "fashion", "wear", "outfit", "garment",
            
            // Tops
            "shirt", "blouse", "top", "t-shirt", "tshirt", "tee", "sweater", "cardigan",
            "hoodie", "sweatshirt", "pullover", "jumper", "tank", "camisole",
            "polo", "tunic", "crop", "bodysuit", "turtleneck",
            
            // Bottoms
            "pants", "trousers", "jeans", "denim", "shorts", "skirt", "leggings",
            "joggers", "sweatpants", "chinos", "cargo", "palazzo", "culottes",
            
            // Dresses
            "dress", "gown", "frock", "romper", "jumpsuit",
            
            // Outerwear
            "jacket", "coat", "blazer", "vest", "outerwear", "parka", "bomber",
            "trench", "raincoat", "windbreaker",
            
            // Footwear
            "shoes", "boots", "sneakers", "trainers", "heels", "sandals", "slippers",
            "loafers", "oxfords", "flats", "pumps", "stilettos", "wedges", "mules",
            "flip", "hiking", "ankle boots",
            
            // Accessories (but be careful - bags can be non-clothing)
            "hat", "cap", "beanie", "beret", "scarf", "belt",
            "sunglasses", "eyewear",
            
            // Other clothing items
            "suit", "tie", "suspenders", "socks", "stockings", "tights",
            "gloves", "mittens", "underwear", "lingerie",
            "swimwear", "bikini", "swimsuit", "trunks"
        };

        return clothingKeywords.Any(keyword => text.Contains(keyword));
    }

    private List<Product> MapToDomainProducts(List<PlatziProduct> platziProducts)
    {
        var domainProducts = new List<Product>();

        foreach (var platziProduct in platziProducts)
        {
            try
            {
                // Map category from Platzi to our categories
                var category = MapCategory(platziProduct.Category?.Name ?? "");

                // Extract colors from title/description or use default
                var colors = ExtractColors(platziProduct.Title, platziProduct.Description);

                // Extract style tags from title and description
                var styleTags = ExtractStyleTags(platziProduct.Title, platziProduct.Description);

                // Extract trend tags
                var trendTags = ExtractTrendTags(platziProduct.Title, platziProduct.Description, category);

                // Get the first image URL (Platzi provides an array of image URLs)
                var imageUrl = platziProduct.Images != null && platziProduct.Images.Count > 0
                    ? platziProduct.Images[0]
                    : null;

                // Create a deterministic GUID from Platzi's ID
                var productId = CreateDeterministicGuid(platziProduct.Id);

                var domainProduct = new Product(
                    productId,
                    platziProduct.Title,
                    "Platzi Store", // Brand name
                    colors,
                    category,
                    styleTags,
                    trendTags,
                    imageUrl
                );

                domainProducts.Add(domainProduct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to map product {ProductId}: {Title}", platziProduct.Id, platziProduct.Title);
                // Continue with next product
            }
        }

        return domainProducts;
    }

    private string MapCategory(string platziCategoryName)
    {
        // Map Platzi categories to our categories
        var categoryLower = platziCategoryName.ToLowerInvariant();

        if (categoryLower.Contains("shirt") || categoryLower.Contains("top") || categoryLower.Contains("blouse") ||
            categoryLower.Contains("t-shirt") || categoryLower.Contains("tshirt") || categoryLower.Contains("sweater"))
            return "Tops";

        if (categoryLower.Contains("pant") || categoryLower.Contains("jean") || categoryLower.Contains("trouser") ||
            categoryLower.Contains("short") || categoryLower.Contains("skirt"))
            return "Bottoms";

        if (categoryLower.Contains("dress") || categoryLower.Contains("gown"))
            return "Dresses";

        if (categoryLower.Contains("jacket") || categoryLower.Contains("coat") || categoryLower.Contains("blazer") ||
            categoryLower.Contains("outerwear"))
            return "Outerwear";

        if (categoryLower.Contains("shoe") || categoryLower.Contains("boot") || categoryLower.Contains("sneaker") ||
            categoryLower.Contains("heel") || categoryLower.Contains("sandal"))
            return "Shoes";

        if (categoryLower.Contains("bag") || categoryLower.Contains("wallet") || categoryLower.Contains("belt") ||
            categoryLower.Contains("hat") || categoryLower.Contains("scarf") || categoryLower.Contains("accessory"))
            return "Accessories";

        // Default to Tops if category doesn't match
        return "Tops";
    }

    private List<Color> ExtractColors(string title, string description)
    {
        var colors = new List<Color>();
        var text = $"{title} {description}".ToLowerInvariant();

        // Common color keywords
        var colorKeywords = new Dictionary<string, string>
        {
            { "black", "Black" },
            { "white", "White" },
            { "red", "Red" },
            { "blue", "Blue" },
            { "green", "Green" },
            { "yellow", "Yellow" },
            { "orange", "Orange" },
            { "purple", "Purple" },
            { "pink", "Pink" },
            { "brown", "Brown" },
            { "grey", "Grey" },
            { "gray", "Grey" },
            { "navy", "Navy" },
            { "beige", "Beige" },
            { "cream", "Cream" },
            { "tan", "Tan" },
            { "khaki", "Khaki" },
            { "olive", "Olive" },
            { "burgundy", "Burgundy" },
            { "maroon", "Maroon" }
        };

        foreach (var (keyword, colorName) in colorKeywords)
        {
            if (text.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                colors.Add(new Color(colorName));
                if (colors.Count >= 3) break; // Limit to 3 colors
            }
        }

        if (colors.Count == 0)
        {
            colors.Add(new Color("White")); // Default color
        }

        return colors;
    }

    private List<StyleTag> ExtractStyleTags(string title, string description)
    {
        var tags = new List<StyleTag>();
        var text = $"{title} {description}".ToLowerInvariant();

        var styleKeywords = new[]
        {
            ("casual", "Casual"),
            ("formal", "Formal"),
            ("sporty", "Sporty"),
            ("elegant", "Elegant"),
            ("classic", "Classic"),
            ("modern", "Modern"),
            ("vintage", "Vintage"),
            ("minimalist", "Minimalist"),
            ("comfortable", "Comfortable"),
            ("stylish", "Stylish")
        };

        foreach (var (keyword, tag) in styleKeywords)
        {
            if (text.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                tags.Add(new StyleTag(tag));
                if (tags.Count >= 4) break;
            }
        }

        if (tags.Count == 0)
        {
            tags.Add(new StyleTag("Casual"));
        }

        return tags;
    }

    private List<TrendTag> ExtractTrendTags(string title, string description, string category)
    {
        var tags = new List<TrendTag>();
        var text = $"{title} {description}".ToLowerInvariant();

        var trendKeywords = new[]
        {
            ("summer", "Summer"),
            ("winter", "Winter"),
            ("spring", "Spring"),
            ("essential", "Essential"),
            ("trendy", "Trendy"),
            ("popular", "Popular")
        };

        foreach (var (keyword, tag) in trendKeywords)
        {
            if (text.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                tags.Add(new TrendTag(tag));
                if (tags.Count >= 2) break;
            }
        }

        if (tags.Count == 0)
        {
            tags.Add(new TrendTag("Essential"));
        }

        return tags;
    }

    private Guid CreateDeterministicGuid(int platziId)
    {
        // Create a deterministic GUID from Platzi's ID using a seed
        // This ensures the same Platzi product always gets the same GUID
        // We'll create a GUID v4-like structure but with deterministic content
        var seedBytes = BitConverter.GetBytes(platziId);
        var guidBytes = new byte[16];
        
        // Use platziId to fill the GUID bytes deterministically
        for (int i = 0; i < 16; i++)
        {
            guidBytes[i] = (byte)((platziId * 31 + i * 17) % 256);
        }
        
        // Set version (4) and variant bits to make it a valid GUID
        guidBytes[7] = (byte)((guidBytes[7] & 0x0F) | 0x40); // Version 4
        guidBytes[8] = (byte)((guidBytes[8] & 0x3F) | 0x80); // Variant 10
        
        return new Guid(guidBytes);
        */
    }

    // DTOs for Platzi API response
    private class PlatziProduct
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Description { get; set; } = string.Empty;
        public List<string> Images { get; set; } = new();
        public PlatziCategory? Category { get; set; }
    }

    private class PlatziCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
    }
}

