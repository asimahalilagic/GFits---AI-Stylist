using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UserFeedbackController : ControllerBase
{
    private readonly LearningService _learningService;

    public UserFeedbackController(LearningService learningService)
    {
        _learningService = learningService ?? throw new ArgumentNullException(nameof(learningService));
    }

    /// <summary>
    /// Submits user feedback on an outfit recommendation for learning.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult> SubmitFeedbackAsync(
        [FromBody] SubmitFeedbackRequest request,
        CancellationToken cancellationToken)
    {
        var feedback = new UserFeedback(
            Guid.NewGuid(),
            request.OutfitRecommendationId,
            request.UserId,
            request.Type,
            request.Rating,
            request.Comment,
            DateTimeOffset.UtcNow);

        await _learningService.LearnFromFeedbackAsync(feedback, cancellationToken).ConfigureAwait(false);

        return Ok(new { Message = "Feedback recorded. The AI will learn from your experience." });
    }
}

public sealed record SubmitFeedbackRequest(
    Guid OutfitRecommendationId,
    Guid UserId,
    FeedbackType Type,
    int Rating,
    string? Comment);

