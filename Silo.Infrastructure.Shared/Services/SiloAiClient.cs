using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Silo.Application;

namespace Silo.Infrastructure.Shared;

/// <summary>Client that calls POST /api/rag/chat/send (and /send-with-files for attachments) on the Silo AI API using a named HttpClient ("SiloAiClient").</summary>
public class SiloAiClient : ISiloAiClient
{
    public const string HttpClientName = "SiloAiClient";
    private const string SendEndpoint = "api/rag/chat/send";
    private const string SendWithFilesEndpoint = "api/rag/chat/send-with-files";
    private const string NewSessionEndpoint = "api/rag/chat/new-session";

    private readonly HttpClient _httpClient;
    private readonly RagAiOptions _options;
    private readonly ILogger<SiloAiClient> _logger;

    public SiloAiClient(IHttpClientFactory httpClientFactory, IOptions<RagAiOptions> options, ILogger<SiloAiClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientName);
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Guid?> StartNewSessionAsync(RagDocType docType, CancellationToken cancellationToken)
    {
        RagNewSessionRequest request = new()
        {
            DocType = docType,
            UseRag = _options.UseRag
        };

        var response = await _httpClient.PostAsJsonAsync(NewSessionEndpoint, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Silo AI new-session request failed with status code {StatusCode}",
                (int)response.StatusCode);

            return null;
        }

        var result = await response.Content.ReadFromJsonAsync<RagChatResponse>(cancellationToken: cancellationToken);

        return result is null || result.ConversationId == Guid.Empty ? null : result.ConversationId;
    }

    public async Task<RagChatResponse?> SendAsync(Guid? conversationId, string message, RagDocType docType, CancellationToken cancellationToken)
    {
        RagChatRequest request = new()
        {
            ConversationId = conversationId,
            Message = message,
            TopK = _options.TopK,
            IsMainChat = true,
            DocType = docType,
            Key = _options.Key,
            UseRag = true
        };

        var response = await _httpClient.PostAsJsonAsync(SendEndpoint, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Silo AI request failed with status code {StatusCode}",
                (int)response.StatusCode);

            return new()
            {
                StatusCode = response.StatusCode,
                ErrorMessage = await ReadErrorMessageAsync(response, cancellationToken)
            };
        }

        return await response.Content.ReadFromJsonAsync<RagChatResponse>(cancellationToken: cancellationToken);
    }

    public async Task<RagChatResponse?> SendWithFilesAsync(Guid? conversationId, string message, string databaseResultsJson, RagDocType docType, IReadOnlyList<IFormFile> files, CancellationToken cancellationToken)
    {
        using MultipartFormDataContent content = new();

        content.Add(new StringContent(message), "message");

        if (conversationId.HasValue)
        {
            content.Add(new StringContent(conversationId.Value.ToString()), "conversationId");
        }

        content.Add(new StringContent(_options.TopK.ToString(CultureInfo.InvariantCulture)), "topK");
        content.Add(new StringContent("true"), "isMainChat");
        content.Add(new StringContent(((int)docType).ToString(CultureInfo.InvariantCulture)), "docType");
        content.Add(new StringContent(_options.UseRag ? "true" : "false"), "useRag");

        if (!string.IsNullOrWhiteSpace(_options.Key))
        {
            content.Add(new StringContent(_options.Key), "key");
        }

        foreach (var file in files)
        {
            StreamContent fileContent = new(file.OpenReadStream());

            if (!string.IsNullOrWhiteSpace(file.ContentType))
            {
                fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
            }

            content.Add(fileContent, "files", file.FileName);
        }

        var response = await _httpClient.PostAsync(SendWithFilesEndpoint, content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Silo AI send-with-files request failed with status code {StatusCode}",
                (int)response.StatusCode);

            return new()
            {
                StatusCode = response.StatusCode,
                ErrorMessage = await ReadErrorMessageAsync(response, cancellationToken)
            };
        }

        return await response.Content.ReadFromJsonAsync<RagChatResponse>(cancellationToken: cancellationToken);
    }

    private static async Task<string?> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ApiErrorBody>(cancellationToken: cancellationToken);

            return body?.Message;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private sealed class ApiErrorBody
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }


    public async Task<RagChatResponse?> SendFinalAnswerAsync(
        Guid? conversationId,
        string originalQuestion,
        string databaseResultsJson,
        RagDocType docType,
        CancellationToken cancellationToken)
    {
        RagChatRequest request = new()
        {
            ConversationId = conversationId,
            Message = originalQuestion,
            TopK = _options.TopK,
            IsMainChat = true,
            DocType = docType,
            Key = _options.Key,
            IsFinalAnswer = true,
            DatabaseResultsJson = databaseResultsJson
        };

        using var response = await _httpClient.PostAsJsonAsync(SendEndpoint,request,cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "SiloAI final-answer request failed. " +
                "StatusCode={StatusCode}, ConversationId={ConversationId}, " +
                "ResponseBody={ResponseBody}",
                (int)response.StatusCode,
                conversationId,
                responseBody);

            return new RagChatResponse
            {
                StatusCode = response.StatusCode
            };
        }

        var result = System.Text.Json.JsonSerializer.Deserialize<RagChatResponse>(
            responseBody,
            new System.Text.Json.JsonSerializerOptions(
                System.Text.Json.JsonSerializerDefaults.Web));

        return result;
    }

}
