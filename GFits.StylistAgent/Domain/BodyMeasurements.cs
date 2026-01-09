using System;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Encapsulates key body measurements used for fit and proportion reasoning.
/// </summary>
public sealed class BodyMeasurements
{
    private const double MinHeightCm = 120.0;
    private const double MaxHeightCm = 230.0;

    private const double MinCircumferenceCm = 40.0;
    private const double MaxCircumferenceCm = 200.0;

    public double HeightCm { get; private set; }
    public double BustCm { get; private set; }
    public double WaistCm { get; private set; }
    public double HipsCm { get; private set; }

    private BodyMeasurements() { }

    public BodyMeasurements(double heightCm, double bustCm, double waistCm, double hipsCm)
    {
        HeightCm = ValidateRange(heightCm, MinHeightCm, MaxHeightCm, nameof(HeightCm));
        BustCm = ValidateRange(bustCm, MinCircumferenceCm, MaxCircumferenceCm, nameof(BustCm));
        WaistCm = ValidateRange(waistCm, MinCircumferenceCm, MaxCircumferenceCm, nameof(WaistCm));
        HipsCm = ValidateRange(hipsCm, MinCircumferenceCm, MaxCircumferenceCm, nameof(HipsCm));
    }

    private static double ValidateRange(double value, double min, double max, string name)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be a finite number.");
        }

        if (value < min || value > max)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be in the range [{min}, {max}].");
        }

        return value;
    }
}



