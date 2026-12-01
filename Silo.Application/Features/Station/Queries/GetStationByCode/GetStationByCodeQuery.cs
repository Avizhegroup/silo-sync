using Silo.Application.Features;

public class GetStationByCodeQuery : IRequest<GetStationByCodeVm>
{
    public string Code { get; set; }

}
