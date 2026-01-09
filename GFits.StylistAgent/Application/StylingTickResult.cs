using System;
using System.Collections.Generic;
using GFits.Core;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Describes the outcome of a single styling agent tick.
/// </summary>
public sealed record StylingTickResult(
    Guid OutfitRequestId,
    Guid OutfitRecommendationId,
    IReadOnlyList<Guid> ProductIds,
    double Score,
    DateTimeOffset CreatedAt) : TickResult;



