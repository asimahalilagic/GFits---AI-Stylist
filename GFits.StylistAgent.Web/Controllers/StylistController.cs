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

        var bodyMeasurements = new BodyMeasurements(request.Height, 90, 60, 90);
        var colorPrefs = new List<Color>();
        var stylePrefs = request.Preferences?.Select(p => new StyleTag(p)).ToList() ?? new List<StyleTag>();

        var userProfile = new UserProfile(
            userId,
            bodyMeasurements,
            colorPrefs,
            stylePrefs
        );

        await _userProfileRepository.SaveAsync(userProfile, cancellationToken);

        var outfitRequest = new OutfitRequest(
            Guid.NewGuid(),
            userId,
            bodyMeasurements,
            string.Join(", ", request.Preferences ?? new List<string>()),
            DateTimeOffset.UtcNow
        );

        await _queueService.EnqueueAsync(outfitRequest, cancellationToken);

        var result = await _agentRunner.StepAsync(cancellationToken);

        if (result != null && result.OutfitRequestId == outfitRequest.Id)
        {
            return Ok(result);
        }

        if (result == null)
        {
             return Ok(new { message = "Tick executed but no work was performed." });
        }

        return Ok(result);
    }
}
