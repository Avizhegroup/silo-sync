using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Silo.Api.Attributes;
using Silo.Base.Controllers.Base;

namespace Silo.Api.Controllers.v2;

[PageAccess("/ai/workflows")]
public class AiWorkflowsController(ILogger<AiWorkflowsController> logger
    , IMediator mediator) : SiloBaseControllerVersion2(logger)
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool IsAdmin => User.FindAll(ClaimTypes.Role)
        .Any(r => r.Value.Equals("admin", StringComparison.OrdinalIgnoreCase));

    [HttpPost("[action]")]
    public async Task<IActionResult> Save([FromBody] SaveAiWorkflowCommand request, CancellationToken cancellationToken)
    {
        request.UserId = UserId;
        request.IsAdmin = IsAdmin;

        return Ok(new ApiResponse<SaveAiWorkflowVm>()
        {
            Successful = true,
            Value = await mediator.Send(request, cancellationToken)
        });
    }

    [HttpDelete("[action]")]
    public async Task<IActionResult> Delete([FromBody] DeleteAiWorkflowCommand request, CancellationToken cancellationToken)
    {
        request.UserId = UserId;
        request.IsAdmin = IsAdmin;

        return Ok(new ApiResponse<DeleteAiWorkflowVm>()
        {
            Successful = true,
            Value = await mediator.Send(request, cancellationToken)
        });
    }

    [HttpPost("[action]")]
    public async Task<IActionResult> Run([FromBody] RunAiWorkflowCommand request, CancellationToken cancellationToken)
    {
        request.UserId = UserId;
        request.IsAdmin = IsAdmin;

        return Ok(new ApiResponse<RunAiWorkflowVm>()
        {
            Successful = true,
            Value = await mediator.Send(request, cancellationToken)
        });
    }

    [HttpPost("[action]")]
    public async Task<IActionResult> ReadAll([FromBody] GetAllAiWorkflowsQuery request, CancellationToken cancellationToken)
    {
        request.UserId = UserId;
        request.IsAdmin = IsAdmin;

        return Ok(new ApiResponse<GetAllAiWorkflowsVm>()
        {
            Successful = true,
            Value = await mediator.Send(request, cancellationToken)
        });
    }

    [HttpPost("[action]")]
    public async Task<IActionResult> ReadById([FromBody] GetAiWorkflowByIdQuery request, CancellationToken cancellationToken)
    {
        request.UserId = UserId;
        request.IsAdmin = IsAdmin;

        return Ok(new ApiResponse<GetAiWorkflowByIdVm>()
        {
            Successful = true,
            Value = await mediator.Send(request, cancellationToken)
        });
    }

    [HttpPost("[action]")]
    public async Task<IActionResult> ReadRuns([FromBody] GetAiWorkflowRunsQuery request, CancellationToken cancellationToken)
    {
        request.UserId = UserId;
        request.IsAdmin = IsAdmin;

        return Ok(new ApiResponse<GetAiWorkflowRunsVm>()
        {
            Successful = true,
            Value = await mediator.Send(request, cancellationToken)
        });
    }
}
