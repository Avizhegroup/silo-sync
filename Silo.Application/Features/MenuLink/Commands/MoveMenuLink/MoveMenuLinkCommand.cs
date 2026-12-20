namespace Silo.Application.Features;

public enum MenuLinkDropPosition
{
    Before,
    After,
    Over
}

public class MoveMenuLinkCommand : IRequest<bool>
{
    public int Id { get; set; }
    public int DestinationId { get; set; }
    public MenuLinkDropPosition Position { get; set; }
}
