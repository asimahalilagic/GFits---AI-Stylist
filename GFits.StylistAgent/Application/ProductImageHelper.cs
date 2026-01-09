using System;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Helper to assign diverse images to products based on their category and attributes.
/// Uses placeholder image services to generate unique images for each product.
/// </summary>
public static class ProductImageHelper
{
    public static string GetImageForProduct(Product product)
    {
        // If product already has a valid image URL, use it (especially from Platzi Fake Store API)
        if (!string.IsNullOrEmpty(product.ImageUrl))
        {
            // If it's already a full URL, return it directly (these are real image URLs from Platzi)
            if (product.ImageUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                product.ImageUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                // Use the real image URL from Platzi API (or any other real source)
                return product.ImageUrl;
            }
            // If it's a relative URL, return it as-is (frontend will prepend the base URL)
            return product.ImageUrl;
        }

        // Generate a unique placeholder image for each product
        return GetPlaceholderImageUrl(product.Id, product.Category);
    }

    /// <summary>
    /// Gets a unique placeholder image URL for a product using picsum.photos service.
    /// Each product gets a different image based on its GUID and category.
    /// </summary>
    private static string GetPlaceholderImageUrl(Guid productId, string category)
    {
        // Use product ID to generate a deterministic seed for the image
        // Convert GUID to a number for the seed
        var guidBytes = productId.ToByteArray();
        var seed = Math.Abs(BitConverter.ToInt32(guidBytes, 0));
        
        // Map category to image dimensions (width x height)
        var (width, height) = category.ToLowerInvariant() switch
        {
            "outerwear" => (400, 600),
            "tops" => (400, 500),
            "bottoms" => (400, 600),
            "dresses" => (400, 600),
            "shoes" => (600, 400),
            "accessories" => (500, 500),
            _ => (400, 500)
        };
        
        // Use picsum.photos service with seed to get unique but deterministic images
        // The seed ensures each product gets the same image each time
        // Each product gets a different seed, so each gets a different image
        return $"https://picsum.photos/seed/{productId:N}/{width}/{height}";
    }
}
