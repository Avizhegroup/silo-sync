namespace Silo.Application.Features;

public class GetAiWorkflowRunsHandler(WmsApiContext context) : IRequestHandler<GetAiWorkflowRunsQuery, GetAiWorkflowRunsVm>
{
    public async Task<GetAiWorkflowRunsVm> Handle(GetAiWorkflowRunsQuery request, CancellationToken cancellationToken)
        => new()
        {
            Runs = await context.AiWorkflowRuns
                .Where(r => r.WorkflowId == request.WorkflowId && (request.IsAdmin || r.UserId == request.UserId))
                .OrderByDescending(r => r.CreatedDate)
                .Take(50)
                .Select(r => new GetAiWorkflowRunsDto
                {
                    CreatedDate = r.CreatedDate,
                    Input = r.Input,
                    Output = r.Output,
                    IsSuccess = r.IsSuccess,
                    TotalTokenCount = r.TotalTokenCount
                })
                .ToListAsync(cancellationToken)
        };
}
