namespace GFits.StylistAgent.Domain;

/// <summary>
/// Describes a trend-oriented tag associated with products or recommendations.
/// </summary>
public sealed class TrendTag
{
    public string Value { get; private set; } = string.Empty;

    private TrendTag() { }

    public TrendTag(string value)
    {
        Value = value;
    }
}



