namespace Silo.Application.Api.Features;

public class GetAllStationHandler(WmsApiContext context
    , IMapper mapper) : IRequestHandler<GetAllStationsQuery, GetAllStationsVm>
{
    public async Task<GetAllStationsVm> Handle(GetAllStationsQuery request
        , CancellationToken cancellationToken)

    {
        var List = mapper.Map<List<GetAllStationsDto>>(context.Stations);
        return new GetAllStationsVm()
        {
            List = List
        };

    }
}
