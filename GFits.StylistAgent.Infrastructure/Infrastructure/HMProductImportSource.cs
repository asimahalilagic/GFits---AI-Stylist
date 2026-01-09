using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

public sealed class HMProductImportSource : IProductImportSource
{
    private readonly GFitsDbContext _dbContext;

    public string Name => "H&M";

    public HMProductImportSource(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task ImportAsync(CancellationToken cancellationToken = default)
    {
        // DISABLED: Products must be added manually by users with their UserId.
        // Automatic product import is disabled - users create their own product catalog.
        return;
        
        // OLD CODE - DISABLED:
        /*
         bool anyHMProducts = await _dbContext.Products
            .AnyAsync(p => p.Brand == "H&M", cancellationToken)
            .ConfigureAwait(false);

        if (anyHMProducts)
        {
            return;
        }

        var products = new List<Product>
        {
            new Product(Guid.NewGuid(), "Standard Fit Crewneck Tee", "H&M", new[] { new Color("Melange Grey") }, "Tops", new[] { new StyleTag("Basic"), new StyleTag("Comfort") }, new[] { new TrendTag("Everyday") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Relaxed Fit Denim Jeans", "H&M", new[] { new Color("Washed Blue") }, "Bottoms", new[] { new StyleTag("Casual"), new StyleTag("Durable") }, new[] { new TrendTag("Vintage") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Fine Knit Cardigan", "H&M", new[] { new Color("Camel") }, "Tops", new[] { new StyleTag("Versatile"), new StyleTag("Casual") }, new[] { new TrendTag("Modern") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Water Repellent Parka", "H&M", new[] { new Color("Dark Olive") }, "Outerwear", new[] { new StyleTag("Functional"), new StyleTag("Utility") }, new[] { new TrendTag("Outdoor") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Long Sleeve Oxford Shirt", "H&M", new[] { new Color("Light Blue") }, "Tops", new[] { new StyleTag("Classic"), new StyleTag("Professional") }, new[] { new TrendTag("Preppy") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Pleated Chiffon Dress", "H&M", new[] { new Color("Soft Rose") }, "Dresses", new[] { new StyleTag("Romantic"), new StyleTag("Lightweight") }, new[] { new TrendTag("Summer") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Oversized Graphic Hoodie", "H&M", new[] { new Color("Black") }, "Tops", new[] { new StyleTag("Streetwear"), new StyleTag("Youthful") }, new[] { new TrendTag("Urban") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Chino Shorts", "H&M", new[] { new Color("Beige") }, "Bottoms", new[] { new StyleTag("Casual"), new StyleTag("Summer") }, new[] { new TrendTag("Classic") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Ribbed Beanie", "H&M", new[] { new Color("Mustard") }, "Accessories", new[] { new StyleTag("Cozy"), new StyleTag("Warm") }, new[] { new TrendTag("Winter") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Chelsea Boots", "H&M", new[] { new Color("Brown") }, "Shoes", new[] { new StyleTag("Smart Casual"), new StyleTag("Rugged") }, new[] { new TrendTag("Classic") }, imageUrl: null),
            new Product(Guid.NewGuid(), "V-neck Jersey Top", "H&M", new[] { new Color("Burgundy") }, "Tops", new[] { new StyleTag("Everyday"), new StyleTag("Soft") }, new[] { new TrendTag("Basic") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Paperbag Waist Trousers", "H&M", new[] { new Color("Sage Green") }, "Bottoms", new[] { new StyleTag("Trendy"), new StyleTag("Elegant") }, new[] { new TrendTag("Relaxed") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Faux Fur Jacket", "H&M", new[] { new Color("Cream") }, "Outerwear", new[] { new StyleTag("Cosy"), new StyleTag("Glamorous") }, new[] { new TrendTag("Statement") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Knitted Scarf", "H&M", new[] { new Color("Charcoal") }, "Accessories", new[] { new StyleTag("Winter"), new StyleTag("Cozy") }, new[] { new TrendTag("Essential") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Low Rise Flare Jeans", "H&M", new[] { new Color("Light Indigo") }, "Bottoms", new[] { new StyleTag("Retro"), new StyleTag("Stylized") }, new[] { new TrendTag("Y2K") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Sleeveless Satin Blouse", "H&M", new[] { new Color("Navy Blue") }, "Tops", new[] { new StyleTag("Chic"), new StyleTag("Polished") }, new[] { new TrendTag("Modern") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Canvas Belt", "H&M", new[] { new Color("Khaki") }, "Accessories", new[] { new StyleTag("Rugged"), new StyleTag("Utility") }, new[] { new TrendTag("Basic") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Espadrilles", "H&M", new[] { new Color("Nautical Stripe") }, "Shoes", new[] { new StyleTag("Beachwear"), new StyleTag("Casual") }, new[] { new TrendTag("Summer") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Ribbed Cycling Shorts", "H&M", new[] { new Color("Powder Blue") }, "Bottoms", new[] { new StyleTag("Gym"), new StyleTag("Active") }, new[] { new TrendTag("Sporty") }, imageUrl: null),
            new Product(Guid.NewGuid(), "A-line Skirt", "H&M", new[] { new Color("Checkered Grey") }, "Bottoms", new[] { new StyleTag("Vintage"), new StyleTag("Preppy") }, new[] { new TrendTag("Classic") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Lace Bodysuit", "H&M", new[] { new Color("Deep Red") }, "Tops", new[] { new StyleTag("Sensual"), new StyleTag("Delicate") }, new[] { new TrendTag("Midnight") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Wool Fedora Hat", "H&M", new[] { new Color("Black") }, "Accessories", new[] { new StyleTag("Stylish"), new StyleTag("Bold") }, new[] { new TrendTag("Autumn") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Quilted Handbag", "H&M", new[] { new Color("Gold") }, "Accessories", new[] { new StyleTag("Dazzling"), new StyleTag("Dressy") }, new[] { new TrendTag("Glam") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Cotton Pajama Set", "H&M", new[] { new Color("White"), new Color("Blue Stripe") }, "Tops", new[] { new StyleTag("Cozy"), new StyleTag("Home") }, new[] { new TrendTag("Sleepwear") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Bomber Jacket", "H&M", new[] { new Color("Satin Green") }, "Outerwear", new[] { new StyleTag("Athletic"), new StyleTag("Urban") }, new[] { new TrendTag("Sport") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Platform Loafers", "H&M", new[] { new Color("Black Shine") }, "Shoes", new[] { new StyleTag("Edgy"), new StyleTag("Modern") }, new[] { new TrendTag("Gothic") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Flannel Check Shirt", "H&M", new[] { new Color("Red"), new Color("Black") }, "Tops", new[] { new StyleTag("Rustic"), new StyleTag("Comfort") }, new[] { new TrendTag("Autumn") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Corduroy Skirt", "H&M", new[] { new Color("Mustard") }, "Bottoms", new[] { new StyleTag("Retro"), new StyleTag("Wale") }, new[] { new TrendTag("Vintage") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Sunglasses", "H&M", new[] { new Color("Tortoiseshell") }, "Accessories", new[] { new StyleTag("Trendy"), new StyleTag("Essential") }, new[] { new TrendTag("Summer") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Rain Boots", "H&M", new[] { new Color("Yellow") }, "Shoes", new[] { new StyleTag("Practical"), new StyleTag("Vivid") }, new[] { new TrendTag("Rainy") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Messenger Bag", "H&M", new[] { new Color("Grey Fabric") }, "Accessories", new[] { new StyleTag("Daily"), new StyleTag("Modern") }, new[] { new TrendTag("Casual") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Plaid Scarf", "H&M", new[] { new Color("Brown Mix") }, "Accessories", new[] { new StyleTag("Classic"), new StyleTag("Traditional") }, new[] { new TrendTag("Winter") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Hooded Windbreaker", "H&M", new[] { new Color("Teal") }, "Outerwear", new[] { new StyleTag("Active"), new StyleTag("Lightweight") }, new[] { new TrendTag("Outdoor") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Graphic Sweatshirt", "H&M", new[] { new Color("White") }, "Tops", new[] { new StyleTag("Pop"), new StyleTag("Casual") }, new[] { new TrendTag("Urban") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Stretch Slim Trousers", "H&M", new[] { new Color("Charcoal") }, "Bottoms", new[] { new StyleTag("Formal"), new StyleTag("Sleek") }, new[] { new TrendTag("Modern") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Dungarees", "H&M", new[] { new Color("Denim Blue") }, "Bottoms", new[] { new StyleTag("Charming"), new StyleTag("Casual") }, new[] { new TrendTag("Retro") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Slip-on Trainers", "H&M", new[] { new Color("White Canvas") }, "Shoes", new[] { new StyleTag("Easy"), new StyleTag("Lightweight") }, new[] { new TrendTag("Summer") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Velvet Tank Top", "H&M", new[] { new Color("Emerald") }, "Tops", new[] { new StyleTag("Elegant"), new StyleTag("Dusk") }, new[] { new TrendTag("Luxe") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Wrap Skirt", "H&M", new[] { new Color("Burnt Orange") }, "Bottoms", new[] { new StyleTag("Flirty"), new StyleTag("Summer") }, new[] { new TrendTag("Resort") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Bucket Hat", "H&M", new[] { new Color("Neon Yellow") }, "Accessories", new[] { new StyleTag("Bold"), new StyleTag("Youthful") }, new[] { new TrendTag("Festival") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Faux Leather Trousers", "H&M", new[] { new Color("Black") }, "Bottoms", new[] { new StyleTag("Edgy"), new StyleTag("Modern") }, new[] { new TrendTag("Chic") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Tiered Cotton Dress", "H&M", new[] { new Color("Sky Blue") }, "Dresses", new[] { new StyleTag("Breezy"), new StyleTag("Sweet") }, new[] { new TrendTag("Spring") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Gold Link Necklace", "H&M", new[] { new Color("Gold") }, "Accessories", new[] { new StyleTag("Minimalist"), new StyleTag("Luxe") }, new[] { new TrendTag("Essential") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Slide Sandals", "H&M", new[] { new Color("Tan") }, "Shoes", new[] { new StyleTag("Simple"), new StyleTag("Comfortable") }, new[] { new TrendTag("Resort") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Mesh Sleeve Top", "H&M", new[] { new Color("Black") }, "Tops", new[] { new StyleTag("Modern"), new StyleTag("Graphic") }, new[] { new TrendTag("Evening") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Cable Knit Sweater", "H&M", new[] { new Color("Oatmeal") }, "Tops", new[] { new StyleTag("Rustic"), new StyleTag("Cozy") }, new[] { new TrendTag("Winter") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Checked Suit Trousers", "H&M", new[] { new Color("Navy") }, "Bottoms", new[] { new StyleTag("Smart"), new StyleTag("Traditional") }, new[] { new TrendTag("Business") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Suede Belt", "H&M", new[] { new Color("Grey") }, "Accessories", new[] { new StyleTag("Subtle"), new StyleTag("Refined") }, new[] { new TrendTag("Minimal") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Jersey Leggings", "H&M", new[] { new Color("Black") }, "Bottoms", new[] { new StyleTag("Essential"), new StyleTag("Home") }, new[] { new TrendTag("Basic") }, imageUrl: null),
            new Product(Guid.NewGuid(), Guid.Empty, "Holographic Backpack", "H&M", new[] { new Color("Iridescent") }, "Accessories", new[] { new StyleTag("Funky"), new StyleTag("Vivid") }, new[] { new TrendTag("Y2K") }, imageUrl: null)
        };

        await _dbContext.Products.AddRangeAsync(products, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        */
    }
}
