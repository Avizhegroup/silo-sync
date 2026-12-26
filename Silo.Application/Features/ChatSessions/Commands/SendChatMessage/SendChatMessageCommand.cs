using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace Silo.Application.Features;

public class SendChatMessageCommand : IRequest<SendChatMessageVm>
{
    public string UserId { get; set; }
    public int SessionId { get; set; }
    public string Message { get; set; }
    public RagDocType Mode { get; set; }

    /// <summary>Optional attachments; only filled by the multipart endpoint SendMessageWithFiles.</summary>
    [JsonIgnore]
    public List<IFormFile> Files { get; set; } = new();
}
