using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using GFits.StylistAgent.Infrastructure;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GFits.StylistAgent.Web;

/// <summary>
/// Background worker that orchestrates the Autonomous Agent Loop.
/// Loop Stages:
/// 1. SENSE: Observe the environment and replenish stimuli (GenerateOutfitRequestsAsync).
/// 2. THINK: The StylingAgentRunner.StepAsync analyzes measurements and preferences.
/// 3. ACT: The agent persists a recommendation and notifies connected clients via SignalR.
/// 4. LEARN: In this simulation, results are saved for future policy refinement.
/// </summary>
public sealed class StylingAgentBackgroundWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<StylingAgentBackgroundWorker> _logger;
    private readonly TimeSpan _delayBetweenTicks = TimeSpan.FromSeconds(1);

    public StylingAgentBackgroundWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<StylingAgentBackgroundWorker> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Styling Agent Background Worker starting in Autonomous Mode.");

        // Initial setup - NO automatic import, products are added manually only
        // Removed automatic product import - users will add products manually through the UI

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var runner = scope.ServiceProvider.GetRequiredService<StylingAgentRunner>();
                var simulator = scope.ServiceProvider.GetRequiredService<EnvironmentSimulator>();
                var environmentMonitor = scope.ServiceProvider.GetRequiredService<EnvironmentMonitoringService>();
                var hub = scope.ServiceProvider.GetRequiredService<IHubContext<StylingHub>>();

                // SENSE: Check environment state (business logic is in EnvironmentMonitoringService, not here)
                var queuedCount = await environmentMonitor.GetQueuedCountAsync(stoppingToken).ConfigureAwait(false);

                if (queuedCount == 0)
                {
                    // No queued requests - wait longer before checking again
                    _logger.LogInformation("No queued requests. Waiting before next check...");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken).ConfigureAwait(false);
                    continue;
                }

                // THINK: Business rule for replenishing queue (encapsulated in EnvironmentMonitoringService)
                if (await environmentMonitor.ShouldReplenishQueueAsync(stoppingToken).ConfigureAwait(false))
                {
                    await simulator.GenerateOutfitRequestsAsync(stoppingToken).ConfigureAwait(false);
                }

                // ACT: Execute agent tick (Sense→Think→Act happens inside runner)
                var tickResult = await runner.StepAsync(stoppingToken).ConfigureAwait(false);

                if (tickResult is not null)
                {
                    _logger.LogInformation("Agent Cycle: [THINK] processed request {RequestId} -> [ACT] created recommendation {RecId}", 
                        tickResult.OutfitRequestId, tickResult.OutfitRecommendationId);

                    // Emit SignalR event (Web layer responsibility: transport/notification)
                    await hub.Clients.All.SendAsync("StylingTick", tickResult, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in autonomous agent loop tick.");
            }

            // Host responsibility: delay between ticks
            await Task.Delay(_delayBetweenTicks, stoppingToken);
        }
    }
}
