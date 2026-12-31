using Silo.Shared.Tools;

namespace Silo.Application.Features;

public class ChatMessageDto
{
    public string Text { get; set; }
    public bool IsUser { get; set; }
    public DateTime Datetime { get; set; }
    public List<List<object>> SqlCommandsResults { get; set; } = new();
    public int QueryId { get; set; }
    public AiReportCommandType? ReportType { get; set; }
    public List<string> Attachments { get; set; } = new();
    public List<List<object>>? SearchCommandsResults { get; set; }
}
