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

    /// <summary>
    /// Triggers batch training of the AI agent from all collected feedback dataset.
    /// </summary>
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

    /// <summary>
    /// Gets the current learning statistics of the AI agent.
    /// Tries to get stats from Python AI service, but falls back to database stats if Python service is unavailable.
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<AiLearningStats>> GetLearningStatsAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Try to get stats from Python AI service first
            var pythonStats = await _aiClient.GetLearningStatsAsync(cancellationToken).ConfigureAwait(false);
            
            // If Python service is available and has data, use it
            if (pythonStats.Status != "unavailable" && pythonStats.TrainingSamples > 0)
            {
                return Ok(pythonStats);
            }
            
            // Fallback: Get stats from database
            var allFeedback = await _feedbackRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            var uniqueUsers = allFeedback.Select(f => f.UserId).Distinct().Count();
            
            var dbStats = new AiLearningStats
            {
                TrainingSamples = allFeedback.Count,
                UniqueUsers = uniqueUsers,
                KnowledgeBaseSize = allFeedback.Count, // Approximate
                VocabularySize = 0, // Not available from DB
                Status = pythonStats.Status == "unavailable" 
                    ? "database_fallback" 
                    : pythonStats.Status
            };
            
            return Ok(dbStats);
        }
        catch (Exception ex)
        {
            // Last resort: try to get basic stats from database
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
            catch
            {
                return StatusCode(500, new { message = $"Error getting learning stats: {ex.Message}" });
            }
        }
    }
}

