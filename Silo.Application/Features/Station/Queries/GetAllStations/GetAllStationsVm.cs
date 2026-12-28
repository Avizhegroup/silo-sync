using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class GetAllStationsVm
{
    public List<GetAllStationsDto> List { get; set; }
}

[JsonSerializable(typeof(ApiResponse<List<GetAllStationsVm>>))]
public partial class GetAllStationsVmContext : JsonSerializerContext
{

}
