using System.Data;

namespace Silo.Application.Features;

public class MoveMenuLinkHandler(WmsApiContext context) : IRequestHandler<MoveMenuLinkCommand, bool>
{
    public async Task<bool> Handle(MoveMenuLinkCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var links = await context.MenuLinks.ToListAsync(cancellationToken);
        MenuLinkHierarchy.Move(links, request);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
