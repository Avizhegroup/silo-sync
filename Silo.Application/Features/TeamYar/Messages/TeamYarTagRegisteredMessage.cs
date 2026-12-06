namespace Silo.Application.Features;

/// <summary>
/// TagRegistered: the RFID tag of a serial received with SaveTag is registered.
/// </summary>
public class TeamYarTagRegisteredMessage : TeamYarMessage
{
    public TeamYarTagRegisteredMessage() : base(TeamYarActions.TagRegistered)
    {
    }

    public List<TeamYarTagRegisteredItem> Data { get; set; } = new();
}

public class TeamYarTagRegisteredItem
{
    public string ProductSerial { get; set; } = string.Empty;

    public string Epc { get; set; } = string.Empty;

    /// <summary>The document code received in SaveTag.</summary>
    public string DocumentCode { get; set; } = string.Empty;

    public string? WarehouseCode { get; set; }
}
