using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AiLearningController : ControllerBase
{
    private readonly LearningService _learningService;
    private readonly IPythonAiClient _aiClient;
    private readonly IUserFeedbackRepository _feedbackRepository;

    public AiLearningController(
        LearningService learningService,
        IPythonAiClient aiClient,
        IUserFeedbackRepository feedbackRepository)
    {
        _learningService = learningService ?? throw new ArgumentNullException(nameof(learningService));
        _aiClient = aiClient ?? throw new ArgumentNullException(nameof(aiClient));
        _feedbackRepository = feedbackRepository ?? throw new ArgumentNullException(nameof(feedbackRepository));
    }

    [HttpPost("train")]
    public async Task<ActionResult> TrainAiAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _learningService.TrainAiFromDatasetAsync(cancellationToken).ConfigureAwait(false);
            return Ok(new { message = "AI agent training completed successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Error training AI: {ex.Message}" });
        }
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AiLearningStats>> GetLearningStatsAsync(CancellationToken cancellationToken)
    {
        try
        {

            var pythonStats = await _aiClient.GetLearningStatsAsync(cancellationToken).ConfigureAwait(false);

            if (pythonStats.Status != "unavailable" && pythonStats.TrainingSamples > 0)
            {
                return Ok(pythonStats);
            }

            var allFeedback = await _feedbackRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var uniqueUsers = allFeedback.Select(f => f.UserId).Distinct().Count();

            var dbStats = new AiLearningStats
            {
                TrainingSamples = allFeedback.Count,
                UniqueUsers = uniqueUsers,
                KnowledgeBaseSize = allFeedback.Count,
                VocabularySize = 0,
                Status = pythonStats.Status == "unavailable"
                    ? "database_fallback"
                    : pythonStats.Status
            };

            return Ok(dbStats);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AI LEARNING] Error getting stats: {ex.Message}");
            Console.WriteLine($"[AI LEARNING] Stack trace: {ex.StackTrace}");

            try
            {
                var allFeedback = await _feedbackRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
                var uniqueUsers = allFeedback.Select(f => f.UserId).Distinct().Count();

                return Ok(new AiLearningStats
                {
                    TrainingSamples = allFeedback.Count,
                    UniqueUsers = uniqueUsers,
                    KnowledgeBaseSize = allFeedback.Count,
                    VocabularySize = 0,
                    Status = "database_only"
                });
            }
            catch (Exception dbEx)
            {
                Console.WriteLine($"[AI LEARNING] Database fallback also failed: {dbEx.Message}");

                return Ok(new AiLearningStats
                {
                    TrainingSamples = 0,
                    UniqueUsers = 0,
                    KnowledgeBaseSize = 0,
                    VocabularySize = 0,
                    Status = "unavailable"
                });
            }
        }
    }
}
