namespace Silo.Application.Features;

/// <summary>
/// QcResult: result of the QC form of a serial (1 accepted, 2 rejected).
/// </summary>
public class TeamYarQcResultMessage : TeamYarMessage
{
    public TeamYarQcResultMessage() : base(TeamYarActions.QcResult)
    {
    }

    public List<TeamYarQcResultItem> Data { get; set; } = new();
}

public class TeamYarQcResultItem
{
    public string ProductSerial { get; set; } = string.Empty;

    /// <summary>1 accepted, 2 rejected.</summary>
    public int Result { get; set; }

    public string? Inspector { get; set; }

    public List<TeamYarQcAnswer>? Answers { get; set; }
}

public class TeamYarQcAnswer
{
    public string Title { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}
