using System.Threading;
using System.Threading.Tasks;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Monitors the environment state and determines if new stimuli should be generated.
/// This encapsulates the business logic for when to replenish the queue.
/// Business rules belong here, not in Web layer.
/// </summary>
public sealed class EnvironmentMonitoringService
{
    private readonly IOutfitRequestQueue _queue;
    private const int MinimumQueueSize = 3; // Business rule: maintain at least 3 queued requests

    public EnvironmentMonitoringService(IOutfitRequestQueue queue)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
    }

    /// <summary>
    /// Checks if the environment needs new stimuli (outfit requests).
    /// This is a business rule: if queue is getting low, generate more requests.
    /// </summary>
    public async Task<bool> ShouldReplenishQueueAsync(CancellationToken cancellationToken = default)
    {
        // SENSE: Check current queue state
        var queuedCount = await _queue.GetQueuedCountAsync(cancellationToken).ConfigureAwait(false);
        
        // THINK: Business rule - if queue has less than MinimumQueueSize items, replenish
        return queuedCount < MinimumQueueSize;
    }

    /// <summary>
    /// Gets the current queue size (number of queued requests).
    /// </summary>
    public async Task<int> GetQueuedCountAsync(CancellationToken cancellationToken = default)
    {
        return await _queue.GetQueuedCountAsync(cancellationToken).ConfigureAwait(false);
    }
}
