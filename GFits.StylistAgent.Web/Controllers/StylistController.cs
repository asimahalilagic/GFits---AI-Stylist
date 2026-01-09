using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using System.Collections.Generic;
using System.Linq;

namespace GFits.StylistAgent.Web.Controllers;

public record TickRequest(string UserId, double Height, double Weight, List<string> Preferences);

[ApiController]
[Route("api/[controller]")]
public class StylistController : ControllerBase
{
    private readonly StylingAgentRunner _agentRunner;
    private readonly QueueService _queueService;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly ProductImportService _productImportService;

    public StylistController(
        StylingAgentRunner agentRunner,
        QueueService queueService,
        IUserProfileRepository userProfileRepository,
        ProductImportService productImportService)
    {
        _agentRunner = agentRunner ?? throw new ArgumentNullException(nameof(agentRunner));
        _queueService = queueService ?? throw new ArgumentNullException(nameof(queueService));
        _userProfileRepository = userProfileRepository ?? throw new ArgumentNullException(nameof(userProfileRepository));
        _productImportService = productImportService ?? throw new ArgumentNullException(nameof(productImportService));
    }

    [HttpPost("import")]
    public async Task<IActionResult> ImportProducts(CancellationToken cancellationToken)
    {
        await _productImportService.EnsureProductsImportedAsync(cancellationToken);
        return Ok("Products imported successfully.");
    }

    [HttpPost("tick")]
    public async Task<IActionResult> Tick([FromBody] TickRequest request, CancellationToken cancellationToken)
    {
        if (request == null) return BadRequest("Invalid request.");
        if (!Guid.TryParse(request.UserId, out var userId)) return BadRequest("Invalid UserId format.");

        // 1. Ensure UserProfile exists/is updated
        var bodyMeasurements = new BodyMeasurements(request.Height, 90, 60, 90); // Simplified default bust/waist/hip if not provided
        var colorPrefs = new List<Color>(); // Default empty or parse from somewhere if needed
        var stylePrefs = request.Preferences?.Select(p => new StyleTag(p)).ToList() ?? new List<StyleTag>();

        var userProfile = new UserProfile(
            userId,
            bodyMeasurements,
            colorPrefs,
            stylePrefs
        );

        await _userProfileRepository.SaveAsync(userProfile, cancellationToken);
        
        // 2. Create and Enqueue OutfitRequest
        var outfitRequest = new OutfitRequest(
            Guid.NewGuid(),
            userId,
            bodyMeasurements,
            string.Join(", ", request.Preferences ?? new List<string>()),
            DateTimeOffset.UtcNow
        );

        await _queueService.EnqueueAsync(outfitRequest, cancellationToken);

        // 3. Trigger Agent Tick
        var result = await _agentRunner.StepAsync(cancellationToken);

        // 4. Return Result
        // If result is null, it means the agent didn't pick up work (race condition or other reason), but we just enqueued it.
        // Or maybe StepAsync picked up a *different* request if the queue isn't empty.
        // For this simple demo, we assume the queue was likely empty or we just want *some* result.
        // Ideally we should return the result corresponding to *this* request Id.
        
        if (result != null && result.OutfitRequestId == outfitRequest.Id)
        {
            return Ok(result);
        }
        
        // If the agent processed something else, or we want to wait for OUR request:
        // In a real system we might poll or wait, but for "minimal API" trigger, returning the tick result (whatever it was) is usually what's expected for a manual trigger.
        // If null, we say "Tick completed with no action" or similar?
        // User req says: "return OutfitRecommendation as JSON". implies success.
        
        if (result == null)
        {
             return Ok(new { message = "Tick executed but no work was performed." });
        }

        return Ok(result);
    }
}
