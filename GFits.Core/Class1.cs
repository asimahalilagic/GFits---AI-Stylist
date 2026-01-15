using System.Threading;
using System.Threading.Tasks;

namespace GFits.Core;

public record TickResult;

public abstract class SoftwareAgent<TTickResult>
    where TTickResult : TickResult
{

    public abstract Task<TTickResult?> StepAsync(CancellationToken cancellationToken = default);
}

public interface IPerceptionSource<TPercept>
{

    Task<TPercept?> GetPerceptAsync(CancellationToken cancellationToken = default);
}

public interface IPolicy<TPercept, TAction>
{

    Task<TAction?> DecideAsync(TPercept percept, CancellationToken cancellationToken = default);
}

public interface IActuator<TAction, TResult>
{

    Task<TResult?> ActAsync(TAction action, CancellationToken cancellationToken = default);
}

public interface ILearningComponent<TExperience>
{

    Task LearnAsync(TExperience experience, CancellationToken cancellationToken = default);
}
