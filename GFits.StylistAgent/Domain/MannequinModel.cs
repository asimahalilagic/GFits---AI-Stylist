namespace GFits.StylistAgent.Domain;

public sealed record MannequinModel(
    BodyMeasurements Measurements,
    double HeightScale,
    double BustToHeightRatio,
    double WaistToHeightRatio,
    double HipsToHeightRatio);
