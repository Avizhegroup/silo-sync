namespace Silo.Application.Features;

public class DeleteMenuLinkCommand : IRequest<bool>
{
    public int Id { get; set; }
}
