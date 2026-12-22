using MediatR;
using Microsoft.AspNetCore.Mvc;
using Silo.Base.Controllers.Base;

namespace Silo.Api.Controllers.v2;

public class StationController(ILogger<StationController> logger
    , IMediator mediator) : SiloBaseControllerVersion2(logger)
{
    [HttpPost("[action]")]
    public async Task<IActionResult> Create(CreateNewStationCommand command)
    => Ok(new ApiResponse()
    {
        Successful = true,
        Value = await mediator.Send<CreateNewStationVm>(command)
    });

    [HttpDelete("[action]")]
    public async Task<IActionResult> Delete(DeleteStationByIdCommand command)
    => Ok(new ApiResponse()
    {
        Successful = true,
        Value = await mediator.Send<DeleteStationByIdVm>(command)
    });

    [HttpPut("[action]")]
    public async Task<IActionResult> Update(UpdateStationByIdCommand command)
    => Ok(new ApiResponse()
    {
        Successful = true,
        Value = await mediator.Send<UpdateStationByIdVm>(command)
    });

    [HttpGet("[action]")]
    public async Task<IActionResult> ReadAll()
     => Ok(new ApiResponse<GetAllStationsVm>()
     {
         Successful = true,
         Value = await mediator.Send<GetAllStationsVm>(new GetAllStationsQuery())
     });

    [HttpGet("[action]")]
    public async Task<IActionResult> CheckCode(GetStationByCodeQuery command)
         => Ok(new ApiResponse()
         {
             Successful = true,
             Value = await mediator.Send<GetStationByCodeVm>(command)
         });

}
