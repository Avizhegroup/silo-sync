using System.Linq;
using Newtonsoft.Json;
using Silo.Domains.Entities;

namespace Silo.Application.Api.Features;

public class CreateNewStationHandler(WmsApiContext context, IMapper mapper)
    : IRequestHandler<CreateNewStationCommand, CreateNewStationVm>
{
    public async Task<CreateNewStationVm> Handle(CreateNewStationCommand request, CancellationToken cancellationToken)
    {
        var station = mapper.Map<Silo.Domains.Entities.Station>(request);

        if (request.Id.HasNoValue())
        {
            station.Code = request.Code ?? (await context.Stations.MaxAsync(p => p.Code, cancellationToken) ?? "0") + 1;

            await context.Stations.AddAsync(station, cancellationToken);
        }

        else
        {
            context.Stations.Update(station);
        }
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

        await context.SaveChangesAsync(cancellationToken);

        return new CreateNewStationVm
        {
            Result = station.Id

        };

    }
}
