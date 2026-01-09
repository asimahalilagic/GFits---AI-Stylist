using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.Core;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Agent runner that processes outfit requests one at a time.
/// </summary>
public sealed class StylingAgentRunner : SoftwareAgent<StylingTickResult>
{
    private readonly QueueService _queueService;
    private readonly IUserProfileRepository _userProfiles;
    private readonly MannequinService _mannequinService;
    private readonly OutfitRecommendationService _outfitRecommendationService;

    public StylingAgentRunner(
        QueueService queueService,
        IUserProfileRepository userProfiles,
        MannequinService mannequinService,
        OutfitRecommendationService outfitRecommendationService)
    {
        _queueService = queueService ?? throw new ArgumentNullException(nameof(queueService));
        _userProfiles = userProfiles ?? throw new ArgumentNullException(nameof(userProfiles));
        _mannequinService = mannequinService ?? throw new ArgumentNullException(nameof(mannequinService));
        _outfitRecommendationService = outfitRecommendationService ?? throw new ArgumentNullException(nameof(outfitRecommendationService));
    }

    /// <summary>
    /// Executes a single Sense → Think → Act cycle for one outfit request.
    /// This is the core agent logic - all business decisions happen here, not in Web layer.
    /// </summary>
    public override async Task<StylingTickResult?> StepAsync(CancellationToken cancellationToken = default)
    {
        // === SENSE ===
        // Observe the environment: retrieve a single queued request, if any.
        var request = await _queueService.DequeueNextAsync(cancellationToken).ConfigureAwait(false);
        if (request is null)
        {
            // No work available - return null to indicate "no work performed"
            return null;
        }

        // The request is already marked as Processing by the queue service during dequeue.
        // This is a business rule enforced in Infrastructure layer (EfOutfitRequestQueue).

        // === THINK ===
        // Prepare user context (profile + mannequin) for decision-making.
        var userProfile = await _userProfiles.GetByIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
                         ?? throw new InvalidOperationException($"User profile '{request.UserId}' was not found.");

        // Calculate mannequin data for the user's body measurements.
        // This is part of the "thinking" process - understanding the user's physical context.
        _ = await _mannequinService.CreateForUserAsync(userProfile, cancellationToken).ConfigureAwait(false);

        // === ACT ===
        // Generate and persist an outfit recommendation and update request status.
        // All business rules (status transitions, thresholds) are in OutfitRecommendationService.
        var tickResult = await _outfitRecommendationService
            .RecommendAsync(request, userProfile, cancellationToken)
            .ConfigureAwait(false);

        // === LEARN ===
        // Learning happens asynchronously through feedback processing (LearningService).
        // This tick focuses on recommendation generation, not learning.
        // Learning is triggered separately when user provides feedback.

        return tickResult;
    }
}


