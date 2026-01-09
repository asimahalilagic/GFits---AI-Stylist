using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Creates simplified mannequin models from body measurements for UI visualization.
/// </summary>
public sealed class MannequinService
{
    public Task<MannequinModel> CreateForUserAsync(UserProfile userProfile, CancellationToken cancellationToken = default)
    {
        if (userProfile is null) throw new ArgumentNullException(nameof(userProfile));
        return Task.FromResult(CreateFromMeasurements(userProfile.BodyMeasurements));
    }

    public MannequinModel CreateFromMeasurements(BodyMeasurements measurements)
    {
        if (measurements is null) throw new ArgumentNullException(nameof(measurements));

        var height = measurements.HeightCm;
        var heightScale = height / 170.0; // normalize around a reference height

        double Ratio(double value) => height == 0 ? 0 : value / height;

        var bustRatio = Ratio(measurements.BustCm);
        var waistRatio = Ratio(measurements.WaistCm);
        var hipsRatio = Ratio(measurements.HipsCm);

        return new MannequinModel(
            measurements,
            HeightScale: heightScale,
            BustToHeightRatio: bustRatio,
            WaistToHeightRatio: waistRatio,
            HipsToHeightRatio: hipsRatio);
    }
}



