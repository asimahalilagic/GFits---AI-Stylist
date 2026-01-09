using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

/// <summary>
/// Controller for batch processing outfit requests.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class BatchProcessingController : ControllerBase
{
    private readonly StylingAgentRunner _runner;
    private readonly EnvironmentMonitoringService _environmentMonitor;
    private readonly IOutfitRequestQueue _queue;

    public BatchProcessingController(
        StylingAgentRunner runner,
        EnvironmentMonitoringService environmentMonitor,
        IOutfitRequestQueue queue)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _environmentMonitor = environmentMonitor ?? throw new ArgumentNullException(nameof(environmentMonitor));
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
    }

    /// <summary>
    /// Processes all queued OutfitRequests in the database.
    /// Ensures products are imported first, then processes each request one by one.
    /// </summary>
    [HttpPost("process-all-queued")]
    public async Task<ActionResult<BatchProcessingResult>> ProcessAllQueuedAsync(CancellationToken cancellationToken)
    {
        // Products are added manually only - no automatic import

        var results = new List<StylingTickResult>();
        var errors = new List<string>();

        // Process requests until queue is empty (business logic is in runner, not here)
        while (true)
        {
            try
            {
                var tickResult = await _runner.StepAsync(cancellationToken).ConfigureAwait(false);
                
                if (tickResult is null)
                {
                    // No more queued requests (runner returned null = no work)
                    break;
                }

                results.Add(tickResult);
            }
            catch (Exception ex)
            {
                errors.Add($"Error processing request: {ex.Message}");
                // Continue processing other requests
            }
        }

        // Use EnvironmentMonitoringService instead of direct dbContext access
        var queuedCount = await _environmentMonitor.GetQueuedCountAsync(cancellationToken).ConfigureAwait(false);

        return Ok(new BatchProcessingResult
        {
            ProcessedCount = results.Count,
            RemainingQueuedCount = queuedCount,
            TotalProcessedCount = results.Count, // Simplified - actual processed count would require additional service
            Errors = errors,
            Results = results.Select(r => new TickResultDto
            {
                OutfitRequestId = r.OutfitRequestId,
                OutfitRecommendationId = r.OutfitRecommendationId,
                ProductIds = r.ProductIds,
                Score = r.Score,
                CreatedAt = r.CreatedAt
            }).ToList()
        });
    }

    /// <summary>
    /// Gets the count of queued requests.
    /// Web layer responsibility: expose monitoring endpoint.
    /// </summary>
    [HttpGet("queued-count")]
    public async Task<ActionResult<int>> GetQueuedCountAsync(CancellationToken cancellationToken)
    {
        // Use EnvironmentMonitoringService instead of direct dbContext access
        var count = await _environmentMonitor.GetQueuedCountAsync(cancellationToken).ConfigureAwait(false);
        return Ok(count);
    }
}

public sealed class BatchProcessingResult
{
    public int ProcessedCount { get; set; }
    public int RemainingQueuedCount { get; set; }
    public int TotalProcessedCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<TickResultDto> Results { get; set; } = new();
}

public sealed class TickResultDto
{
    public Guid OutfitRequestId { get; set; }
    public Guid OutfitRecommendationId { get; set; }
    public IReadOnlyList<Guid> ProductIds { get; set; } = Array.Empty<Guid>();
    public double Score { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

