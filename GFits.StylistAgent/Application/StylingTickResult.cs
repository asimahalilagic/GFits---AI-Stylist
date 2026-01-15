using System;
using System.Collections.Generic;
using GFits.Core;

namespace GFits.StylistAgent.Application;

public sealed record StylingTickResult(
    Guid OutfitRequestId,
    Guid OutfitRecommendationId,
    IReadOnlyList<Guid> ProductIds,
    double Score,
    DateTimeOffset CreatedAt) : TickResult;
