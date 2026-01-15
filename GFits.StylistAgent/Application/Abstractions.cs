using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

public interface IOutfitRequestQueue
{
    Task EnqueueAsync(OutfitRequest request, CancellationToken cancellationToken = default);

    Task<OutfitRequest?> DequeueNextQueuedAsync(CancellationToken cancellationToken = default);

    Task UpdateAsync(OutfitRequest request, CancellationToken cancellationToken = default);

    Task<int> GetQueuedCountAsync(CancellationToken cancellationToken = default);

    Task<OutfitRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
}

public interface IUserProfileRepository
{
    Task<UserProfile?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SaveAsync(UserProfile userProfile, CancellationToken cancellationToken = default);
}

public interface IProductCatalog
{
    Task<IReadOnlyCollection<Product>> GetAvailableProductsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddProductAsync(Product product, CancellationToken cancellationToken = default);
    Task<Product?> GetProductByIdAsync(Guid productId, Guid userId, CancellationToken cancellationToken = default);
}

public interface IOutfitRecommendationRepository
{
    Task SaveAsync(OutfitRecommendation recommendation, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OutfitRecommendation>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<OutfitRecommendation?> GetByIdAsync(Guid recommendationId, CancellationToken cancellationToken = default);
}

public interface IProductImportSource
{
    string Name { get; }

    Task ImportAsync(CancellationToken cancellationToken = default);
}
