using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

using System.Text.Json;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// Entity Framework Core context for the stylist agent.
/// </summary>
public sealed class GFitsDbContext : DbContext
{
    public GFitsDbContext(DbContextOptions<GFitsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<OutfitRequest> OutfitRequests => Set<OutfitRequest>();
    public DbSet<OutfitRecommendation> OutfitRecommendations => Set<OutfitRecommendation>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<WardrobeItem> WardrobeItems => Set<WardrobeItem>();
    public DbSet<UserFeedback> UserFeedbacks => Set<UserFeedback>();
    public DbSet<User> Users => Set<User>();
    public DbSet<SavedOutfit> SavedOutfits => Set<SavedOutfit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureProduct(modelBuilder);
        ConfigureOutfitRequest(modelBuilder);
        ConfigureOutfitRecommendation(modelBuilder);
        ConfigureUserProfile(modelBuilder);
        ConfigureWardrobeItem(modelBuilder);
        ConfigureUserFeedback(modelBuilder);
        ConfigureUser(modelBuilder);
        ConfigureSavedOutfit(modelBuilder);
    }

    private static void ConfigureProduct(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(builder =>
        {
            builder.HasKey(p => p.Id);
            builder.Property(p => p.UserId).IsRequired();
            builder.HasIndex(p => p.UserId); // Index for faster filtering by user
            builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
            builder.Property(p => p.Brand).IsRequired().HasMaxLength(200);
            builder.Property(p => p.Category).IsRequired().HasMaxLength(100);
            builder.Property(p => p.ImageUrl).HasMaxLength(500);

            builder.OwnsMany(p => p.Colors, colors =>
            {
                colors.WithOwner().HasForeignKey("ProductId");
                colors.Property<int>("Id");
                colors.HasKey("Id");
                colors.Property(c => c.Name).IsRequired().HasMaxLength(100);
            });

            builder.OwnsMany(p => p.StyleTags, tags =>
            {
                tags.WithOwner().HasForeignKey("ProductId");
                tags.Property<int>("Id");
                tags.HasKey("Id");
                tags.Property(t => t.Value).IsRequired().HasMaxLength(100);
            });

            builder.OwnsMany(p => p.TrendTags, tags =>
            {
                tags.WithOwner().HasForeignKey("ProductId");
                tags.Property<int>("Id");
                tags.HasKey("Id");
                tags.Property(t => t.Value).IsRequired().HasMaxLength(100);
            });
        });
    }

    private static void ConfigureOutfitRequest(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutfitRequest>(builder =>
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.UserId).IsRequired();
            builder.Property(r => r.Preferences).HasMaxLength(2000);
            builder.Property(r => r.Status).IsRequired();
            builder.Property(r => r.CreatedAt)
                   .IsRequired()
                   .HasConversion(v => v.ToString("O"), v => DateTimeOffset.Parse(v));

            builder.OwnsOne(r => r.BodyMeasurements, bm =>
            {
                bm.Property(b => b.HeightCm).IsRequired();
                bm.Property(b => b.BustCm).IsRequired();
                bm.Property(b => b.WaistCm).IsRequired();
                bm.Property(b => b.HipsCm).IsRequired();
            });

            // Configure optimistic concurrency token to support safe dequeue.
            builder.Property<byte[]>("RowVersion")
                .IsRowVersion();
        });
    }

    private static void ConfigureOutfitRecommendation(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutfitRecommendation>(builder =>
        {
            builder.HasKey(r => r.Id);
            builder.Property(r => r.OutfitRequestId).IsRequired();
            builder.Property(r => r.Score).IsRequired();
            builder.Property(r => r.CreatedAt)
                   .IsRequired()
                   .HasConversion(v => v.ToString("O"), v => DateTimeOffset.Parse(v));

            builder.Property(r => r.ProductIds)
                   .HasConversion(
                       v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                       v => JsonSerializer.Deserialize<List<Guid>>(v, (JsonSerializerOptions)null));

            builder.OwnsMany(r => r.PrimaryColors, colors =>
            {
                colors.WithOwner().HasForeignKey("OutfitRecommendationId");
                colors.Property<int>("Id");
                colors.HasKey("Id");
                colors.Property(c => c.Name).IsRequired().HasMaxLength(100);
            });
        });
    }

    private static void ConfigureUserProfile(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>(builder =>
        {
            builder.HasKey(p => p.UserId);

            builder.OwnsOne(p => p.BodyMeasurements, bm =>
            {
                bm.Property(b => b.HeightCm).IsRequired();
                bm.Property(b => b.BustCm).IsRequired();
                bm.Property(b => b.WaistCm).IsRequired();
                bm.Property(b => b.HipsCm).IsRequired();
            });

            builder.OwnsMany(p => p.ColorPreferences, colors =>
            {
                colors.WithOwner().HasForeignKey("UserId");
                colors.Property<int>("Id");
                colors.HasKey("Id");
                colors.Property(c => c.Name).IsRequired().HasMaxLength(100);
            });

            builder.OwnsMany(p => p.StylePreferences, styles =>
            {
                styles.WithOwner().HasForeignKey("UserId");
                styles.Property<int>("Id");
                styles.HasKey("Id");
                styles.Property(s => s.Value).IsRequired().HasMaxLength(100);
            });
        });
    }

    private static void ConfigureWardrobeItem(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WardrobeItem>(builder =>
        {
            builder.HasKey(i => i.Id);
            builder.Property(i => i.UserId).IsRequired();
            builder.Property(i => i.ProductId).IsRequired();
            builder.Property(i => i.Status).IsRequired();
            builder.Property(i => i.LastWornAt);
        });
    }

    private static void ConfigureUserFeedback(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserFeedback>(builder =>
        {
            builder.HasKey(f => f.Id);
            builder.Property(f => f.OutfitRecommendationId).IsRequired();
            builder.Property(f => f.UserId).IsRequired();
            builder.Property(f => f.Type).IsRequired();
            builder.Property(f => f.Rating).IsRequired();
            builder.Property(f => f.Comment).HasMaxLength(1000);
            builder.Property(f => f.CreatedAt)
                   .IsRequired()
                   .HasConversion(v => v.ToString("O"), v => DateTimeOffset.Parse(v));
        });
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(builder =>
        {
            builder.HasKey(u => u.Id);
            builder.Property(u => u.Email).IsRequired().HasMaxLength(255);
            builder.HasIndex(u => u.Email).IsUnique();
            builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
            builder.Property(u => u.Name).HasMaxLength(200);
            builder.Property(u => u.CreatedAt)
                   .IsRequired()
                   .HasConversion(v => v.ToString("O"), v => DateTimeOffset.Parse(v));
            builder.Property(u => u.LastLoginAt)
                   .HasConversion(v => v.HasValue ? v.Value.ToString("O") : null, 
                                 v => string.IsNullOrEmpty(v) ? null : DateTimeOffset.Parse(v));
        });
    }

    private static void ConfigureSavedOutfit(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SavedOutfit>(builder =>
        {
            builder.HasKey(o => o.Id);
            builder.Property(o => o.UserId).IsRequired();
            builder.Property(o => o.SeedProductId).IsRequired();
            builder.Property(o => o.Name).HasMaxLength(200);
            builder.Property(o => o.SavedAt)
                   .IsRequired()
                   .HasConversion(v => v.ToString("O"), v => DateTimeOffset.Parse(v));
            builder.Property(o => o.LastWornAt)
                   .HasConversion(v => v.HasValue ? v.Value.ToString("O") : null, 
                                 v => string.IsNullOrEmpty(v) ? null : DateTimeOffset.Parse(v));

            builder.Property(o => o.ProductIds)
                   .HasConversion(
                       v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                       v => JsonSerializer.Deserialize<List<Guid>>(v, (JsonSerializerOptions)null));
        });
    }
}



