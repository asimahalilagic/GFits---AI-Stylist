using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.Core;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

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

    public override async Task<StylingTickResult?> StepAsync(CancellationToken cancellationToken = default)
    {

        var request = await _queueService.DequeueNextAsync(cancellationToken).ConfigureAwait(false);
        if (request is null)
        {

            return null;
        }

        var userProfile = await _userProfiles.GetByIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
                         ?? throw new InvalidOperationException($"User profile '{request.UserId}' was not found.");

        _ = await _mannequinService.CreateForUserAsync(userProfile, cancellationToken).ConfigureAwait(false);

        var tickResult = await _outfitRecommendationService
            .RecommendAsync(request, userProfile, cancellationToken)
            .ConfigureAwait(false);

        return tickResult;
    }
}
