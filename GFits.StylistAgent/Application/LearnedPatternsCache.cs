using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

public sealed class LearnedPatternsCache
{
    private readonly HashSet<(string, string)> _incompatiblePairs = new();
    private readonly object _lock = new();
    private readonly IUserFeedbackRepository? _feedbackRepository;

    public LearnedPatternsCache(IUserFeedbackRepository? feedbackRepository = null)
    {
        _feedbackRepository = feedbackRepository;

        _ = LoadFromDatabaseAsync();
    }

    public void AddIncompatiblePair(string item1, string item2)
    {
        if (string.IsNullOrWhiteSpace(item1) || string.IsNullOrWhiteSpace(item2))
            return;

        var normalized1 = item1.Trim().ToLowerInvariant();
        var normalized2 = item2.Trim().ToLowerInvariant();

        if (normalized1.Length < 3 || normalized2.Length < 3)
            return;

        lock (_lock)
        {
            var pair = normalized1.CompareTo(normalized2) < 0
                ? (normalized1, normalized2)
                : (normalized2, normalized1);

            if (!_incompatiblePairs.Contains(pair))
            {
                _incompatiblePairs.Add(pair);
                Console.WriteLine($"[LEARNED PATTERNS CACHE] ✓ Added incompatible pair: ({pair.Item1}, {pair.Item2})");
            }
        }
    }

    public void ExtractAndAddFromComment(string? comment, List<string>? productNames = null, List<string>? productCategories = null)
    {
        if (string.IsNullOrWhiteSpace(comment))
            return;

        var commentLower = comment.ToLowerInvariant();

        var patterns = new[]
        {

            @"(\w+)\s+ne\s+ide\s+(?:uz|sa|s)\s+(\w+)",
            @"(\w+)\s+i\s+(\w+)\s+ne\s+idu\s+(?:zajedno|skupa)",
            @"(\w+)\s+se\s+ne\s+slaze\s+(?:sa|s)\s+(\w+)",
            @"(\w+)\s+ne\s+pasuje\s+(?:uz|sa|s)\s+(\w+)",
            @"(\w+)\s+ne\s+odgovara\s+(?:uz|sa|s)\s+(\w+)",

            @"(\w+)\s+(?:doesn'?t|does\s+not)\s+go\s+with\s+(\w+)",
            @"(\w+)\s+and\s+(\w+)\s+(?:don'?t|do\s+not)\s+(?:go|match)",
            @"(\w+)\s+(?:doesn'?t|does\s+not)\s+match\s+with\s+(\w+)",
            @"(\w+)\s+is\s+incompatible\s+with\s+(\w+)",
            @"(\w+)\s+and\s+(\w+)\s+are\s+incompatible",
        };

        foreach (var pattern in patterns)
        {
            var matches = Regex.Matches(commentLower, pattern);
            foreach (Match match in matches)
            {
                if (match.Groups.Count >= 3)
                {
                    var item1 = match.Groups[1].Value.Trim();
                    var item2 = match.Groups[2].Value.Trim();

                    if (!string.IsNullOrEmpty(item1) && !string.IsNullOrEmpty(item2)
                        && item1.Length > 2 && item2.Length > 2)
                    {
                        AddIncompatiblePair(item1, item2);
                    }
                }
            }
        }

        if (productNames != null)
        {
            foreach (var name in productNames)
            {
                var nameWords = name.ToLowerInvariant().Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var word in nameWords)
                {
                    if (word.Length > 3 && commentLower.Contains(word))
                    {

                        var commentWords = commentLower.Split(new[] { ' ', ',', '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var commentWord in commentWords)
                        {
                            if (commentWord.Length > 3 && commentWord != word)
                            {

                                var negativePhrases = new[] { "ne ide", "doesn't go", "not go", "incompatible", "doesn't match", "ne idu", "don't go" };
                                var wordIndex = commentLower.IndexOf(word);
                                var commentWordIndex = commentLower.IndexOf(commentWord);

                                if (wordIndex != -1 && commentWordIndex != -1)
                                {
                                    var start = Math.Min(wordIndex, commentWordIndex);
                                    var end = Math.Max(wordIndex + word.Length, commentWordIndex + commentWord.Length);
                                    var segment = commentLower.Substring(start, end - start);

                                    if (negativePhrases.Any(neg => segment.Contains(neg)))
                                    {
                                        AddIncompatiblePair(word, commentWord);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    public IReadOnlyCollection<(string, string)> GetIncompatiblePairs()
    {
        lock (_lock)
        {
            return _incompatiblePairs.ToList().AsReadOnly();
        }
    }

    public bool AreIncompatible(string item1, string item2)
    {
        if (string.IsNullOrWhiteSpace(item1) || string.IsNullOrWhiteSpace(item2))
            return false;

        var normalized1 = item1.Trim().ToLowerInvariant();
        var normalized2 = item2.Trim().ToLowerInvariant();

        lock (_lock)
        {
            var pair = normalized1.CompareTo(normalized2) < 0
                ? (normalized1, normalized2)
                : (normalized2, normalized1);

            return _incompatiblePairs.Contains(pair);
        }
    }

    private async System.Threading.Tasks.Task LoadFromDatabaseAsync()
    {
        if (_feedbackRepository == null)
            return;

        try
        {
            var allFeedback = await _feedbackRepository.GetAllAsync(CancellationToken.None);
            var negativeFeedback = allFeedback.Where(f =>
                f.Type == FeedbackType.Disliked ||
                f.Rating <= 2);

            foreach (var feedback in negativeFeedback)
            {
                if (!string.IsNullOrWhiteSpace(feedback.Comment))
                {
                    ExtractAndAddFromComment(feedback.Comment);
                }
            }

            Console.WriteLine($"[LEARNED PATTERNS CACHE] Loaded {_incompatiblePairs.Count} incompatible pairs from database");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[LEARNED PATTERNS CACHE] Error loading from database: {ex.Message}");
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _incompatiblePairs.Clear();
        }
    }
}
