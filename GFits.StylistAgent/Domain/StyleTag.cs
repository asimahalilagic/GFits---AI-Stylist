namespace GFits.StylistAgent.Domain;

/// <summary>
/// Describes a style-oriented tag associated with products or preferences.
/// </summary>
public sealed class StyleTag
{
    public string Value { get; private set; } = string.Empty;

    private StyleTag() { }

    public StyleTag(string value)
    {
        Value = value;
    }
}



