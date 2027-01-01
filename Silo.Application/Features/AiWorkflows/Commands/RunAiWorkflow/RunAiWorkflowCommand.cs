using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class RunAiWorkflowCommand : IRequest<RunAiWorkflowVm>
{
    /// <summary>Always taken from the token by the controller.</summary>
    [JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    [JsonIgnore]
    public bool IsAdmin { get; set; }

    public int WorkflowId { get; set; }

    public string Input { get; set; } = string.Empty;
}
