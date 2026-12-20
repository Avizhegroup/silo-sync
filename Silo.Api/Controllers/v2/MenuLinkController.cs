using MediatR;
using Microsoft.AspNetCore.Mvc;
using Silo.Application.Dto;
using Silo.Base.Controllers.Base;

namespace Silo.Api.Controllers.v2;

public class MenuLinkController(ILogger<MenuLinkController> logger, IMediator mediator) : SiloBaseControllerVersion2(logger)
{
    [HttpGet("[action]")]
    public async Task<IActionResult> ReadAll(CancellationToken cancellationToken)
        => await Execute(() => mediator.Send(new GetManageMenuLinksQuery(), cancellationToken));

    [HttpPost("[action]")]
    public async Task<IActionResult> Create(CreateMenuLinkCommand command, CancellationToken cancellationToken)
        => await Execute(() => mediator.Send(command, cancellationToken));

    [HttpPut("[action]")]
    public async Task<IActionResult> Update(UpdateMenuLinkCommand command, CancellationToken cancellationToken)
        => await Execute(() => mediator.Send(command, cancellationToken));

    [HttpDelete("[action]")]
    public async Task<IActionResult> Delete([FromQuery] int id, CancellationToken cancellationToken)
        => await Execute(() => mediator.Send(new DeleteMenuLinkCommand { Id = id }, cancellationToken));

    [HttpPut("[action]")]
    public async Task<IActionResult> Move(MoveMenuLinkCommand command, CancellationToken cancellationToken)
        => await Execute(() => mediator.Send(command, cancellationToken));

    private async Task<IActionResult> Execute<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(new ApiResponse<T> { Successful = true, Value = await action() });
        }
        catch (MenuLinkValidationException ex)
        {
            return BadRequest(new { successful = false, messages = new[] { ex.Message } });
        }
        catch (MenuLinkNotFoundException ex)
        {
            return NotFound(new { successful = false, messages = new[] { ex.Message } });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Menu link request failed");
            return StatusCode(500, new { successful = false, messages = new[] { MenuLinkMessages.Error } });
        }
    }
}
