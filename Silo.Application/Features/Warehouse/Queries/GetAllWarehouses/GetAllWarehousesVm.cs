using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class GetAllWarehousesVm
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("DestinationCode")]
    public string DestinationCode { get; set; }

    [JsonPropertyName("DestinationTitle")]
    public string DestinationTitle { get; set; }

    /// <summary>
    /// Destination Type
    /// </summary>
    [JsonPropertyName("OperationalType")]
    public int OperationalType { get; set; } = -1;

    [JsonPropertyName("InventoryType")]
    public DestinationInventoryType InventoryType { get; set; } = DestinationInventoryType.NotSpecified;

    [JsonPropertyName("IsDefault")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("IsActive")]
    public bool IsActive { get; set; }

    [JsonPropertyName("DestinationTypeCode")]
    public string? DestinationTypeCode { get; set; }

    public string Coordinates { get; set; }

    public string? Epc  { get; set; }

    public bool AllowCancelTag { get; set; }

    public bool AllowRePrintTag { get; set; }

    public bool AllowEditInformation { get; set; }

    public bool AllowEditTagValue { get; set; }
    
    public bool AllowTransferProductCount { get; set; }
}

[JsonSerializable(typeof(ApiResponse<List<GetAllWarehousesVm>>))]
public partial class GetAllWarehousesVmContext : JsonSerializerContext
{
}

public enum DestinationInventoryType
{
    NotSpecified = -1,
    Virtual,
    Physical

}

