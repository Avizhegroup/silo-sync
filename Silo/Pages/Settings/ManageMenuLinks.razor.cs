using System.Net.Http;

namespace Silo.Pages.Settings;

public partial class ManageMenuLinks
{
    private List<ManageMenuLinkVm> Links { get; set; } = [];
    private List<MenuTreeNode> WebNodes { get; set; } = [];
    private List<ManageMenuLinkVm> AndroidLinks { get; set; } = [];
    private IEnumerable<object> SelectedTreeItems { get; set; } = [];
    private IEnumerable<object> ExpandedItems { get; set; } = [];
    private ManageMenuLinkVm? Selected { get; set; }
    private MenuLinkForm Form { get; set; } = new();
    private int? EditId { get; set; }
    private bool IsEditing { get; set; }
    private bool IsLoading { get; set; } = true;
    private bool SelectedHasChildren => Selected is not null && HasChildren(Selected.Id);
    private int FormLevel => Form.ParentId is int id ? (Links.FirstOrDefault(x => x.Id == id)?.Level ?? 0) + 1 : 1;

    private IEnumerable<MenuTreeNode> ParentOptions
    {
        get
        {
            var excluded = EditId is int id ? DescendantIds(id) : new HashSet<int>();
            if (EditId is int editId)
            {
                excluded.Add(editId);
            }

            var subtreeHeight = EditId is int rootId ? SubtreeHeight(rootId, new HashSet<int>()) : 1;
            return WebNodes.Where(x => !excluded.Contains(x.Id) && x.Link.Level is int level && level + subtreeHeight <= 3);
        }
    }

    [Inject] public RfidConnectApi Api { get; set; }
    [CascadingParameter] public DialogFactory Dialog { get; set; }

    protected override async Task SiloInitializer()
    {
        SiloContext.NavbarFilterClicked = null;
        try
        {
            await LoadAsync();
        }
        catch
        {
            ShowFailure();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task<bool> LoadAsync()
    {
        var response = await Api.SendAsyncObjectByUri<List<ManageMenuLinkVm>>(HttpMethod.Get, "MenuLink/ReadAll", null, new ManageMenuLinkVmContext());
        if (response is null || !response.Successful || response.Value is null)
        {
            ShowFailure(response?.Messages);
            return false;
        }

        var selectedId = Selected?.Id;
        var expandedIds = ExpandedItems.OfType<MenuTreeNode>().Select(x => x.Id).ToHashSet();
        Links = response.Value;
        WebNodes = Links.Where(x => x.Level != 10)
            .OrderBy(x => x.Order ?? 0).ThenBy(x => x.Id)
            .Select(x => new MenuTreeNode(x, HasChildren(x.Id)))
            .ToList();
        AndroidLinks = Links.Where(x => x.Level == 10).OrderBy(x => x.Order ?? 0).ThenBy(x => x.Id).ToList();
        Selected = Links.FirstOrDefault(x => x.Id == selectedId);
        SelectedTreeItems = WebNodes.Where(x => x.Id == selectedId).Cast<object>().ToList();
        ExpandedItems = WebNodes.Where(x => expandedIds.Contains(x.Id)).Cast<object>().ToList();
        return true;
    }

    private bool HasChildren(int id) => Links.Any(x => x.ParentId == id);

    private HashSet<int> DescendantIds(int id)
    {
        HashSet<int> result = [];
        Queue<int> queue = new();
        queue.Enqueue(id);
        while (queue.TryDequeue(out var current))
        {
            foreach (var child in Links.Where(x => x.ParentId == current))
            {
                if (result.Add(child.Id))
                {
                    queue.Enqueue(child.Id);
                }
            }
        }
        return result;
    }

    private int SubtreeHeight(int id, HashSet<int> visited)
    {
        if (!visited.Add(id))
        {
            return 4;
        }
        var heights = Links.Where(x => x.ParentId == id).Select(x => SubtreeHeight(x.Id, visited)).ToList();
        return heights.Count == 0 ? 1 : 1 + heights.Max();
    }

    private void OnTreeItemClick(TreeViewItemClickEventArgs args)
    {
        if (args.Item is MenuTreeNode node)
        {
            Selected = node.Link;
        }
    }

    private void BeginCreate(bool android, int? parentId)
    {
        EditId = null;
        Form = new MenuLinkForm { IsAndroid = android, ParentId = parentId, IsShown = true };
        IsEditing = true;
    }

    private void BeginAddChild()
    {
        if (Selected is not null && Selected.Level is < 3)
        {
            BeginCreate(false, Selected.Id);
        }
    }

    private void BeginEditSelected()
    {
        if (Selected is not null)
        {
            BeginEditLink(Selected);
        }
    }

    private void BeginEditLink(ManageMenuLinkVm link)
    {
        Selected = link;
        EditId = link.Id;
        Form = new MenuLinkForm
        {
            Title = link.Title,
            Url = link.Url,
            IconName = link.IconName,
            ParentId = link.ParentId,
            Order = link.Order,
            IsShown = link.IsShown,
            IsAndroid = link.Level == 10
        };
        IsEditing = true;
    }

    private void OnTypeChanged()
    {
        if (Form.IsAndroid)
        {
            Form.ParentId = null;
        }
    }

    private void CancelEdit() => IsEditing = false;

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Form.Title) || (!Form.IsAndroid && Form.ParentId.HasValue && !ParentOptions.Any(x => x.Id == Form.ParentId)))
        {
            Notification.Show(TextResources.APP_MenuLinks_InvalidForm, "error");
            return;
        }

        IsLoading = true;
        try
        {
            var context = new ManageMenuLinkVmContext();
            var response = EditId is int id
                ? await Api.SendAsyncObjectByUri<ManageMenuLinkVm>(HttpMethod.Put, "MenuLink/Update", new UpdateMenuLinkCommand
                {
                    Id = id, Title = Form.Title, Url = Form.Url, IconName = Form.IconName, ParentId = Form.ParentId,
                    Order = Form.Order, IsShown = Form.IsShown, IsAndroid = Form.IsAndroid
                }, context)
                : await Api.SendAsyncObjectByUri<ManageMenuLinkVm>(HttpMethod.Post, "MenuLink/Create", new CreateMenuLinkCommand
                {
                    Title = Form.Title, Url = Form.Url, IconName = Form.IconName, ParentId = Form.ParentId,
                    Order = Form.Order, IsShown = Form.IsShown, IsAndroid = Form.IsAndroid
                }, context);
            if (response is null || !response.Successful || response.Value is null)
            {
                ShowFailure(response?.Messages);
                return;
            }
            Selected = response.Value;
            IsEditing = false;
            await AfterMutationAsync();
        }
        catch
        {
            ShowFailure();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private Task DeleteSelectedAsync() => Selected is null ? Task.CompletedTask : DeleteAsync(Selected);

    private async Task DeleteAsync(ManageMenuLinkVm link)
    {
        if (HasChildren(link.Id) || !await Dialog.ConfirmAsync(TextResources.APP_StringKeys_Message_Delete, TextResources.APP_StringKeys_Attention))
        {
            return;
        }
        IsLoading = true;
        try
        {
            var response = await Api.SendAsyncObjectByUri<bool>(HttpMethod.Delete, $"MenuLink/Delete?id={link.Id}", null, new ManageMenuLinkVmContext());
            if (response is null || !response.Successful || !response.Value)
            {
                ShowFailure(response?.Messages);
                return;
            }
            if (Selected?.Id == link.Id) Selected = null;
            if (EditId == link.Id) IsEditing = false;
            await AfterMutationAsync();
        }
        catch
        {
            ShowFailure();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task OnDropAsync(TreeViewDropEventArgs args)
    {
        if (IsLoading || IsEditing || args.Item is not MenuTreeNode source || args.DestinationItem is not MenuTreeNode destination ||
            !Enum.TryParse<MenuLinkDropPosition>(args.DropPosition.ToString(), out var position))
        {
            return;
        }
        IsLoading = true;
        try
        {
            var response = await Api.SendAsyncObjectByUri<bool>(HttpMethod.Put, "MenuLink/Move", new MoveMenuLinkCommand
            {
                Id = source.Id, DestinationId = destination.Id, Position = position
            }, new ManageMenuLinkVmContext());
            if (response is null || !response.Successful || !response.Value)
            {
                ShowFailure(response?.Messages);
                return;
            }
            Selected = source.Link;
            await AfterMutationAsync();
        }
        catch
        {
            ShowFailure();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task AfterMutationAsync()
    {
        ClaimManager.ClearMenuLinksCache();
        ClaimManager.ClearQuickAccessCache();
        var refreshed = true;
        try
        {
            await SiloContext.NotifyMenuLinksChangedAsync();
        }
        catch
        {
            refreshed = false;
        }
        try
        {
            if (!await LoadAsync())
            {
                refreshed = false;
            }
        }
        catch
        {
            refreshed = false;
        }
        Notification.Show(refreshed ? TextResources.APP_StringKeys_Alert_Success : TextResources.APP_MenuLinks_RefreshFailed,
            refreshed ? "success" : "error");
    }

    private void ShowFailure(IEnumerable<string>? messages = null)
    {
        var errors = messages?.Where(message => !string.IsNullOrWhiteSpace(message)).ToList();
        if (errors is null || errors.Count == 0)
        {
            Notification.Show(TextResources.APP_MenuLinks_Failure, "error");
            return;
        }

        foreach (var error in errors)
        {
            Notification.Show(error, "error");
        }
    }

    private sealed class MenuLinkForm
    {
        public string? Title { get; set; }
        public string? Url { get; set; }
        public string? IconName { get; set; }
        public int? ParentId { get; set; }
        public int? Order { get; set; }
        public bool IsShown { get; set; }
        public bool IsAndroid { get; set; }
    }

    public sealed class MenuTreeNode(ManageMenuLinkVm link, bool hasChildren)
    {
        public ManageMenuLinkVm Link { get; } = link;
        public int Id => Link.Id;
        public int? ParentId => Link.ParentId;
        public bool HasChildren { get; } = hasChildren;
        public string Text => Link.IsShown ? Link.Title ?? string.Empty : $"{Link.Title} ({TextResources.APP_MenuLinks_Hidden})";
    }
}
