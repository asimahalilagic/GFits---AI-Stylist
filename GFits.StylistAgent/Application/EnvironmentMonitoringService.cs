using System.Threading;
using System.Threading.Tasks;

namespace GFits.StylistAgent.Application;

public sealed class EnvironmentMonitoringService
{
    private readonly IOutfitRequestQueue _queue;
    private const int MinimumQueueSize = 3;

    public EnvironmentMonitoringService(IOutfitRequestQueue queue)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
    }

    public async Task<bool> ShouldReplenishQueueAsync(CancellationToken cancellationToken = default)
    {

        var queuedCount = await _queue.GetQueuedCountAsync(cancellationToken).ConfigureAwait(false);

        return queuedCount < MinimumQueueSize;
    }

    public async Task<int> GetQueuedCountAsync(CancellationToken cancellationToken = default)
    {
        return await _queue.GetQueuedCountAsync(cancellationToken).ConfigureAwait(false);
    }
}
