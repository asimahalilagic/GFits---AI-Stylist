using System;
using System.Collections.Generic;
using System.Linq;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Rule-based styling policy that scores products for a given user and context.
/// </summary>
public sealed class StylingPolicy
{
    private const double ColorHarmonyWeight = 0.4;
    private const double StyleMatchWeight = 0.3;
    private const double TrendMatchWeight = 0.2;
    private const double BodyProportionWeight = 0.1;

    public IReadOnlyList<Guid> RankProducts(
        UserProfile userProfile,
        BodyMeasurements requestMeasurements,
        IReadOnlyCollection<Product> products)
    {
        if (userProfile is null) throw new ArgumentNullException(nameof(userProfile));
        if (requestMeasurements is null) throw new ArgumentNullException(nameof(requestMeasurements));
        if (products is null) throw new ArgumentNullException(nameof(products));

        var scores = new List<(Guid ProductId, double Score)>(products.Count);

        foreach (var product in products)
        {
            var colorScore = ComputeColorHarmonyScore(userProfile, product);
            var styleScore = ComputeStyleMatchScore(userProfile, product);
            var trendScore = ComputeTrendMatchScore(userProfile, product);
            var bodyScore = ComputeBodyProportionScore(userProfile.BodyMeasurements, requestMeasurements);

            var totalScore =
                ColorHarmonyWeight * colorScore +
                StyleMatchWeight * styleScore +
                TrendMatchWeight * trendScore +
                BodyProportionWeight * bodyScore;

            scores.Add((product.Id, totalScore));
        }

        return scores
            .OrderByDescending(x => x.Score)
            .Select(x => x.ProductId)
            .ToList();
    }

    private static double ComputeColorHarmonyScore(UserProfile userProfile, Product product)
    {
        if (userProfile.ColorPreferences.Count == 0 || product.Colors.Count == 0)
        {
            return 0.5;
        }

        var preferredNames = new HashSet<string>(userProfile.ColorPreferences.Select(c => c.Name), StringComparer.OrdinalIgnoreCase);
        var matchCount = product.Colors.Count(c => preferredNames.Contains(c.Name));
        return Normalize(matchCount, product.Colors.Count);
    }

    private static double ComputeStyleMatchScore(UserProfile userProfile, Product product)
    {
        if (userProfile.StylePreferences.Count == 0 || product.StyleTags.Count == 0)
        {
            return 0.5;
        }

        var preferredStyles = new HashSet<string>(userProfile.StylePreferences.Select(s => s.Value), StringComparer.OrdinalIgnoreCase);
        var matchCount = product.StyleTags.Count(s => preferredStyles.Contains(s.Value));
        return Normalize(matchCount, product.StyleTags.Count);
    }

    private static double ComputeTrendMatchScore(UserProfile userProfile, Product product)
    {
        if (product.TrendTags.Count == 0)
        {
            return 0.5;
        }

        // Placeholder: without explicit user trend prefs, favor items with more trend tags slightly.
        return Normalize(product.TrendTags.Count, product.TrendTags.Count + 2);
    }

    private static double ComputeBodyProportionScore(BodyMeasurements profile, BodyMeasurements request)
    {
        // Simple heuristic: reward similarity in key ratios.
        double Ratio(double a, double b) => b == 0 ? 0 : a / b;

        var profileWaistHip = Ratio(profile.WaistCm, profile.HipsCm);
        var requestWaistHip = Ratio(request.WaistCm, request.HipsCm);

        var profileBustHip = Ratio(profile.BustCm, profile.HipsCm);
        var requestBustHip = Ratio(request.BustCm, request.HipsCm);

        var waistHipDiff = Math.Abs(profileWaistHip - requestWaistHip);
        var bustHipDiff = Math.Abs(profileBustHip - requestBustHip);

        // Map difference to [0,1] where smaller difference => higher score.
        double ScoreFromDiff(double diff) => 1.0 / (1.0 + diff * 5.0);

        var score = 0.5 * ScoreFromDiff(waistHipDiff) + 0.5 * ScoreFromDiff(bustHipDiff);
        return Clamp01(score);
    }

    private static double Normalize(int value, int max)
    {
        if (max <= 0) return 0.0;
        var v = (double)value / max;
        return Clamp01(v);
    }

    private static double Clamp01(double value) =>
        value < 0 ? 0 :
        value > 1 ? 1 :
        value;
}



