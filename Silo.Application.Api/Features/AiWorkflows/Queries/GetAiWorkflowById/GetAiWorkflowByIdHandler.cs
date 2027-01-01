namespace Silo.Application.Features;

public class GetAiWorkflowByIdHandler(WmsApiContext context) : IRequestHandler<GetAiWorkflowByIdQuery, GetAiWorkflowByIdVm>
{
    public async Task<GetAiWorkflowByIdVm> Handle(GetAiWorkflowByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await context.AiWorkflows.AsNoTracking().FirstOrDefaultAsync(
            w => w.Id == request.Id && !w.IsDeleted && (request.IsAdmin || w.UserId == request.UserId),
            cancellationToken);

        return entity is null
            ? null!
            : new()
            {
                Id = entity.Id,
                Name = entity.Name,
                Definition = JsonSerializer.Deserialize<WorkflowDefinitionDto>(entity.DefinitionJson) ?? new()
            };
    }
}
