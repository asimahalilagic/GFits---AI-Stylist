namespace GFits.StylistAgent.Domain;

/// <summary>
/// Lifecycle status of an outfit request.
/// </summary>
public enum OutfitRequestStatus
{
    Queued = 0,
    Processing = 1,
    Recommended = 2,
    Reviewed = 3,
    Failed = 4
}



