using Newtonsoft.Json;
using Silo.Domains.Entities;

namespace Silo.Application.Api.Features;

public class UpdateStationByIdHandler(WmsApiContext context, IMapper mapper)
    : IRequestHandler<UpdateStationByIdCommand, UpdateStationByIdVm>
{
    public async Task<UpdateStationByIdVm> Handle(UpdateStationByIdCommand request, CancellationToken cancellationToken)
    {
        var station = (await context.Stations
                             .FirstOrDefaultAsync(p => p.Id == request.Id));
        station.Code = request.Code;
        station.Name = request.Name;
        station.Readers = request.Readers;
        station.Desc = request.Desc;
        station.Settings = request.Settings;
        station.From = request.From;
        station.To = request.To;
        station.ActionType = request.ActionType;
        station.MacAddress = request.MacAddress;
        station.Type = request.Type.HasValue ? (int)request.Type.Value : null;
        station.StationStatus = request.StationStatus.HasValue ? (int)request.StationStatus.Value : null;

        context.Stations.Update(station);

        return new()
        {
            Result = await context.SaveChangesAsync(cancellationToken) > 0

        };
    }
}
