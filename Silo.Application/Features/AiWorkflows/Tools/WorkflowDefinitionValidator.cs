namespace Silo.Application.Features;

/// <summary>Rules shared by the designer and the API. Returns null when the graph can run.</summary>
public static class WorkflowDefinitionValidator
{
    public const int MaxNodes = 20;
    public const int MaxAgentNodes = 5;
    public const int MaxTextLength = 4000;
    public const string YesBranch = "yes";
    public const string NoBranch = "no";

    public static string? Validate(WorkflowDefinitionDto? definition)
    {
        var invalid = TextResources.APP_StringKeys_AiWorkflow_Invalid;

        if (definition?.Nodes is null || definition.Edges is null
            || definition.Nodes.Count is 0 or > MaxNodes
            || definition.Edges.Count > MaxNodes * 2
            || definition.Nodes.Any(n => n.Id is null || n.Title is null || n.Config is null
                || n.Id.Length is 0 or > 40 || !n.Id.All(char.IsLetterOrDigit)
                || n.Title.Length > 100 || n.Config.Length > MaxTextLength
                || !Enum.IsDefined(n.Type))
            || definition.Nodes.Select(n => n.Id).Distinct().Count() != definition.Nodes.Count)
        {
            return invalid;
        }

        var nodes = definition.Nodes.ToDictionary(n => n.Id);

        if (definition.Edges.Any(e => !nodes.ContainsKey(e.SourceId) || !nodes.ContainsKey(e.TargetId)
                || nodes[e.TargetId].Type == WorkflowNodeType.Start)
            || definition.Edges.Select(e => (e.SourceId, e.TargetId)).Distinct().Count() != definition.Edges.Count
            || nodes.Values.Count(n => n.Type == WorkflowNodeType.Start) != 1
            || nodes.Values.All(n => n.Type != WorkflowNodeType.Output)
            || nodes.Values.Count(n => n.Type == WorkflowNodeType.Agent) > MaxAgentNodes)
        {
            return invalid;
        }

        foreach (var node in nodes.Values)
        {
            var branches = definition.Edges.Where(e => e.SourceId == node.Id).Select(e => e.Branch).ToList();

            var connected = node.Type switch
            {
                WorkflowNodeType.Output => branches.Count == 0,
                WorkflowNodeType.Condition => branches.Count == 2
                    && branches.Contains(YesBranch) && branches.Contains(NoBranch),
                _ => branches.Count == 1 && branches[0] is null
            };

            if (!connected)
            {
                return TextResources.APP_StringKeys_AiWorkflow_Disconnected;
            }

            if (node.Type is WorkflowNodeType.Agent or WorkflowNodeType.Condition
                && string.IsNullOrWhiteSpace(node.Config))
            {
                return TextResources.APP_StringKeys_AiWorkflow_ConfigRequired;
            }
        }

        // Every node must be reachable from Start, and no path may loop.
        var visited = new HashSet<string>();
        var path = new HashSet<string>();

        bool HasCycle(string id)
        {
            if (path.Contains(id))
            {
                return true;
            }

            if (!visited.Add(id))
            {
                return false;
            }

            path.Add(id);

            var found = definition.Edges.Where(e => e.SourceId == id).Any(e => HasCycle(e.TargetId));

            path.Remove(id);

            return found;
        }

        var start = nodes.Values.First(n => n.Type == WorkflowNodeType.Start);

        return HasCycle(start.Id) || visited.Count != nodes.Count ? invalid : null;
    }
}
