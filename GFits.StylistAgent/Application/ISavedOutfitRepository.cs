using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Repository for saved outfits (accepted recommendations).
/// </summary>
public interface ISavedOutfitRepository
{
    Task SaveAsync(SavedOutfit outfit, CancellationToken cancellationToken = default);
    Task<SavedOutfit?> GetByIdAsync(Guid outfitId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<SavedOutfit>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid outfitId, CancellationToken cancellationToken = default);
}
