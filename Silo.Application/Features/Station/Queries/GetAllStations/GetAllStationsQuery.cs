namespace Silo.Application.Features;

public class GetAllStationsQuery : IRequest<GetAllStationsVm>
{
    public string Code { get; set; }
    public string Title { get; set; }
}
