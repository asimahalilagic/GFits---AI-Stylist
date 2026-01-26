using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OutfitRecommendationsController : ControllerBase
{
    private readonly IOutfitRecommendationRepository _recommendationRepository;

    public OutfitRecommendationsController(IOutfitRecommendationRepository recommendationRepository)
    {
        _recommendationRepository = recommendationRepository ?? throw new ArgumentNullException(nameof(recommendationRepository));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OutfitRecommendation>>> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var recommendations = await _recommendationRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return Ok(recommendations ?? new List<OutfitRecommendation>());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OUTFIT RECOMMENDATIONS] Error getting recommendations: {ex.Message}");
            Console.WriteLine($"[OUTFIT RECOMMENDATIONS] Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[OUTFIT RECOMMENDATIONS] Inner exception: {ex.InnerException.Message}");
            }
            return StatusCode(500, new { message = $"Error getting recommendations: {ex.Message}" });
        }
    }
}
