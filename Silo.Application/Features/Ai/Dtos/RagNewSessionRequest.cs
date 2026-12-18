using System.Text.Json.Serialization;

namespace Silo.Application;

/// <summary>Request body for POST /api/rag/chat/new-session.</summary>
public class RagNewSessionRequest
{
    [JsonPropertyName("docType")]
    public RagDocType DocType { get; set; } = RagDocType.GeneralChat;

    [JsonPropertyName("useRag")]
    public bool UseRag { get; set; } = true;
}
