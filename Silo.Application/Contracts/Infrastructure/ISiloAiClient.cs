using Microsoft.AspNetCore.Http;

namespace Silo.Application;

/// <summary>Client for the Silo AI RAG chat API.</summary>
public interface ISiloAiClient
{
    /// <summary>Starts a brand-new RAG conversation and returns the resulting conversation id, or null on failure.</summary>
    Task<Guid?> StartNewSessionAsync(RagDocType docType, CancellationToken cancellationToken);

    /// <summary>
    /// Sends a message to the Silo AI RAG chat endpoint and returns the answer and updated conversation id.
    /// <paramref name="docType"/> overrides the configured default document type for this call, when provided.
    /// </summary>
    Task<RagChatResponse?> SendAsync(Guid? conversationId, string message, RagDocType docType, CancellationToken cancellationToken);

    /// <summary>
    /// Sends a message together with file attachments to POST /api/rag/chat/send-with-files.
    /// On a rejected request the result carries only <see cref="RagChatResponse.StatusCode"/> and, when the API explains it, <see cref="RagChatResponse.ErrorMessage"/>.
    /// </summary>
    Task<RagChatResponse?> SendWithFilesAsync(Guid? conversationId, string message, string databaseResultsJson, RagDocType docType, IReadOnlyList<IFormFile> files, CancellationToken cancellationToken);

    Task<RagChatResponse?> SendFinalAnswerAsync(Guid? conversationId, string originalQuestion, string databaseResultsJson, RagDocType docType, CancellationToken cancellationToken);
}
