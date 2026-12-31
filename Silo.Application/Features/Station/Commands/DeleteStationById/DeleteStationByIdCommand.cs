namespace Silo.Application.Features;

public class DeleteStationByIdCommand : IRequest<DeleteStationByIdVm>
{
    public int Id { get; set; }

}
