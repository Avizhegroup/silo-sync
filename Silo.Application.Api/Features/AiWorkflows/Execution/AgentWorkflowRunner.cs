using Microsoft.Agents.AI.Workflows;

namespace Silo.Application.Features;

/// <summary>Turns a saved definition into a Microsoft Agent Framework workflow and runs it in process.</summary>
internal static class AgentWorkflowRunner
{
    public static async Task<string?> RunAsync(WorkflowDefinitionDto definition, string input,
        ISiloAiClient siloAiClient, WorkflowRunTrace trace, CancellationToken cancellationToken)
    {
        var bindings = definition.Nodes.ToDictionary(
            n => n.Id,
            n => (ExecutorBinding)new WorkflowNodeExecutor(n, siloAiClient, trace));

        var start = definition.Nodes.Single(n => n.Type == WorkflowNodeType.Start);

        var builder = new WorkflowBuilder(bindings[start.Id]);

        foreach (var edge in definition.Edges)
        {
            if (edge.Branch is null)
            {
                builder.AddEdge(bindings[edge.SourceId], bindings[edge.TargetId]);

                continue;
            }

            var expected = edge.Branch == WorkflowDefinitionValidator.YesBranch;

            builder.AddEdge<FlowMessage>(bindings[edge.SourceId], bindings[edge.TargetId],
                condition: message => message is not null && message.Matched == expected);
        }

        var workflow = builder
            .WithOutputFrom(definition.Nodes
                .Where(n => n.Type == WorkflowNodeType.Output)
                .Select(n => bindings[n.Id])
                .ToArray())
            .Build();

        await using var run = await InProcessExecution.RunAsync(workflow, new FlowMessage(input),
            cancellationToken: cancellationToken);

        string? output = null;

        foreach (var workflowEvent in run.NewEvents)
        {
            switch (workflowEvent)
            {
                case ExecutorFailedEvent or WorkflowErrorEvent:
                    return null;
                case WorkflowOutputEvent outputEvent when outputEvent.Data is FlowMessage message:
                    output = message.Text;
                    break;
            }
        }

        return output;
    }
}
