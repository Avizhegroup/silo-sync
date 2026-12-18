using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Silo.Application.Shared.Contracts;

namespace Silo.Application.Api.Features;

/// <summary>
/// TeamYar's decision about a consumption request (Docs/teamyar-scenario-brief.md, section 4).
/// Approved: the approved serials are consumed exactly like SerialConsumption does (the movement between the warehouses and
/// the ProductType change). The result is true when every approved serial was consumed.
/// Rejected: nothing changes in the tags; the decision and its reason stay in the TeamYar request record.
/// </summary>
public class ConsumptionDecisionHandler(WmsApiContext context
    , IHttpContextAccessor httpContextAccessor
    , IConfiguration configuration
    , ILogger<ConsumptionDecisionHandler> logger)
    : IRequestHandler<ConsumptionDecisionCommand, ConsumptionDecisionVm>, ITeamYarSecHandler
{
    private const string Approved = "approved";
    private const string Rejected = "rejected";

    public async Task<ConsumptionDecisionVm> Handle(ConsumptionDecisionCommand request, CancellationToken cancellationToken)
    {
        var status = TeamYarHelper.Clean(request.Status).ToLowerInvariant();
        var serials = TeamYarHelper.NormalizeSerials(request.Serials);
        var errors = new List<string>();

        if (status is not (Approved or Rejected)) errors.Add("Status must be 'approved' or 'rejected'.");

        if (!string.IsNullOrWhiteSpace(request.Date) && !TeamYarHelper.TryParsePersianDate(request.Date, out _))
        {
            errors.Add($"Date '{request.Date}' is not a valid Persian date (yyyy/MM/dd).");
        }

        if (status == Approved)
        {
            if (string.IsNullOrWhiteSpace(request.DocumentCode)) errors.Add("DocumentCode is required for an approved decision.");
            if (serials.Count == 0) errors.Add("Serials must contain the approved serials.");
        }

        if (errors.Count > 0)
        {
            throw TeamYarHelper.Validation(errors);
        }

        if (status == Rejected)
        {
            logger.LogInformation("TeamYar rejected a consumption request. CommandUniqueId: {CommandUniqueId}, reason: {Reason}"
                , request.CommandUniqueId, request.Reason);

            return new() { Result = true };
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

            TeamYarConsumptionService.LogFailures(logger, "ConsumptionDecision", outcomes);

            return new() { Result = outcomes.All(o => o.Consumed) };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogError(ex, "TeamYar ConsumptionDecision failed. CommandUniqueId: {CommandUniqueId}", request.CommandUniqueId);
            throw;
        }
    }
}
