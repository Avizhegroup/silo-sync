using System.Text.Json.Serialization;
using Silo.Domains.Entities.Api;

namespace Silo.Application.Features;

public class ManageMenuLinkVm
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public string? Url { get; set; }
    public string? IconName { get; set; }
    public int? ParentId { get; set; }
    public int? Level { get; set; }
    public int? Order { get; set; }
    public bool IsShown { get; set; }
    public bool? IsDedicated { get; set; }

    internal static ManageMenuLinkVm FromEntity(MenuLink link) => new()
    {
        Id = link.Id,
        Title = link.Title,
        Url = link.Url,
        IconName = link.IconName,
        ParentId = link.ParentId,
        Level = link.Level,
        Order = link.Order,
        IsShown = link.IsShown,
        IsDedicated = link.IsDedicated
    };
}

[JsonSerializable(typeof(ApiResponse<List<ManageMenuLinkVm>>))]
[JsonSerializable(typeof(ApiResponse<ManageMenuLinkVm>))]
[JsonSerializable(typeof(ApiResponse<bool>))]
public partial class ManageMenuLinkVmContext : JsonSerializerContext
{
}
