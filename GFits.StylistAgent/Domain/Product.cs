using System;
using System.Collections.Generic;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents a single fashion product available for outfit composition.
/// </summary>
public sealed class Product
{
    public Guid Id { get; }
    public Guid UserId { get; }
    public string Name { get; }
    public string Brand { get; }
    public IReadOnlyCollection<Color> Colors { get; }
    public string Category { get; }
    public string? ImageUrl { get; }
    public IReadOnlyCollection<StyleTag> StyleTags { get; }
    public IReadOnlyCollection<TrendTag> TrendTags { get; }

    #pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    private Product() { }
    #pragma warning restore CS8618

    public Product(
        Guid id,
        Guid userId,
        string name,
        string brand,
        IEnumerable<Color> colors,
        string category,
        IEnumerable<StyleTag> styleTags,
        IEnumerable<TrendTag> trendTags,
        string? imageUrl = null)
    {
        Id = id != Guid.Empty ? id : throw new ArgumentException("Product Id must not be empty.", nameof(id));
        UserId = userId != Guid.Empty ? userId : throw new ArgumentException("User Id must not be empty.", nameof(userId));
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Product name is required.", nameof(name)) : name;
        Brand = string.IsNullOrWhiteSpace(brand) ? throw new ArgumentException("Brand is required.", nameof(brand)) : brand;
        Category = string.IsNullOrWhiteSpace(category) ? throw new ArgumentException("Category is required.", nameof(category)) : category;
        ImageUrl = imageUrl;

        var validatedColors = (colors ?? throw new ArgumentNullException(nameof(colors))) as IReadOnlyCollection<Color> 
                              ?? new List<Color>(colors);

        if (validatedColors.Count == 0) throw new ArgumentException("At least one color is required.", nameof(colors));

        Colors = validatedColors;

        StyleTags = (styleTags ?? throw new ArgumentNullException(nameof(styleTags))) as IReadOnlyCollection<StyleTag>
                    ?? new List<StyleTag>(styleTags);

        TrendTags = (trendTags ?? throw new ArgumentNullException(nameof(trendTags))) as IReadOnlyCollection<TrendTag>
                    ?? new List<TrendTag>(trendTags);
    }
}



