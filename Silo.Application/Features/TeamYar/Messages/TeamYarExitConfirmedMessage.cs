namespace Silo.Application.Features;

/// <summary>
/// ExitConfirmed: serials of a sales document left through the gate.
/// </summary>
public class TeamYarExitConfirmedMessage : TeamYarMessage
{
    public TeamYarExitConfirmedMessage() : base(TeamYarActions.ExitConfirmed)
    {
    }

    public string SalesDocumentCode { get; set; } = string.Empty;

    public string GateCode { get; set; } = string.Empty;

    public List<string> Serials { get; set; } = new();

    public string? VehiclePlate { get; set; }

    public string? WaybillNumber { get; set; }

    public string? DriverName { get; set; }
}
