namespace Silo.Application.Features;

public class CreateMenuLinkCommand : IRequest<ManageMenuLinkVm>
{
    public string? Title { get; set; }
    public string? Url { get; set; }
    public string? IconName { get; set; }
    public int? ParentId { get; set; }
    public int? Order { get; set; }
    public bool IsShown { get; set; }
    public bool IsAndroid { get; set; }
}
