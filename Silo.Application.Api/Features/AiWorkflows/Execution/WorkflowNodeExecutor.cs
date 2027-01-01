using System.Net;
using Microsoft.Agents.AI.Workflows;
using Silo.Shared.Tools;

namespace Silo.Application.Features;

internal sealed class WorkflowNodeExecutor(WorkflowNodeDto node, ISiloAiClient siloAiClient, WorkflowRunTrace trace)
    : Executor<FlowMessage, FlowMessage>(node.Id)
{
    public override async ValueTask<FlowMessage> HandleAsync(FlowMessage message, IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        var result = node.Type switch
        {
            WorkflowNodeType.Agent => new FlowMessage(await AskAsync(message.Text, cancellationToken)),
            WorkflowNodeType.Condition => message with
            {
                Matched = message.Text.Contains(node.Config.Trim(), StringComparison.OrdinalIgnoreCase)
            },
            _ => message
        };

        trace.Steps.Add(new() { NodeId = node.Id, Title = node.Title, Text = result.Text });

        return result;
    }

    private async Task<string> AskAsync(string input, CancellationToken cancellationToken)
    {
        var prompt = $"{node.Config}{Environment.NewLine}{Environment.NewLine}<INPUT>{Environment.NewLine}{input}{Environment.NewLine}</INPUT>";

        var response = await siloAiClient.SendAsync(null, prompt, RagDocType.GeneralChat, cancellationToken);

        if (response?.StatusCode == HttpStatusCode.PaymentRequired)
        {
            trace.IsPaymentRequired = true;
        }

        if (response is null || response.StatusCode is not (null or HttpStatusCode.OK))
        {
            throw new InvalidOperationException($"Silo AI request failed ({response?.StatusCode}).");
        }

        trace.TotalTokenCount += response.TokenUsage?.TotalTokenCount ?? 0;
        trace.PriceUsage += response.Price?.Toman ?? response.PriceUsage ?? 0;

        // Model text is never executed here: command blocks are removed, not run against the database.
        AiCommandTools.TryExtractChartBlock(response.ResponseText ?? string.Empty, out var text, out _, out _);

        return AiCommandTools.StripSearchBlocks(AiCommandTools.StripSqlBlocks(text)).Trim();
    }
}
