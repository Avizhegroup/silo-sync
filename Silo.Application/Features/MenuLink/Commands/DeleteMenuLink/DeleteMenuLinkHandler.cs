using System.Data;

namespace Silo.Application.Features;

public class DeleteMenuLinkHandler(WmsApiContext context) : IRequestHandler<DeleteMenuLinkCommand, bool>
{
    public async Task<bool> Handle(DeleteMenuLinkCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var link = await context.MenuLinks.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken)
            ?? throw new MenuLinkNotFoundException();
        if (await context.MenuLinks.AnyAsync(x => x.ParentId == request.Id, cancellationToken))
        {
            throw new MenuLinkValidationException(MenuLinkMessages.HasChildren);
        }
        var quickAccesses = await context.UserQuickAccesses.Where(x => x.MenuLinkId == request.Id).ToListAsync(cancellationToken);
        context.UserQuickAccesses.RemoveRange(quickAccesses);
        context.MenuLinks.Remove(link);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
