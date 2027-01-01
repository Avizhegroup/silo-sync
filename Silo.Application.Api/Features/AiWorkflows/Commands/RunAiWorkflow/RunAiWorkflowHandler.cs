using Microsoft.Extensions.Logging;

namespace Silo.Application.Features;

public class RunAiWorkflowHandler(
    WmsApiContext context,
    ISiloAiClient siloAiClient,
    ILogger<RunAiWorkflowHandler> logger)
    : IRequestHandler<RunAiWorkflowCommand, RunAiWorkflowVm>
{
    private static readonly TimeSpan RunTimeout = TimeSpan.FromMinutes(5);

    public async Task<RunAiWorkflowVm> Handle(RunAiWorkflowCommand request, CancellationToken cancellationToken)
    {
        var entity = await context.AiWorkflows.AsNoTracking().FirstOrDefaultAsync(
            w => w.Id == request.WorkflowId && !w.IsDeleted && (request.IsAdmin || w.UserId == request.UserId),
            cancellationToken);

        if (entity is null)
        {
            return null!;
        }

        var definition = JsonSerializer.Deserialize<WorkflowDefinitionDto>(entity.DefinitionJson);

        var error = string.IsNullOrWhiteSpace(request.Input) || request.Input.Length > WorkflowDefinitionValidator.MaxTextLength
            ? TextResources.APP_StringKeys_AiWorkflow_InputRequired
            : WorkflowDefinitionValidator.Validate(definition);

        if (error is not null)
        {
            return new() { Error = error };
        }

        var trace = new WorkflowRunTrace();
        var response = new RunAiWorkflowVm();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        timeout.CancelAfter(RunTimeout);

        try
        {
            response.Output = await AgentWorkflowRunner.RunAsync(definition!, request.Input, siloAiClient, trace, timeout.Token);
            response.IsSuccess = response.Output is not null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI workflow {WorkflowId} failed for user {UserId}", entity.Id, request.UserId);
        }

        if (!response.IsSuccess)
        {
            response.Error = trace.IsPaymentRequired
                ? TextResources.APP_StringKeys_AiWorkflow_NoCredit
                : TextResources.APP_StringKeys_Alert_Fail;
        }

        response.Steps = trace.Steps;

        context.AiWorkflowRuns.Add(new()
        {
            WorkflowId = entity.Id,
            UserId = request.UserId,
            Input = request.Input,
            Output = response.Output,
            StepsJson = JsonSerializer.Serialize(trace.Steps),
            IsSuccess = response.IsSuccess,
            TotalTokenCount = trace.TotalTokenCount,
            PriceUsage = trace.PriceUsage,
            CreatedDate = DateTime.Now
        });

        // Tokens are already spent, so the run is recorded even when the caller disconnects.
        await context.SaveChangesAsync(CancellationToken.None);

        return response;
    }
}
