using System.Data;
using Silo.Domains.Entities.Api;

namespace Silo.Application.Features;

public class CreateMenuLinkHandler(WmsApiContext context) : IRequestHandler<CreateMenuLinkCommand, ManageMenuLinkVm>
{
    public async Task<ManageMenuLinkVm> Handle(CreateMenuLinkCommand request, CancellationToken cancellationToken)
    {
        MenuLinkHierarchy.ValidateMetadata(request.Title, request.Url, request.IconName);
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var links = await context.MenuLinks.ToListAsync(cancellationToken);
        var level = 1;
        if (request.IsAndroid)
        {
            if (request.ParentId is not null)
            {
                throw new MenuLinkValidationException(MenuLinkMessages.Invalid);
            }
            level = 10;
        }
        else if (request.ParentId is int parentId)
        {
            var parent = MenuLinkHierarchy.Require(links, parentId);
            level = MenuLinkHierarchy.WebLevel(links, parent) + 1;
            if (level > 3)
            {
                throw new MenuLinkValidationException(MenuLinkMessages.Invalid);
            }
        }

        var link = new MenuLink
        {
            Title = request.Title,
            Url = request.Url,
            IconName = request.IconName,
            ParentId = request.ParentId,
            Level = level,
            Order = request.Order,
            IsShown = request.IsShown,
            IsDedicated = false
        };
        context.MenuLinks.Add(link);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ManageMenuLinkVm.FromEntity(link);
    }
}
