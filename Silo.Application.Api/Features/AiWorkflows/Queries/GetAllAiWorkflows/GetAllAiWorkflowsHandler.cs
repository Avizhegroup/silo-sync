namespace Silo.Application.Features;

public class GetAllAiWorkflowsHandler(WmsApiContext context) : IRequestHandler<GetAllAiWorkflowsQuery, GetAllAiWorkflowsVm>
{
    public async Task<GetAllAiWorkflowsVm> Handle(GetAllAiWorkflowsQuery request, CancellationToken cancellationToken)
        => new()
        {
            Workflows = await context.AiWorkflows
                .Where(w => !w.IsDeleted && (request.IsAdmin || w.UserId == request.UserId))
                .OrderByDescending(w => w.LastUpdated)
                .Select(w => new GetAllAiWorkflowsDto { Id = w.Id, Name = w.Name })
                .ToListAsync(cancellationToken)
        };
}
