using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Infrastructure;

public sealed class PythonAiClient : IPythonAiClient
{
    private readonly HttpClient _httpClient;

    public PythonAiClient(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<(IReadOnlyList<Guid> ProductIds, double Score)> GetRecommendationAsync(
        string preferences,
        IReadOnlyList<Product> products,
        Guid? seedProductId = null,
        CancellationToken cancellationToken = default)
    {
        var requestBody = new
        {
            preferences = preferences,
            seedProductId = seedProductId,
            products = products.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                brand = p.Brand,
                category = p.Category,
                styleTags = p.StyleTags.Select(t => new { value = t.Value })
            }).ToList()
        };

        try
        {

            var response = await _httpClient.PostAsJsonAsync("http://localhost:8000/recommend", requestBody, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<RecommendationResponse>(cancellationToken: cancellationToken);

            return (result?.ProductIds.Select(Guid.Parse).ToList() ?? new List<Guid>(), result?.Score / 100.0 ?? 0.5);
        }
        catch (Exception)
        {

            return (products.Take(3).Select(p => p.Id).ToList(), 0.3);
        }
    }

    public async Task<bool> LearnFromFeedbackAsync(
        object feedbackData,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8000/learn", feedbackData, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>(cancellationToken: cancellationToken);
            if (result != null && result.ContainsKey("training_samples"))
            {
                Console.WriteLine($"[PYTHON AI CLIENT] Feedback learned. Total training samples: {result["training_samples"]}");
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PYTHON AI CLIENT] Error sending feedback to Python AI: {ex.Message}");
            Console.WriteLine($"[PYTHON AI CLIENT] Make sure Python AI service is running on http://localhost:8000");
            return false;
        }
    }

    public async Task<bool> TrainFromDatasetAsync(
        IReadOnlyList<object> dataset,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var requestBody = new { dataset = dataset };
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8000/train", requestBody, cancellationToken);
            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task<AiLearningStats> GetLearningStatsAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("http://localhost:8000/status", cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<StatusResponse>(cancellationToken: cancellationToken);

            if (result?.Learning != null)
            {
                return new AiLearningStats
                {
                    TrainingSamples = result.Learning.TrainingSamples,
                    UniqueUsers = result.Learning.UniqueUsers,
                    KnowledgeBaseSize = result.Learning.KnowledgeBaseSize,
                    VocabularySize = result.Learning.VocabularySize,
                    Status = result.Status ?? "unknown"
                };
            }

            return new AiLearningStats { Status = result?.Status ?? "unknown" };
        }
        catch (Exception)
        {
            return new AiLearningStats { Status = "unavailable" };
        }
    }

    public async Task<StylingRequestParseResult> ParseStylingRequestAsync(
        string userMessage,
        IReadOnlyCollection<string>? availableStyleTags = null,
        IReadOnlyCollection<string>? availableTrendTags = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            return new StylingRequestParseResult();
        }

        try
        {
            var requestBody = new
            {
                message = userMessage,
                availableStyleTags = availableStyleTags?.ToList() ?? new List<string>(),
                availableTrendTags = availableTrendTags?.ToList() ?? new List<string>()
            };

            var response = await _httpClient.PostAsJsonAsync("http://localhost:8000/parse", requestBody, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<ParseResponse>(cancellationToken: cancellationToken);

            if (result != null)
            {
                return new StylingRequestParseResult
                {
                    Colors = result.Colors ?? new List<string>(),
                    StyleTags = result.StyleTags ?? new List<string>(),
                    Categories = result.Categories ?? new List<string>(),
                    Occasion = result.Occasion,
                    Season = result.Season,
                    Mood = result.Mood,
                    Description = result.Description ?? userMessage
                };
            }

            return new StylingRequestParseResult { Description = userMessage };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PYTHON AI CLIENT] Error parsing styling request: {ex.Message}");
            Console.WriteLine($"[PYTHON AI CLIENT] Make sure Python AI service is running on http://localhost:8000");

            return new StylingRequestParseResult { Description = userMessage };
        }
    }

    private class ParseResponse
    {
        public List<string>? Colors { get; set; }
        public List<string>? StyleTags { get; set; }
        public List<string>? Categories { get; set; }
        public string? Occasion { get; set; }
        public string? Season { get; set; }
        public string? Mood { get; set; }
        public string? Description { get; set; }
    }

    private class RecommendationResponse
    {
        public List<string> ProductIds { get; set; } = new();
        public double Score { get; set; }
    }

    private class StatusResponse
    {
        public string? Status { get; set; }
        public string? Mode { get; set; }
        public string? Engine { get; set; }
        public LearningStatsResponse? Learning { get; set; }
    }

    private class LearningStatsResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("training_samples")]
        public int TrainingSamples { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("unique_users")]
        public int UniqueUsers { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("knowledge_base_size")]
        public int KnowledgeBaseSize { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("vectorizer_vocabulary_size")]
        public int VocabularySize { get; set; }
    }
}
