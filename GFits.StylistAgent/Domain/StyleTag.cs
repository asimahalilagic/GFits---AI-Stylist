namespace GFits.StylistAgent.Domain;

public sealed class StyleTag
{
    public string Value { get; private set; } = string.Empty;

    private StyleTag() { }

    public StyleTag(string value)
    {
        Value = value;
    }
}
