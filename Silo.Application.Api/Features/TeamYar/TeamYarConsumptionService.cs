using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Silo.Application.Api.Features;

/// <summary>
/// One consumption step: a tag that sits in FromWarehouse is moved to ToWarehouse and gets ProductType.
/// </summary>
internal sealed record ConsumptionRoute(string FromWarehouse, string ToWarehouse, string ProductType);

internal sealed record ConsumptionOutcome(string Serial, bool Consumed, string? Reason);

/// <summary>
/// The consumption (مصرف) of TeamYar serials, shared by SerialConsumption and an approved ConsumptionDecision.
/// A consumption is NOT a status: it registers the movement of the tag between the warehouses (like any movement of Silo:
/// one tbl_MovementActions row, the tbl_TagsMovement rows, and the tag's warehouse) and changes the ProductType of the
/// tag (tbl_Tags) to the product type of the destination, so the tag goes on living as the next product type
/// (raw material -> semi-finished -> final product).
/// The steps are configured in TeamYar:Consumption:Routes, because the schema does not say which product type a warehouse holds.
/// </summary>
internal static class TeamYarConsumptionService
{
    public static List<ConsumptionRoute> LoadRoutes(IConfiguration configuration)
    {
        var routes = configuration.GetSection("TeamYar:Consumption:Routes").GetChildren()
            .Select(c => new ConsumptionRoute((c["FromWarehouse"] ?? string.Empty).Trim()
                , (c["ToWarehouse"] ?? string.Empty).Trim()
                , (c["ProductType"] ?? string.Empty).Trim()))
            .Where(r => r.FromWarehouse.Length > 0 && r.ToWarehouse.Length > 0 && r.ProductType.Length > 0)
            .ToList();

        if (routes.Count == 0)
        {
            throw new InvalidOperationException(
                "The TeamYar consumption routes are not configured. Set 'TeamYar:Consumption:Routes' (FromWarehouse, ToWarehouse, ProductType) in the application settings.");
        }

        return routes;
    }

    /// <summary>
    /// A tag can be consumed only after its registration was announced to TeamYar (the TagRegistered message was accepted).
    /// When TeamYar:Enabled is false nothing is announced at all, so nothing is required.
    /// </summary>
    public static async Task<HashSet<string>> GetAnnouncedSerialsAsync(WmsApiContext context
        , IConfiguration configuration
        , IReadOnlyCollection<string> serials
        , CancellationToken cancellationToken)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;

        if (!(bool.TryParse(configuration["TeamYar:Enabled"], out var enabled) && enabled))
        {
            return serials.ToHashSet(comparer);
        }

        var announced = new HashSet<string>(comparer);

        foreach (var serial in serials)
        {
            var pattern = $"\"productSerial\":\"{serial}\"";

            if (await context.StructuredExternalConnections.AsNoTracking()
                             .AnyAsync(x => x.Type == TeamYarActions.TagRegistered
                                            && x.Status == TeamYarSecStatus.Sent
                                            && x.Data.Contains(pattern), cancellationToken))
            {
                announced.Add(serial);
            }
        }

        return announced;
    }

    /// <summary>
    /// Consumes the serials (they must exist as tags). The caller owns the transaction. The result has one outcome per serial,
    /// in the order of the serials; a serial that can not be consumed is reported with the reason and nothing is written for it.
    /// </summary>
    public static async Task<List<ConsumptionOutcome>> ConsumeAsync(WmsApiContext context
        , IConfiguration configuration
        , IReadOnlyList<string> serials
        , string documentCode
        , DateTime when
        , string? userId
        , CancellationToken cancellationToken)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var routes = LoadRoutes(configuration);

        var warehouseCodes = routes.SelectMany(r => new[] { r.FromWarehouse, r.ToWarehouse }).Distinct(comparer).ToList();
        var warehouses = await context.Warehouses.AsNoTracking()
                                      .Where(w => warehouseCodes.Contains(w.Code!))
                                      .Select(w => new { w.Code, w.OperationalType })
                                      .ToListAsync(cancellationToken);

        var typeCodes = routes.Select(r => r.ProductType).Distinct(comparer).ToList();
        var knownTypes = (await context.ProductTypes.AsNoTracking()
                                       .Where(t => typeCodes.Contains(t.Code))
                                       .Select(t => t.Code)
                                       .ToListAsync(cancellationToken))
                         .ToHashSet(comparer);

        var unknown = warehouseCodes.Where(c => !warehouses.Any(w => string.Equals(w.Code, c, StringComparison.OrdinalIgnoreCase)))
                                    .Select(c => $"warehouse '{c}'")
                                    .Concat(typeCodes.Where(c => !knownTypes.Contains(c)).Select(c => $"product type '{c}'"))
                                    .ToList();

        if (unknown.Count > 0)
        {
            throw new InvalidOperationException($"The TeamYar consumption routes refer to unknown {string.Join(", ", unknown)}.");
        }

        var announced = await GetAnnouncedSerialsAsync(context, configuration, serials, cancellationToken);

        var tags = (await context.Tags.Where(t => serials.Contains(t.ProductSerial)).ToListAsync(cancellationToken))
                   .GroupBy(t => t.ProductSerial, comparer)
                   .ToDictionary(g => g.Key, g => g.First(), comparer);

        var actionTypes = await context.ActionTypes.AsNoTracking().ToListAsync(cancellationToken);

        var outcomes = serials.ToDictionary(s => s, s => new ConsumptionOutcome(s, false, "not processed"), comparer);
        var moves = new List<(Tag Tag, ConsumptionRoute Route)>();

        foreach (var serial in serials)
        {
            if (!tags.TryGetValue(serial, out var tag))
            {
                outcomes[serial] = new(serial, false, "the tag does not exist");
            }
            else if (!announced.Contains(serial))
            {
                outcomes[serial] = new(serial, false, "the registration of the tag was not announced to TeamYar yet");
            }
            else
            {
                var route = routes.FirstOrDefault(r => string.Equals(r.FromWarehouse, tag.TagInDestinationId, StringComparison.OrdinalIgnoreCase));

                if (route is null)
                {
                    outcomes[serial] = new(serial, false, $"no consumption route starts at warehouse '{tag.TagInDestinationId}'");
                }
                else
                {
                    moves.Add((tag, route));
                }
            }
        }

        var persianDate = PersianCalendarTools.GregorianToPersian(when);
        var time = when.ToString("HH:mm");
        var nextActionId = (await context.MovementActions.MaxAsync(a => (int?)a.MovementActionId, cancellationToken) ?? 0) + 1;

        foreach (var group in moves.GroupBy(m => m.Route))
        {
            var route = group.Key;
            var fromOperational = warehouses.First(w => string.Equals(w.Code, route.FromWarehouse, StringComparison.OrdinalIgnoreCase)).OperationalType;
            var toOperational = warehouses.First(w => string.Equals(w.Code, route.ToWarehouse, StringComparison.OrdinalIgnoreCase)).OperationalType;
            var actionType = ResolveActionType(actionTypes, fromOperational, toOperational);

            if (actionType is null)
            {
                foreach (var (tag, _) in group)
                {
                    outcomes[tag.ProductSerial] = new(tag.ProductSerial, false
                        , $"no action type is defined for a movement from warehouse '{route.FromWarehouse}' to '{route.ToWarehouse}'");
                }

                continue;
            }

            var actionId = nextActionId++;
            var groupSerials = group.Select(m => m.Tag.ProductSerial).ToList();

            context.MovementActions.Add(new MovementAction
            {
                MovementActionId = actionId,
                MovementActionTp = actionType.Code,
                MovementActionStore = route.FromWarehouse,
                MovementActionUserId = userId,
                MovementActionDate = persianDate,
                MovementActionTime = time,
                MovementActionDateTime = when,
                MovementActionCountTags = groupSerials.Count,
                MovementActionDestinationId = route.ToWarehouse,
                MovementActionData = "{}",
                MovementActionUHFLogId = string.Empty,
                MovementActionUHFLogGate = string.Empty,
                MovementActionDesc = $"{TeamYarConstants.ConsumptionMovementDescription} {documentCode}",
                MovementActionDocumentId = documentCode
            });

            // The open movement of each tag is closed, and a new one is opened in the destination (like SSaveMovementAction2 does).
            var open = await context.TagsMovements
                                    .Where(m => groupSerials.Contains(m.ProductSerial!) && m.RTagsMovementSt == 1 && m.HTagsMovementSt == 0)
                                    .ToListAsync(cancellationToken);

            foreach (var row in open)
            {
                row.HMovementActionId = actionId;
                row.HTagsMovementDate = persianDate;
                row.HTagsMovementTime = time;
                row.HTagsMovementDateTime = when;
                row.HTagsMovementSt = 1;
            }

            foreach (var (tag, _) in group)
            {
                context.TagsMovements.Add(new TagsMovement
                {
                    TagEpc = tag.TagEpc,
                    ProductCode = tag.ProductCode,
                    ProductSerial = tag.ProductSerial,
                    ProductCount = tag.ProductCount,
                    RMovementActionId = actionId,
                    RTagsMovementDate = persianDate,
                    RTagsMovementTime = time,
                    RTagsMovementDateTime = when,
                    RTagsMovementSt = 1,
                    HTagsMovementSt = 0,
                    RMovementActionType = actionType.Code,
                    RMovementActionDocumentId = documentCode,
                    RMovementActionUHFLogId = string.Empty,
                    RMovementActionDestinationId = route.ToWarehouse
                });

                // The ProductType change is the point of a consumption: the tag becomes the product type of the destination.
                tag.ProductType = route.ProductType;
                tag.TagInDestinationId = route.ToWarehouse;
                tag.TagInActionId = actionId;
                tag.LastModifierUser = userId;

                if (toOperational.HasValue)
                {
                    tag.TagStatus = toOperational.Value.ToString();
                }

                if (actionType.ChangeTagLocation == 1)
                {
                    tag.TagZone = string.Empty;
                }

                outcomes[tag.ProductSerial] = new(tag.ProductSerial, true, null);
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        return serials.Select(s => outcomes[s]).ToList();
    }

    /// <summary>
    /// The action type of a movement: the first type whose From and To lists contain the operational types of the warehouses
    /// (the rule of WmsBusiness.GetActionType).
    /// </summary>
    private static ActionType? ResolveActionType(IReadOnlyList<ActionType> types, int? fromOperational, int? toOperational)
    {
        if (fromOperational is null || toOperational is null)
        {
            return null;
        }

        static string[] Split(string? list) => (list ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return types.FirstOrDefault(t => t.Code.HasValue
                                         && Split(t.From).Contains(fromOperational.Value.ToString())
                                         && Split(t.To).Contains(toOperational.Value.ToString()));
    }

    public static void LogFailures(ILogger logger, string source, IEnumerable<ConsumptionOutcome> outcomes)
    {
        foreach (var failed in outcomes.Where(o => !o.Consumed))
        {
            logger.LogWarning("TeamYar {Source}: serial {Serial} was not consumed: {Reason}", source, failed.Serial, failed.Reason);
        }
    }
}
