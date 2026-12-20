namespace Silo.Application.Features;

public class GetManageMenuLinksHandler(WmsApiContext context) : IRequestHandler<GetManageMenuLinksQuery, List<ManageMenuLinkVm>>
{
    public async Task<List<ManageMenuLinkVm>> Handle(GetManageMenuLinksQuery request, CancellationToken cancellationToken)
        => await context.MenuLinks.AsNoTracking()
            .OrderBy(x => x.Order ?? 0).ThenBy(x => x.Id)
            .Select(x => new ManageMenuLinkVm
            {
                Id = x.Id,
                Title = x.Title,
                Url = x.Url,
                IconName = x.IconName,
                ParentId = x.ParentId,
                Level = x.Level,
                Order = x.Order,
                IsShown = x.IsShown,
                IsDedicated = x.IsDedicated
            }).ToListAsync(cancellationToken);
}
