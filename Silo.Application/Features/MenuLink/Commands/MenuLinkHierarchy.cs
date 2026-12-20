using Silo.Domains.Entities.Api;

namespace Silo.Application.Features;

public class MenuLinkValidationException(string message) : Exception(message)
{
}

public class MenuLinkNotFoundException() : Exception(MenuLinkMessages.NotFound)
{
}

internal static class MenuLinkHierarchy
{
    private static string Invalid => MenuLinkMessages.Invalid;

    internal static void ValidateMetadata(string? title, string? url, string? iconName)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new MenuLinkValidationException(MenuLinkMessages.Required);
        }

        if (title.Length > 256 || url?.Length > 256 || iconName?.Length > 256)
        {
            throw new MenuLinkValidationException(MenuLinkMessages.TooLong);
        }
    }

    internal static MenuLink Require(List<MenuLink> links, int id)
        => links.FirstOrDefault(x => x.Id == id) ?? throw new MenuLinkNotFoundException();

    internal static void ValidateAndroid(MenuLink link)
    {
        if (link.Level != 10 || link.ParentId != null)
        {
            throw new MenuLinkValidationException(Invalid);
        }
    }

    // Validate the existing ancestry rather than inferring the app type or depth from input.
    internal static int WebLevel(List<MenuLink> links, MenuLink link)
    {
        var seen = new HashSet<int>();
        var current = link;
        var depth = 0;
        while (true)
        {
            if (!seen.Add(current.Id) || current.Level is null or < 1 or > 3 || current.Level != link.Level - depth)
            {
                throw new MenuLinkValidationException(Invalid);
            }
            depth++;
            if (current.ParentId is null)
            {
                break;
            }
            current = links.FirstOrDefault(x => x.Id == current.ParentId)
                ?? throw new MenuLinkValidationException(Invalid);
        }

        if (depth > 3 || link.Level != depth)
        {
            throw new MenuLinkValidationException(Invalid);
        }
        return depth;
    }

    internal static void Reparent(List<MenuLink> links, MenuLink node, int? parentId)
    {
        WebLevel(links, node);
        var parentLevel = 0;
        if (parentId.HasValue)
        {
            var parent = links.FirstOrDefault(x => x.Id == parentId.Value)
                ?? throw new MenuLinkValidationException(Invalid);
            parentLevel = WebLevel(links, parent);
        }

        var subtree = new List<(MenuLink Node, int Depth)>();
        var pending = new Queue<(MenuLink Node, int Depth)>();
        var seen = new HashSet<int>();
        pending.Enqueue((node, 1));
        while (pending.Count > 0)
        {
            var item = pending.Dequeue();
            if (!seen.Add(item.Node.Id) || item.Node.Level is null or < 1 or > 3 || item.Node.Level != node.Level + item.Depth - 1 || item.Node.Id == parentId || parentLevel + item.Depth > 3)
            {
                throw new MenuLinkValidationException(Invalid);
            }
            subtree.Add(item);
            foreach (var child in links.Where(x => x.ParentId == item.Node.Id))
            {
                pending.Enqueue((child, item.Depth + 1));
            }
        }

        node.ParentId = parentId;
        foreach (var item in subtree)
        {
            item.Node.Level = parentLevel + item.Depth;
        }
    }

    internal static void Move(List<MenuLink> links, MoveMenuLinkCommand request)
    {
        if (!Enum.IsDefined(request.Position))
        {
            throw new MenuLinkValidationException(Invalid);
        }
        var node = Require(links, request.Id);
        var destination = Require(links, request.DestinationId);
        WebLevel(links, destination);
        if (node.Id == destination.Id)
        {
            throw new MenuLinkValidationException(Invalid);
        }

        var oldParentId = node.ParentId;
        var newParentId = request.Position == MenuLinkDropPosition.Over ? destination.Id : destination.ParentId;
        var newSiblings = Siblings(links, newParentId, node.Id);
        var destinationIndex = newSiblings.FindIndex(x => x.Id == destination.Id);
        if (request.Position != MenuLinkDropPosition.Over && destinationIndex < 0)
        {
            throw new MenuLinkValidationException(Invalid);
        }
        var index = request.Position == MenuLinkDropPosition.Over
            ? newSiblings.Count
            : destinationIndex + (request.Position == MenuLinkDropPosition.After ? 1 : 0);
        Reparent(links, node, newParentId);
        newSiblings.Insert(index, node);
        Normalize(newSiblings);
        if (oldParentId != newParentId)
        {
            Normalize(Siblings(links, oldParentId, node.Id));
        }
    }

    internal static List<MenuLink> Siblings(List<MenuLink> links, int? parentId, int exceptId)
        => links.Where(x => x.ParentId == parentId && x.Id != exceptId && x.Level != 10)
            .OrderBy(x => x.Order ?? 0).ThenBy(x => x.Id).ToList();

    internal static void Normalize(List<MenuLink> siblings)
    {
        for (var i = 0; i < siblings.Count; i++)
        {
            siblings[i].Order = i + 1;
        }
    }
}
