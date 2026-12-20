using System.Data;

namespace Silo.Application.Features;

public class UpdateMenuLinkHandler(WmsApiContext context) : IRequestHandler<UpdateMenuLinkCommand, ManageMenuLinkVm>
{
    public async Task<ManageMenuLinkVm> Handle(UpdateMenuLinkCommand request, CancellationToken cancellationToken)
    {
        MenuLinkHierarchy.ValidateMetadata(request.Title, request.Url, request.IconName);
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var links = await context.MenuLinks.ToListAsync(cancellationToken);
        var link = MenuLinkHierarchy.Require(links, request.Id);
        if (request.IsAndroid)
        {
            MenuLinkHierarchy.ValidateAndroid(link);
            if (request.ParentId is not null || links.Any(x => x.ParentId == link.Id))
            {
                throw new MenuLinkValidationException(MenuLinkMessages.Invalid);
            }
        }
        else
        {
            MenuLinkHierarchy.Reparent(links, link, request.ParentId);
        }

        link.Title = request.Title;
        link.Url = request.Url;
        link.IconName = request.IconName;
        link.Order = request.Order;
        link.IsShown = request.IsShown;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ManageMenuLinkVm.FromEntity(link);
    }
}
