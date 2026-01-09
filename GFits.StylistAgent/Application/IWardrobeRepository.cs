using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Repository for managing wardrobe items.
/// </summary>
public interface IWardrobeRepository
{
    Task<WardrobeItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<WardrobeItem>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SaveAsync(WardrobeItem item, CancellationToken cancellationToken = default);
    Task UpdateAsync(WardrobeItem item, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
