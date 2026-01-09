namespace GFits.StylistAgent.Domain;

/// <summary>
/// Describes a simplified 3D mannequin model derived from body measurements.
/// The actual rendering is handled elsewhere; this type only carries proportions.
/// </summary>
public sealed record MannequinModel(
    BodyMeasurements Measurements,
    double HeightScale,
    double BustToHeightRatio,
    double WaistToHeightRatio,
    double HipsToHeightRatio);



