namespace Silo.Application.Features;

/// <summary>
/// Locate: serials moved between two warehouses.
/// </summary>
public class TeamYarLocateMessage : TeamYarMessage
{
    public TeamYarLocateMessage() : base(TeamYarActions.Locate)
    {
    }

    public string OperationCode { get; set; } = string.Empty;

    public string SourceWarehouseCode { get; set; } = string.Empty;

    public string DestinationWarehouseCode { get; set; } = string.Empty;

    /// <summary>Required when the destination is the dock warehouse.</summary>
    public string? SalesDocumentCode { get; set; }

    public List<string> Serials { get; set; } = new();
}
