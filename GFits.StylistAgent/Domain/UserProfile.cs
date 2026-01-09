using System;
using System.Collections.Generic;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Captures long-lived user-specific information relevant to styling decisions.
/// </summary>
public sealed class UserProfile
{
    public Guid UserId { get; }
    public BodyMeasurements BodyMeasurements { get; }
    public IReadOnlyCollection<Color> ColorPreferences { get; }
    public IReadOnlyCollection<StyleTag> StylePreferences { get; }

    #pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    private UserProfile() { }
    #pragma warning restore CS8618

    public UserProfile(
        Guid userId,
        BodyMeasurements bodyMeasurements,
        IEnumerable<Color> colorPreferences,
        IEnumerable<StyleTag> stylePreferences)
    {
        UserId = userId != Guid.Empty ? userId : throw new ArgumentException("User Id must not be empty.", nameof(userId));
        BodyMeasurements = bodyMeasurements ?? throw new ArgumentNullException(nameof(bodyMeasurements));

        ColorPreferences = colorPreferences is null
            ? Array.Empty<Color>()
            : colorPreferences is IReadOnlyCollection<Color> colorCollection
                ? colorCollection
                : new List<Color>(colorPreferences);

        StylePreferences = stylePreferences is null
            ? Array.Empty<StyleTag>()
            : stylePreferences is IReadOnlyCollection<StyleTag> styleCollection
                ? styleCollection
                : new List<StyleTag>(stylePreferences);
    }
}



