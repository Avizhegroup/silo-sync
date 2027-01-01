namespace Silo.Application.Features;

public class SaveAiWorkflowHandler(WmsApiContext context) : IRequestHandler<SaveAiWorkflowCommand, SaveAiWorkflowVm>
{
    public async Task<SaveAiWorkflowVm> Handle(SaveAiWorkflowCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;

        var error = name.Length is 0 or > 128
            ? TextResources.APP_StringKeys_AiWorkflow_NameRequired
            : WorkflowDefinitionValidator.Validate(request.Definition);

        if (error is not null || request.Definition is null)
        {
            return new() { Id = request.Id, Error = error };
        }

        Silo.Domains.Entities.AiWorkflows? entity;

        if (request.Id == 0)
        {
            entity = new() { UserId = request.UserId, CreatedDate = DateTime.Now };

            context.AiWorkflows.Add(entity);
        }
        else
        {
            entity = await context.AiWorkflows.FirstOrDefaultAsync(
                w => w.Id == request.Id && !w.IsDeleted && (request.IsAdmin || w.UserId == request.UserId),
                cancellationToken);

            if (entity is null)
            {
                return null!;
            }
        }

        entity.Name = name;
        entity.DefinitionJson = JsonSerializer.Serialize(request.Definition);
        entity.LastUpdated = DateTime.Now;

        await context.SaveChangesAsync(cancellationToken);

        return new() { Id = entity.Id };
    }
}
