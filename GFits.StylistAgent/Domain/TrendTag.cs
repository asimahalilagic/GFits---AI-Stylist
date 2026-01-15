namespace GFits.StylistAgent.Domain;

public sealed class TrendTag
{
    public string Value { get; private set; } = string.Empty;

    private TrendTag() { }

    public TrendTag(string value)
    {
        Value = value;
    }
}
