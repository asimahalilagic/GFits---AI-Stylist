namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents a basic color value in the domain.
/// </summary>
public sealed class Color
{
    public string Name { get; private set; } = string.Empty;

    private Color() { }

    public Color(string name)
    {
        Name = name;
    }
}



