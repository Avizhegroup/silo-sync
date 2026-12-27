namespace Silo.Application.Features;

/// <summary>
/// Constants of the messages Silo sends to TeamYar (see Docs/teamyar-docs.md).
/// </summary>
public static class TeamYarConstants
{
    /// <summary>
    /// Value of Print.InputFileName for the prints created by TeamYar (SaveTag).
    /// Only the serials of these prints are reported back to TeamYar.
    /// </summary>
    public const string PrintSource = "TeamYar";

    /// <summary>Action type code of the exit from the factory (gate exit), used for ExitConfirmed.</summary>
    public const int ExitFromFactoryActionType = 6;

    /// <summary>Code of the dock warehouse. A Locate to it must carry the sales document code.</summary>
    public const string DefaultDockWarehouseCode = "207";

    /// <summary>Maximum rows (data or serials) of one message.</summary>
    public const int MaxRowsPerMessage = 500;

    /// <summary>
    /// The start of the description of the movement action that a TeamYar consumption registers
    /// (the cancel of a consumption request looks for it to know that TeamYar already approved).
    /// </summary>
    public const string ConsumptionMovementDescription = "TeamYar consumption";

    /// <summary>
    /// The consuming production units that TeamYar accepts in the consumptionUnit of a ConsumptionRequest
    /// (cost centers of the Qazvin factory). Each one is the Code of a Warehouse in Silo. TeamYar:Consumption:Units overrides it.
    /// </summary>
    public static readonly string[] DefaultConsumptionUnits = ["10200108", "10200109", "10200110"];

    /// <summary>Maximum messages sent in one STeamYar run.</summary>
    public const int SendBatchSize = 100;
}

/// <summary>
/// The message types (the action field) Silo sends to TeamYar. They are also the Type of the SEC record.
/// </summary>
public static class TeamYarActions
{
    public const string TagRegistered = "TagRegistered";
    public const string Locate = "Locate";
    public const string QcResult = "QcResult";
    public const string ExitConfirmed = "ExitConfirmed";

    /// <summary>An operator scanned tags for production consumption (Silo asks TeamYar for a consumption voucher).</summary>
    public const string ConsumptionRequest = "ConsumptionRequest";

    /// <summary>The operator scanned by mistake, so Silo voids the pending request.</summary>
    public const string ConsumptionCancel = "ConsumptionCancel";

    public static readonly string[] All = [TagRegistered, Locate, QcResult, ExitConfirmed, ConsumptionRequest, ConsumptionCancel];
}

/// <summary>
/// Status of the outgoing TeamYar records in tbl_StructuredExternalConnection.
/// (Incoming TeamYar requests use 0, and -1 when they failed.)
/// </summary>
public static class TeamYarSecStatus
{
    /// <summary>Data from TeamYar is recieved</summary>
    public const int RecievedSec = 0;

    /// <summary>Saved and not accepted by TeamYar yet. A failed send never changes it.</summary>
    public const int Pending = 1;

    /// <summary>TeamYar accepted it (HTTP 200, or 409 because it already had it).</summary>
    public const int Sent = 2;
}
