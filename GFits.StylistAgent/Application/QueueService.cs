using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

public sealed class QueueService
{
    private readonly IOutfitRequestQueue _queue;

    public QueueService(IOutfitRequestQueue queue)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
    }

    public Task EnqueueAsync(OutfitRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (request.Status != OutfitRequestStatus.Queued)
        {
            throw new InvalidOperationException("Only queued requests can be enqueued.");
        }

        return _queue.EnqueueAsync(request, cancellationToken);
    }

    public Task<OutfitRequest?> DequeueNextAsync(CancellationToken cancellationToken = default) =>
        _queue.DequeueNextQueuedAsync(cancellationToken);

    public async Task MarkAsProcessingAsync(OutfitRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));

        request.MarkProcessing();
        await _queue.UpdateAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public async Task MarkAsCompletedAsync(OutfitRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));

        request.MarkRecommended();
        await _queue.UpdateAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public async Task MarkAsFailedAsync(OutfitRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));

        request.MarkFailed();
        await _queue.UpdateAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public Task<OutfitRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        _queue.GetByIdAsync(requestId, cancellationToken);
}
