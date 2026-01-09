using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web;

[ApiController]
[Route("api/[controller]")]
public sealed class OutfitRequestController : ControllerBase
{
    private readonly QueueService _queueService;

    public OutfitRequestController(QueueService queueService)
    {
        _queueService = queueService ?? throw new ArgumentNullException(nameof(queueService));
    }

    [HttpPost]
    public async Task<ActionResult<EnqueueOutfitRequestResponse>> EnqueueAsync(
        [FromBody] EnqueueOutfitRequestRequest request,
        CancellationToken cancellationToken)
    {
        var body = new BodyMeasurements(
            request.BodyMeasurements.HeightCm,
            request.BodyMeasurements.BustCm,
            request.BodyMeasurements.WaistCm,
            request.BodyMeasurements.HipsCm);

        var outfitRequest = new OutfitRequest(
            Guid.NewGuid(),
            request.UserId,
            body,
            request.Preferences,
            DateTimeOffset.UtcNow);

        await _queueService.EnqueueAsync(outfitRequest, cancellationToken).ConfigureAwait(false);

        var response = new EnqueueOutfitRequestResponse(outfitRequest.Id, outfitRequest.Status.ToString());
        return Accepted(response);
    }

    [HttpGet("status/{requestId:guid}")]
    public async Task<ActionResult<OutfitRequestStatusResponse>> GetStatusAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        // Web layer responsibility: expose status endpoint
        // Business logic (getting request) is in Application layer (QueueService)
        var request = await _queueService.GetByIdAsync(requestId, cancellationToken).ConfigureAwait(false);

        if (request is null)
        {
            return NotFound();
        }

        return Ok(new OutfitRequestStatusResponse(request.Id, request.Status.ToString()));
    }
}

public sealed record EnqueueOutfitRequestRequest(
    Guid UserId,
    OutfitRequestBodyMeasurementsDto BodyMeasurements,
    string Preferences);

public sealed record OutfitRequestBodyMeasurementsDto(
    double HeightCm,
    double BustCm,
    double WaistCm,
    double HipsCm);

public sealed record EnqueueOutfitRequestResponse(Guid RequestId, string Status);

public sealed record OutfitRequestStatusResponse(Guid RequestId, string Status);



