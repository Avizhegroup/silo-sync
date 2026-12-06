namespace Silo.Application.Features;

/// <summary>
/// Common fields of all messages Silo sends to TeamYar.
/// </summary>
public abstract class TeamYarMessage
{
    protected TeamYarMessage(string action)
    {
        Action = action;
    }

    public string Action { get; set; }

    /// <summary>Unique id of the message (GUID). A retry sends the same value.</summary>
    public string CommandUniqueId { get; set; } = string.Empty;

    /// <summary>Persian date and time of the event, like 1405/08/24 14:30:05.</summary>
    public string EventTime { get; set; } = string.Empty;

    public string? UserName { get; set; }

    public string? DeviceCode { get; set; }
}
