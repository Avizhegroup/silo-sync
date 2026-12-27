namespace Silo.Application.Features;

/// <summary>
/// The answer of WmsBusiness.SSaveTeamYarConsumptionRequest to the handheld.
/// An S method can not throw a readable error through the Wms/PostObject call, so a refusal is returned here with its reason.
/// </summary>
public class TeamYarConsumptionRequestResult
{
    public bool Saved { get; set; }

    /// <summary>
    /// The commandUniqueId of the saved request (the operator needs it to cancel).
    /// Several ids joined with ',' when there are more than 500 serials.
    /// </summary>
    public string CommandUniqueId { get; set; } = string.Empty;

    /// <summary>The reason when Saved is false.</summary>
    public string? Error { get; set; }

    public static TeamYarConsumptionRequestResult Fail(string error) => new() { Saved = false, Error = error };
}

/// <summary>
/// A consuming production unit the operator can choose on the handheld: the Warehouse code (sent as consumptionUnit)
/// and the Warehouse title (shown on the device; TeamYar only reads the code).
/// </summary>
public class TeamYarConsumptionUnit
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
}
