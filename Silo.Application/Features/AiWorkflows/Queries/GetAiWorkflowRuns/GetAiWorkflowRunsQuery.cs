using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class GetAiWorkflowRunsQuery : IRequest<GetAiWorkflowRunsVm>
{
    /// <summary>Always taken from the token by the controller.</summary>
    [JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    [JsonIgnore]
    public bool IsAdmin { get; set; }

    public int WorkflowId { get; set; }
}
