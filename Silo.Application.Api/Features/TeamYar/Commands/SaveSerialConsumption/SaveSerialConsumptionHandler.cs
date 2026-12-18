using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Silo.Application.Shared.Contracts;

namespace Silo.Application.Api.Features;

/// <summary>
/// Consumes serials (مصرف): registers the movement of each tag between the warehouses and changes the ProductType of the tag
/// to the product type of the destination (see TeamYarConsumptionService). The result tells, serial by serial, whether it was consumed.
/// A serial is not consumed when its registration was not announced to TeamYar yet, or when no consumption route starts at its warehouse.
/// The document code and the date are also kept in the TeamYar request record (StructuredExternalConnection).
/// </summary>
public class SaveSerialConsumptionHandler(WmsApiContext context
    , IHttpContextAccessor httpContextAccessor
    , IConfiguration configuration
    , ILogger<SaveSerialConsumptionHandler> logger)
    : IRequestHandler<SaveSerialConsumptionCommand, SaveSerialConsumptionVm>, ITeamYarSecHandler
{
    public async Task<SaveSerialConsumptionVm> Handle(SaveSerialConsumptionCommand request, CancellationToken cancellationToken)
    {
        var serials = TeamYarHelper.NormalizeSerials(request.Serials);
        var errors = new List<string>();

        if (serials.Count == 0) errors.Add("Serials must contain at least one serial.");
        if (string.IsNullOrWhiteSpace(request.DocumentCode)) errors.Add("DocumentCode is required.");

        if (!string.IsNullOrWhiteSpace(request.Date) && !TeamYarHelper.TryParsePersianDate(request.Date, out _))
        {
            errors.Add($"Date '{request.Date}' is not a valid Persian date (yyyy/MM/dd).");
        }

        if (errors.Count > 0)
        {
            throw TeamYarHelper.Validation(errors);
        }

        var found = await TeamYarHelper.GetTagSerialsAsync(context, serials, cancellationToken);
        var missing = serials.Where(s => !found.Contains(s)).ToList();

        if (missing.Count > 0)
        {
            throw TeamYarHelper.NotFound($"Serial(s) not found or revoked: {TeamYarHelper.Quote(missing)}.");
        }

        var userId = TeamYarHelper.CurrentUserId(httpContextAccessor);
        var when = TeamYarHelper.TryParsePersianDate(request.Date, out var date) ? date.Date + DateTime.Now.TimeOfDay : DateTime.Now;

        using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var outcomes = await TeamYarConsumptionService.ConsumeAsync(context, configuration, serials
                , TeamYarHelper.Clean(request.DocumentCode), when, userId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            TeamYarConsumptionService.LogFailures(logger, "SerialConsumption", outcomes);

            return new()
            {
                Result = outcomes.Select(o => new SaveSerialConsumptionDto
                {
                    ProductSerial = o.Serial,
                    ConsumptionResult = o.Consumed
                }).ToList()
            };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogError(ex, "TeamYar SerialConsumption failed. CommandUniqueId: {CommandUniqueId}", request.CommandUniqueId);
            throw;
        }
    }
}
