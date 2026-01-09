using System;
using System.Collections.Generic;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Explains why a product was recommended using different algorithms and rules.
/// </summary>
public sealed class RecommendationExplanation
{
    public Guid ProductId { get; }
    public double OverallScore { get; }
    public IReadOnlyCollection<AlgorithmScore> AlgorithmScores { get; }
    public IReadOnlyCollection<string> Reasons { get; }
    public IReadOnlyCollection<string> AppliedRules { get; }
    public string? ColorHarmonyType { get; }
    public double? ColorHarmonyScore { get; }

    public RecommendationExplanation(
        Guid productId,
        double overallScore,
        IEnumerable<AlgorithmScore> algorithmScores,
        IEnumerable<string> reasons,
        IEnumerable<string> appliedRules,
        string? colorHarmonyType = null,
        double? colorHarmonyScore = null)
    {
        ProductId = productId;
        OverallScore = overallScore;
        AlgorithmScores = algorithmScores is IReadOnlyCollection<AlgorithmScore> scores
            ? scores
            : new List<AlgorithmScore>(algorithmScores);
        Reasons = reasons is IReadOnlyCollection<string> reasonsList
            ? reasonsList
            : new List<string>(reasons);
        AppliedRules = appliedRules is IReadOnlyCollection<string> rules
            ? rules
            : new List<string>(appliedRules);
        ColorHarmonyType = colorHarmonyType;
        ColorHarmonyScore = colorHarmonyScore;
    }
}

/// <summary>
/// Score contribution from a specific recommendation algorithm.
/// </summary>
public sealed class AlgorithmScore
{
    public string AlgorithmName { get; }
    public double Score { get; }
    public double Weight { get; }
    public string Explanation { get; }

    public AlgorithmScore(string algorithmName, double score, double weight, string explanation)
    {
        AlgorithmName = algorithmName;
        Score = score;
        Weight = weight;
        Explanation = explanation;
    }
}
