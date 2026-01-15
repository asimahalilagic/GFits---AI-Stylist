using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.Core;

namespace GFits.StylistAgent.Application;

public sealed record WardrobeTickResult(
    Guid? ItemId,
    string Message,
    DateTimeOffset CreatedAt) : TickResult;

public sealed class WardrobeAgent : SoftwareAgent<WardrobeTickResult>
{
    private readonly IWardrobeRepository _wardrobeRepository;

    public WardrobeAgent(IWardrobeRepository wardrobeRepository)
    {
        _wardrobeRepository = wardrobeRepository ?? throw new ArgumentNullException(nameof(wardrobeRepository));
    }

    public override Task<WardrobeTickResult?> StepAsync(CancellationToken cancellationToken = default)
    {

        return Task.FromResult<WardrobeTickResult?>(null);
    }
}
