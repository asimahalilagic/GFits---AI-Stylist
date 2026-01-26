using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;

namespace GFits.StylistAgent.Infrastructure;

public sealed class GeminiAiClient : IGeminiAiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _apiUrl;

    public GeminiAiClient(HttpClient httpClient, string apiKey)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
        _apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-pro:generateContent?key={_apiKey}";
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

            var styleTagsContext = availableStyleTags != null && availableStyleTags.Count > 0
                ? $"Available style tags in your wardrobe: {string.Join(", ", availableStyleTags.Take(50))}"
                : "";

            var trendTagsContext = availableTrendTags != null && availableTrendTags.Count > 0
                ? $"Available trend tags in your wardrobe: {string.Join(", ", availableTrendTags.Take(30))}"
                : "";

            var contextInfo = string.IsNullOrWhiteSpace(styleTagsContext) && string.IsNullOrWhiteSpace(trendTagsContext)
                ? ""
                : $"\n\n{styleTagsContext}\n{trendTagsContext}\n\nIMPORTANT: When extracting style tags, try to match them to the available style tags listed above. Use the closest match if an exact match isn't found. For example, if user says \"elegant\" and you see \"Elegant\" in the list, use \"Elegant\" (case-insensitive matching).";

            var prompt = $@"You are a fashion styling assistant. Parse the following user request and extract styling preferences.

User request: ""{userMessage}""{contextInfo}

IMPORTANT INSTRUCTIONS:
1. Extract ALL style descriptors mentioned or implied in the request
2. If available style tags are provided, try to match user's request to those tags (use closest match, case-insensitive)
3. If the user mentions an occasion (like ""going out"", ""party"", ""work"", ""date""), infer appropriate style tags
4. Extract trend-related terms as style tags if they describe the aesthetic
5. Be comprehensive - extract multiple style tags if the request suggests multiple aesthetics
6. If user mentions style terms not in the available list, still extract them but prioritize matching existing tags

Extract the following information and return ONLY a valid JSON object (no markdown, no code blocks, just pure JSON):
- colors: array of color names mentioned (e.g., [""white"", ""black"", ""red""])
- styleTags: array of style descriptors mentioned or implied (e.g., [""elegant"", ""casual"", ""formal"", ""streetwear"", ""chic"", ""trendy"", ""sophisticated""])
- categories: array of clothing categories if mentioned (e.g., [""Tops"", ""Bottoms"", ""Dresses"", ""Shoes""])
- occasion: string describing the occasion if mentioned (e.g., ""wedding"", ""work"", ""casual"", ""party"", ""going out"", ""night out"", ""dinner"", ""date"", ""club"", ""bar"")
- season: string if mentioned (e.g., ""spring"", ""summer"", ""fall"", ""winter"")
- mood: string describing the desired mood/aesthetic (e.g., ""elegant"", ""casual"", ""edgy"")
- description: brief summary of the request

Return JSON in this exact format:
{{
  ""colors"": [""white""],
  ""styleTags"": [""elegant"", ""chic""],
  ""categories"": [],
  ""occasion"": ""going out"",
  ""season"": null,
  ""mood"": ""elegant"",
  ""description"": ""all white elegant outfit for going out""
}}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            var response = await _httpClient.PostAsJsonAsync(_apiUrl, requestBody, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken: cancellationToken);

            if (result?.Candidates == null || result.Candidates.Length == 0)
            {
                Console.WriteLine("[GEMINI AI] No response from Gemini API");
                return new StylingRequestParseResult { Description = userMessage };
            }

            var responseText = result.Candidates[0].Content?.Parts?[0]?.Text;
            if (string.IsNullOrWhiteSpace(responseText))
            {
                Console.WriteLine("[GEMINI AI] Empty response from Gemini API");
                return new StylingRequestParseResult { Description = userMessage };
            }

            try
            {

                responseText = responseText.Trim();
                if (responseText.StartsWith("```json"))
                {
                    responseText = responseText.Substring(7);
                }
                if (responseText.StartsWith("```"))
                {
                    responseText = responseText.Substring(3);
                }
                if (responseText.EndsWith("```"))
                {
                    responseText = responseText.Substring(0, responseText.Length - 3);
                }
                responseText = responseText.Trim();

                var parseResult = JsonSerializer.Deserialize<StylingRequestParseResult>(responseText, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (parseResult != null)
                {
                    parseResult.Description = userMessage;
                    Console.WriteLine($"[GEMINI AI] Parsed request: Colors={string.Join(",", parseResult.Colors)}, Styles={string.Join(",", parseResult.StyleTags)}");
                    return parseResult;
                }
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[GEMINI AI] Failed to parse JSON response: {ex.Message}");
                Console.WriteLine($"[GEMINI AI] Response text: {responseText}");
            }

            return ExtractKeywordsFallback(userMessage, availableStyleTags, availableTrendTags);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GEMINI AI] Error calling Gemini API: {ex.Message}");
            Console.WriteLine($"[GEMINI AI] Stack trace: {ex.StackTrace}");

            return ExtractKeywordsFallback(userMessage, availableStyleTags, availableTrendTags);
        }
    }

    private StylingRequestParseResult ExtractKeywordsFallback(
        string userMessage,
        IReadOnlyCollection<string>? availableStyleTags = null,
        IReadOnlyCollection<string>? availableTrendTags = null)
    {
        var result = new StylingRequestParseResult { Description = userMessage };
        var lowerMessage = userMessage.ToLowerInvariant();

        var colors = new[] { "white", "black", "red", "blue", "green", "yellow", "pink", "purple", "orange", "brown", "gray", "grey", "beige", "navy" };
        foreach (var color in colors)
        {
            if (lowerMessage.Contains(color))
            {
                result.Colors.Add(color);
            }
        }

        var styleKeywords = new Dictionary<string, string[]>
        {

            { "elegant", new[] { "elegant", "elegance", "sophisticated", "refined", "polished" } },
            { "formal", new[] { "formal", "dressy", "black tie", "black-tie" } },
            { "chic", new[] { "chic", "stylish", "fashionable" } },
            { "sophisticated", new[] { "sophisticated", "sophistication", "classy", "upscale" } },
            { "professional", new[] { "professional", "business", "corporate", "office" } },

            { "casual", new[] { "casual", "relaxed", "comfortable", "everyday", "day-to-day" } },
            { "streetwear", new[] { "streetwear", "street", "urban", "hip-hop", "hiphop" } },
            { "sporty", new[] { "sporty", "athletic", "sport", "active", "gym", "workout" } },
            { "relaxed", new[] { "relaxed", "laid-back", "easygoing" } },

            { "minimalist", new[] { "minimalist", "minimal", "simple", "clean", "basic" } },
            { "vintage", new[] { "vintage", "retro", "old-school", "oldschool", "classic", "throwback" } },
            { "modern", new[] { "modern", "contemporary", "current", "trendy" } },
            { "classic", new[] { "classic", "timeless", "traditional", "conventional" } },
            { "edgy", new[] { "edgy", "bold", "daring", "aggressive", "tough" } },
            { "feminine", new[] { "feminine", "girly", "girlish", "dainty", "delicate", "soft" } },
            { "masculine", new[] { "masculine", "manly", "strong", "rugged" } },
            { "bohemian", new[] { "bohemian", "boho", "hippie", "free-spirited" } },
            { "romantic", new[] { "romantic", "romantic", "dreamy", "soft", "feminine" } },
            { "trendy", new[] { "trendy", "fashion-forward", "fashionforward", "in-style", "current" } },

            { "party", new[] { "party", "night out", "nightout", "going out", "going-out", "club", "bar" } },
            { "date", new[] { "date", "dating", "romantic" } },
            { "work", new[] { "work", "office", "business", "professional" } },
            { "wedding", new[] { "wedding", "ceremony", "formal", "elegant" } }
        };

        foreach (var (styleTag, keywords) in styleKeywords)
        {
            if (keywords.Any(keyword => lowerMessage.Contains(keyword, StringComparison.OrdinalIgnoreCase)))
            {
                result.StyleTags.Add(styleTag);
            }
        }

        if (result.StyleTags.Count == 0)
        {
            var occasionLower = lowerMessage;
            if (occasionLower.Contains("going out") || occasionLower.Contains("party") || occasionLower.Contains("night out") ||
                occasionLower.Contains("club") || occasionLower.Contains("bar"))
            {
                result.StyleTags.Add("elegant");
                result.StyleTags.Add("chic");
                if (string.IsNullOrWhiteSpace(result.Occasion))
                    result.Occasion = "going out";
            }
            else if (occasionLower.Contains("work") || occasionLower.Contains("office") || occasionLower.Contains("business"))
            {
                result.StyleTags.Add("professional");
                result.StyleTags.Add("formal");
                if (string.IsNullOrWhiteSpace(result.Occasion))
                    result.Occasion = "work";
            }
            else if (occasionLower.Contains("date") || occasionLower.Contains("romantic"))
            {
                result.StyleTags.Add("romantic");
                result.StyleTags.Add("elegant");
                if (string.IsNullOrWhiteSpace(result.Occasion))
                    result.Occasion = "date";
            }
            else if (occasionLower.Contains("casual") || occasionLower.Contains("weekend") || occasionLower.Contains("everyday"))
            {
                result.StyleTags.Add("casual");
                if (string.IsNullOrWhiteSpace(result.Occasion))
                    result.Occasion = "casual";
            }
        }

        result.StyleTags = result.StyleTags.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        Console.WriteLine($"[GEMINI AI FALLBACK] Extracted styles: {string.Join(", ", result.StyleTags)} (from {availableStyleTags?.Count ?? 0} available tags)");

        var categories = new[] { "tops", "bottoms", "dresses", "shoes", "accessories", "outerwear" };
        foreach (var category in categories)
        {
            if (lowerMessage.Contains(category))
            {
                result.Categories.Add(category);
            }
        }

        Console.WriteLine($"[GEMINI AI] Using fallback keyword extraction: Colors={string.Join(",", result.Colors)}, Styles={string.Join(",", result.StyleTags)}");
        return result;
    }

    private static int LevenshteinDistance(string s, string t)
    {
        if (string.IsNullOrEmpty(s)) return string.IsNullOrEmpty(t) ? 0 : t.Length;
        if (string.IsNullOrEmpty(t)) return s.Length;

        int n = s.Length;
        int m = t.Length;
        int[,] d = new int[n + 1, m + 1];

        for (int i = 0; i <= n; d[i, 0] = i++) { }
        for (int j = 0; j <= m; d[0, j] = j++) { }

        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }
        return d[n, m];
    }

    private class GeminiResponse
    {
        public GeminiCandidate[]? Candidates { get; set; }
    }

    private class GeminiCandidate
    {
        public GeminiContent? Content { get; set; }
    }

    private class GeminiContent
    {
        public GeminiPart[]? Parts { get; set; }
    }

    private class GeminiPart
    {
        public string? Text { get; set; }
    }
}
