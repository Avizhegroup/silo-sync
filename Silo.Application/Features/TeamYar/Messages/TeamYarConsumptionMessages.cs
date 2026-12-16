namespace Silo.Application.Features;

/// <summary>
/// ConsumptionRequest: an operator scanned tags on the production floor, so TeamYar should draft a consumption voucher
/// (Docs/teamyar-scenario-brief.md, section 4). TeamYar answers later with ConsumptionDecision.
/// </summary>
public class TeamYarConsumptionRequestMessage : TeamYarMessage
{
    public TeamYarConsumptionRequestMessage() : base(TeamYarActions.ConsumptionRequest)
    {
    }

    public List<string> Serials { get; set; } = new();

    public string? Location { get; set; }

    public string? RequestedBy { get; set; }

    public string? ConsumptionUnit { get; set; }

    public string? RequestingUnit { get; set; }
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
