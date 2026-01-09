using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Orchestrates operations on the user's wardrobe.
/// </summary>
public sealed class WardrobeService
{
    private readonly IWardrobeRepository _wardrobeRepository;

    public WardrobeService(IWardrobeRepository wardrobeRepository)
    {
        _wardrobeRepository = wardrobeRepository ?? throw new ArgumentNullException(nameof(wardrobeRepository));
    }

    public async Task AddItemAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default)
    {
        var item = new WardrobeItem(Guid.NewGuid(), userId, productId);
        await _wardrobeRepository.SaveAsync(item, cancellationToken);
    }

    public async Task<IEnumerable<WardrobeItem>> GetUserWardrobeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _wardrobeRepository.GetByUserIdAsync(userId, cancellationToken);
    }

    public async Task RecordItemWornAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        var item = await _wardrobeRepository.GetByIdAsync(itemId, cancellationToken)
            ?? throw new InvalidOperationException($"Wardrobe item {itemId} not found.");

        item.MarkWorn();
        await _wardrobeRepository.UpdateAsync(item, cancellationToken);
    }
}
