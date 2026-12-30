namespace Silo.Application.Api.Features;

public class DeleteStationByIdHandler(WmsApiContext context) : IRequestHandler<DeleteStationByIdCommand, DeleteStationByIdVm>
{
    public async Task<DeleteStationByIdVm> Handle(DeleteStationByIdCommand request, CancellationToken cancellationToken)
    => new DeleteStationByIdVm
    {
        Result = (await context.Stations
                              .Where(p => p.Id == request.Id)
                              .ExecuteDeleteAsync(cancellationToken)) > 0
    };
}
