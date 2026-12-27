namespace Silo.Application.Features;

/// <summary>
/// ConsumptionRequest: an operator scanned tags on the production floor, so TeamYar should draft a consumption voucher
/// (Docs/teamyar-scenario-brief.md, section 4). TeamYar answers later with ConsumptionDecision.
/// The operator chooses the production process (the consuming unit) on the handheld; its code is the consumptionUnit.
/// TeamYar puts the same code on the voucher as the consuming unit and as the requesting unit, so there is no requestingUnit field.
/// </summary>
public class TeamYarConsumptionRequestMessage : TeamYarMessage
{
    public TeamYarConsumptionRequestMessage() : base(TeamYarActions.ConsumptionRequest)
    {
    }

    public List<string> Serials { get; set; } = new();

    public string? Location { get; set; }

    public string? RequestedBy { get; set; }

    /// <summary>
    /// Required. The code of the consuming production unit, which is the Code of a Warehouse in Silo. It must be one of
    /// 10200108 (small cutting), 10200109 (large cutting) or 10200110 (coating); TeamYar answers 400 for any other value.
    /// </summary>
    public string ConsumptionUnit { get; set; } = string.Empty;
}

/// <summary>
/// ConsumptionCancel: the operator scanned by mistake, so the pending request is voided before TeamYar approves it.
/// </summary>
public class TeamYarConsumptionCancelMessage : TeamYarMessage
{
    public TeamYarConsumptionCancelMessage() : base(TeamYarActions.ConsumptionCancel)
    {
    }

    /// <summary>The commandUniqueId of the ConsumptionRequest that is voided.</summary>
    public string OriginalCommandUniqueId { get; set; } = string.Empty;
}
