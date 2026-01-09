using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Abstraction for persisting and retrieving outfit requests for processing.
/// </summary>
public interface IOutfitRequestQueue
{
    Task EnqueueAsync(OutfitRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the next queued request, or <c>null</c> if none exist.
    /// The implementation is responsible for concurrency safety.
    /// </summary>
    Task<OutfitRequest?> DequeueNextQueuedAsync(CancellationToken cancellationToken = default);

    Task UpdateAsync(OutfitRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the count of queued requests (Status = Queued).
    /// This is used for environment monitoring and business rules.
    /// </summary>
    Task<int> GetQueuedCountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an outfit request by ID.
    /// Used for status queries (Web layer responsibility: expose status endpoint).
    /// </summary>
    Task<OutfitRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Abstraction for accessing user profile information.
/// </summary>
public interface IUserProfileRepository
{
    Task<UserProfile?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SaveAsync(UserProfile userProfile, CancellationToken cancellationToken = default);
}

/// <summary>
/// Abstraction for accessing available products for styling.
/// </summary>
public interface IProductCatalog
{
    Task<IReadOnlyCollection<Product>> GetAvailableProductsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddProductAsync(Product product, CancellationToken cancellationToken = default);
    Task<Product?> GetProductByIdAsync(Guid productId, Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Abstraction for persisting outfit recommendations.
/// </summary>
public interface IOutfitRecommendationRepository
{
    Task SaveAsync(OutfitRecommendation recommendation, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets all outfit recommendations.
    /// Used for query endpoints (Web layer responsibility: expose data).
    /// </summary>
    Task<IReadOnlyCollection<OutfitRecommendation>> GetAllAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gets an outfit recommendation by ID.
    /// </summary>
    Task<OutfitRecommendation?> GetByIdAsync(Guid recommendationId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Abstraction representing an external product import source (e.g., a specific store).
/// Implementations are responsible for fetching and persisting products.
/// </summary>
public interface IProductImportSource
{
    string Name { get; }

    /// <summary>
    /// Imports products from the external source into the underlying persistence store.
    /// Implementations may normalize data to the <see cref="Product"/> entity as needed.
    /// </summary>
    Task ImportAsync(CancellationToken cancellationToken = default);
}


