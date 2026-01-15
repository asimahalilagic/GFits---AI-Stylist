using System.Threading;
using System.Threading.Tasks;

namespace GFits.StylistAgent.Application;

public interface IGeminiAiClient
{

    Task<StylingRequestParseResult> ParseStylingRequestAsync(
        string userMessage,
        IReadOnlyCollection<string>? availableStyleTags = null,
        IReadOnlyCollection<string>? availableTrendTags = null,
        CancellationToken cancellationToken = default);
}

public sealed class StylingRequestParseResult
{
    public List<string> Colors { get; set; } = new();
    public List<string> StyleTags { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public string? Occasion { get; set; }
    public string? Season { get; set; }
    public string? Mood { get; set; }
    public string? Description { get; set; }
}
