namespace GFits.StylistAgent.Domain;

public sealed class Color
{
    public string Name { get; private set; } = string.Empty;

    private Color() { }

    public Color(string name)
    {
        Name = name;
    }
}
