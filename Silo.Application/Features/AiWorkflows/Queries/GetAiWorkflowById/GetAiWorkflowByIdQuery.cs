using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class GetAiWorkflowByIdQuery : IRequest<GetAiWorkflowByIdVm>
{
    /// <summary>Always taken from the token by the controller.</summary>
    [JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    [JsonIgnore]
    public bool IsAdmin { get; set; }

    public int Id { get; set; }
}
