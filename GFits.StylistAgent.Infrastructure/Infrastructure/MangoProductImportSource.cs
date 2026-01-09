using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

public sealed class MangoProductImportSource : IProductImportSource
{
    private readonly GFitsDbContext _dbContext;

    public string Name => "Mango";

    public MangoProductImportSource(GFitsDbContext dbContext)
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
        bool anyMangoProducts = await _dbContext.Products
            .AnyAsync(p => p.Brand == "Mango", cancellationToken)
            .ConfigureAwait(false);

        if (anyMangoProducts)
        {
            return;
        }

        var products = new List<Product>
        {
            new Product(Guid.NewGuid(), "Textured Leather Jacket", "Mango", new[] { new Color("Cognac") }, "Outerwear", new[] { new StyleTag("Timeless"), new StyleTag("Chic") }, new[] { new TrendTag("Heritage") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Flowy Satin Blouse", "Mango", new[] { new Color("Ivory") }, "Tops", new[] { new StyleTag("Elegant"), new StyleTag("Refined") }, new[] { new TrendTag("Luxe") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Tailored Pleated Trousers", "Mango", new[] { new Color("Cool Grey") }, "Bottoms", new[] { new StyleTag("Polished"), new StyleTag("Smart") }, new[] { new TrendTag("Business Casual") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Double-Breasted Wool Coat", "Mango", new[] { new Color("Deep Navy") }, "Outerwear", new[] { new StyleTag("Classic"), new StyleTag("Sophisticated") }, new[] { new TrendTag("Winter") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Embroidered Cotton Dress", "Mango", new[] { new Color("Lavender") }, "Dresses", new[] { new StyleTag("Feminine"), new StyleTag("Delicate") }, new[] { new TrendTag("Spring") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Buckle Leather Mules", "Mango", new[] { new Color("Black") }, "Shoes", new[] { new StyleTag("Trendy"), new StyleTag("Modern") }, new[] { new TrendTag("Studio") }, "/images/shoes.png"),
            new Product(Guid.NewGuid(), "Cashmere Roll Neck Sweater", "Mango", new[] { new Color("Camel") }, "Tops", new[] { new StyleTag("Premium"), new StyleTag("Cozy") }, new[] { new TrendTag("Quality") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Belted Denim Skirt", "Mango", new[] { new Color("Indigo") }, "Bottoms", new[] { new StyleTag("Classic"), new StyleTag("Rugged") }, new[] { new TrendTag("Denim") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Statement Resin Earrings", "Mango", new[] { new Color("Tortoise") }, "Accessories", new[] { new StyleTag("Bold"), new StyleTag("Artistic") }, new[] { new TrendTag("Mod") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Silk Printed Scarf", "Mango", new[] { new Color("Vivid Red"), new Color("Blue") }, "Accessories", new[] { new StyleTag("Vintage"), new StyleTag("Chic") }, new[] { new TrendTag("Iconic") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Pointed Suede Pumps", "Mango", new[] { new Color("Burgundy") }, "Shoes", new[] { new StyleTag("Glamorous"), new StyleTag("Sleek") }, new[] { new TrendTag("Evening") }, "/images/shoes.png"),
            new Product(Guid.NewGuid(), "Oversized Lined Blazer", "Mango", new[] { new Color("Beige") }, "Outerwear", new[] { new StyleTag("Modern"), new StyleTag("Urban") }, new[] { new TrendTag("Boxy") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Lace Trim Cami", "Mango", new[] { new Color("Champagne") }, "Tops", new[] { new StyleTag("Romantic"), new StyleTag("Soft") }, new[] { new TrendTag("Essentials") }, imageUrl: null),
            new Product(Guid.NewGuid(), "High Rise Skinny Jeans", "Mango", new[] { new Color("Black") }, "Bottoms", new[] { new StyleTag("Classic"), new StyleTag("Sculpting") }, new[] { new TrendTag("Denim") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Straw Basket Bag", "Mango", new[] { new Color("Natural") }, "Accessories", new[] { new StyleTag("Summer"), new StyleTag("Crafted") }, new[] { new TrendTag("Resort") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Tie-Dye Maxi Skirt", "Mango", new[] { new Color("Blue Mix") }, "Bottoms", new[] { new StyleTag("Boho"), new StyleTag("Fluid") }, new[] { new TrendTag("Festival") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Velvet Hair Bow", "Mango", new[] { new Color("Emerald") }, "Accessories", new[] { new StyleTag("Cute"), new StyleTag("Graceful") }, new[] { new TrendTag("Preppy") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Leather Trench Coat", "Mango", new[] { new Color("Black") }, "Outerwear", new[] { new StyleTag("Statement"), new StyleTag("High Fashion") }, new[] { new TrendTag("Runway") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Pointy Ankle Boots", "Mango", new[] { new Color("White Leather") }, "Shoes", new[] { new StyleTag("Futuristic"), new StyleTag("Sleek") }, new[] { new TrendTag("Modern") }, "/images/shoes.png"),
            new Product(Guid.NewGuid(), "Pleated Metallic Blouse", "Mango", new[] { new Color("Copper") }, "Tops", new[] { new StyleTag("Glitzy"), new StyleTag("Festive") }, new[] { new TrendTag("Party") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Checkered Coat", "Mango", new[] { new Color("Brown"), new Color("Tan") }, "Outerwear", new[] { new StyleTag("Traditional"), new StyleTag("Warm") }, new[] { new TrendTag("Country") }, imageUrl: null),
            new Product(Guid.NewGuid(), "A-Line Satin Skirt", "Mango", new[] { new Color("Sage") }, "Bottoms", new[] { new StyleTag("Fluid"), new StyleTag("Minimalist") }, new[] { new TrendTag("Modern") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Fitted Bodysuit", "Mango", new[] { new Color("Mocha") }, "Tops", new[] { new StyleTag("Sleek"), new StyleTag("Basic") }, new[] { new TrendTag("Everyday") }, "/images/hm_streetwear.png"),
            new Product(Guid.NewGuid(), "Gold Bangle Set", "Mango", new[] { new Color("Gold") }, "Accessories", new[] { new StyleTag("Glitzy"), new StyleTag("Layered") }, new[] { new TrendTag("Essential") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Canvas Espadrilles", "Mango", new[] { new Color("Cream") }, "Shoes", new[] { new StyleTag("Rustic"), new StyleTag("Easy") }, new[] { new TrendTag("Summer") }, "/images/shoes.png"),
            new Product(Guid.NewGuid(), "Paisley Print Blouse", "Mango", new[] { new Color("Multicolor") }, "Tops", new[] { new StyleTag("Ethnic"), new StyleTag("Detailed") }, new[] { new TrendTag("Bohemian") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Wide Leg Culottes", "Mango", new[] { new Color("Navy Blue") }, "Bottoms", new[] { new StyleTag("Comfortable"), new StyleTag("Stylized") }, new[] { new TrendTag("City") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Suede Crossbody Bag", "Mango", new[] { new Color("Chocolate") }, "Accessories", new[] { new StyleTag("Quality"), new StyleTag("Classic") }, new[] { new TrendTag("Heritage") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Puff Sleeve Knit Top", "Mango", new[] { new Color("Powder Pink") }, "Tops", new[] { new StyleTag("Femme"), new StyleTag("Pretty") }, new[] { new TrendTag("Pastel") }, "/images/hm_streetwear.png"),
            new Product(Guid.NewGuid(), "Slit Hem Midi Dress", "Mango", new[] { new Color("Deep Teal") }, "Dresses", new[] { new StyleTag("Sultry"), new StyleTag("Modern") }, new[] { new TrendTag("Club") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Tortoise Buckle Belt", "Mango", new[] { new Color("Dark Brown") }, "Accessories", new[] { new StyleTag("Vintage"), new StyleTag("Refined") }, new[] { new TrendTag("Classic") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Knit Beanie with Pom", "Mango", new[] { new Color("Off White") }, "Accessories", new[] { new StyleTag("Sweet"), new StyleTag("Winter") }, new[] { new TrendTag("Cozy") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Cropped Cardi", "Mango", new[] { new Color("Mint") }, "Tops", new[] { new StyleTag("Cute"), new StyleTag("Spring") }, new[] { new TrendTag("Pastel") }, "/images/hm_streetwear.png"),
            new Product(Guid.NewGuid(), "Linen Shorts", "Mango", new[] { new Color("Terracotta") }, "Bottoms", new[] { new StyleTag("Natural"), new StyleTag("Resort") }, new[] { new TrendTag("Summer") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Embellished Clutch", "Mango", new[] { new Color("Silver") }, "Accessories", new[] { new StyleTag("Luxe"), new StyleTag("Evening") }, new[] { new TrendTag("Gala") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Ribbed Jersey Top", "Mango", new[] { new Color("Khaki") }, "Tops", new[] { new StyleTag("Practical"), new StyleTag("Sporty") }, new[] { new TrendTag("Essentials") }, "/images/hm_streetwear.png"),
            new Product(Guid.NewGuid(), "Flared Trousers", "Mango", new[] { new Color("Rust") }, "Bottoms", new[] { new StyleTag("Retro"), new StyleTag("Funky") }, new[] { new TrendTag("70s") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Velvet Headband", "Mango", new[] { new Color("Midnight Blue") }, "Accessories", new[] { new StyleTag("Regal"), new StyleTag("Elegant") }, new[] { new TrendTag("Classic") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Western Boots", "Mango", new[] { new Color("Tan Suede") }, "Shoes", new[] { new StyleTag("Americana"), new StyleTag("Trendy") }, new[] { new TrendTag("Cowboy") }, "/images/shoes.png"),
            new Product(Guid.NewGuid(), "Metallic Mesh Top", "Mango", new[] { new Color("Gold") }, "Tops", new[] { new StyleTag("Party"), new StyleTag("Vibrant") }, new[] { new TrendTag("Studio") }, "/images/hm_streetwear.png"),
            new Product(Guid.NewGuid(), "Quilted Vest", "Mango", new[] { new Color("Black") }, "Outerwear", new[] { new StyleTag("Utility"), new StyleTag("Sleek") }, new[] { new TrendTag("Gorpcore") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Satin Wrap Skirt", "Mango", new[] { new Color("Emerald") }, "Bottoms", new[] { new StyleTag("Elegant"), new StyleTag("Shimmering") }, new[] { new TrendTag("Night") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Cat Eye Sunglasses", "Mango", new[] { new Color("Black") }, "Accessories", new[] { new StyleTag("Modern"), new StyleTag("Iconic") }, new[] { new TrendTag("Vintage Look") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Platform Sandals", "Mango", new[] { new Color("Tan") }, "Shoes", new[] { new StyleTag("Chunky"), new StyleTag("Trendy") }, new[] { new TrendTag("Retro") }, "/images/shoes.png"),
            new Product(Guid.NewGuid(), "Layered Mesh Gown", "Mango", new[] { new Color("Peach") }, "Dresses", new[] { new StyleTag("Ethereal"), new StyleTag("Dreamy") }, new[] { new TrendTag("Ball") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Chunky Knit Scarf", "Mango", new[] { new Color("Oatmeal") }, "Accessories", new[] { new StyleTag("Cozy"), new StyleTag("Heavy") }, new[] { new TrendTag("Winter") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Straight Leg Chinos", "Mango", new[] { new Color("Ice White") }, "Bottoms", new[] { new StyleTag("Clean"), new StyleTag("Minimalist") }, new[] { new TrendTag("Pure") }, imageUrl: null),
            new Product(Guid.NewGuid(), "Frayed Edge Straw Hat", "Mango", new[] { new Color("Honey") }, "Accessories", new[] { new StyleTag("Summer"), new StyleTag("Artisanal") }, new[] { new TrendTag("Resort") }, "/images/bag.png"),
            new Product(Guid.NewGuid(), "Leopard Print Heels", "Mango", new[] { new Color("Le Leopard") }, "Shoes", new[] { new StyleTag("Feline"), new StyleTag("Bold") }, new[] { new TrendTag("Animal Print") }, "/images/shoes.png"),
            new Product(Guid.NewGuid(), "Zip-Up Fleece", "Mango", new[] { new Color("Lavender") }, "Outerwear", new[] { new StyleTag("Casual"), new StyleTag("Functional") }, new[] { new TrendTag("Outdoor") }, "/images/hm_streetwear.png")
        };

        await _dbContext.Products.AddRangeAsync(products, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        */
    }
}
