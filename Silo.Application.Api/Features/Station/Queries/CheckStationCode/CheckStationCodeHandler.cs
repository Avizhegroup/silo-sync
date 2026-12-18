namespace Silo.Application.Api.Features;

public class CheckStationCodeHandler(WmsApiContext context
    , IMapper mapper) : IRequestHandler<GetStationByCodeQuery, GetStationByCodeVm>
{
    public async Task<GetStationByCodeVm> Handle(GetStationByCodeQuery request, CancellationToken cancellationToken)
        => new()
        {
            Result = (await context.Stations.AnyAsync(p => p.Code == request.Code))

        };
}
