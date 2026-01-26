using System;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

public static class ProductImageHelper
{
    public static string GetImageForProduct(Product product)
    {

        if (!string.IsNullOrEmpty(product.ImageUrl))
        {

            if (product.ImageUrl.StartsWith("http://") ||
                product.ImageUrl.StartsWith("https://"))
            {

                return product.ImageUrl;
            }

            return product.ImageUrl;
        }

        return GetPlaceholderImageUrl(product.Id, product.Category);
    }

    private static string GetPlaceholderImageUrl(Guid productId, string category)
    {

        var guidBytes = productId.ToByteArray();
        var seed = Math.Abs(BitConverter.ToInt32(guidBytes, 0));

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

        return $"https://via.placeholder.com/{width}x{height}?text={category}";
    }
}
