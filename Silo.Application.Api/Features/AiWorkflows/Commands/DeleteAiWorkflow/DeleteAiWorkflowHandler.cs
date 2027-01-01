namespace Silo.Application.Features;

public class DeleteAiWorkflowHandler(WmsApiContext context) : IRequestHandler<DeleteAiWorkflowCommand, DeleteAiWorkflowVm>
{
    public async Task<DeleteAiWorkflowVm> Handle(DeleteAiWorkflowCommand request, CancellationToken cancellationToken)
    {
        var entity = await context.AiWorkflows.FirstOrDefaultAsync(
            w => w.Id == request.Id && (request.IsAdmin || w.UserId == request.UserId), cancellationToken);

        if (entity is null)
        {
            return new() { Result = false };
        }

        entity.IsDeleted = true;

        await context.SaveChangesAsync(cancellationToken);

        return new() { Result = true };
    }
}
