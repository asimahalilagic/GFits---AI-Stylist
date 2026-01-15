using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

public interface IPythonAiClient
{
    Task<(IReadOnlyList<Guid> ProductIds, double Score)> GetRecommendationAsync(
        string preferences,
        IReadOnlyList<Product> products,
        Guid? seedProductId = null,
        CancellationToken cancellationToken = default);

    Task<bool> LearnFromFeedbackAsync(
        object feedbackData,
        CancellationToken cancellationToken = default);

    Task<bool> TrainFromDatasetAsync(
        IReadOnlyList<object> dataset,
        CancellationToken cancellationToken = default);

    Task<AiLearningStats> GetLearningStatsAsync(
        CancellationToken cancellationToken = default);

    Task<StylingRequestParseResult> ParseStylingRequestAsync(
        string userMessage,
        IReadOnlyCollection<string>? availableStyleTags = null,
        IReadOnlyCollection<string>? availableTrendTags = null,
        CancellationToken cancellationToken = default);
}

public sealed class AiLearningStats
{
    public int TrainingSamples { get; set; }
    public int UniqueUsers { get; set; }
    public int KnowledgeBaseSize { get; set; }
    public int VocabularySize { get; set; }
    public string Status { get; set; } = string.Empty;
}
