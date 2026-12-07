using System.Net;
using Microsoft.Extensions.Logging;
using Silo.Application.Contracts;
using Silo.Shared.Tools;

namespace Silo.Application.Api.Features;

public class SendChatMessageHandler(
    WmsApiContext context,
    ISiloAiClient siloAiClient,
    IDataAccess dataAccess,
    ILogger<SendChatMessageHandler> logger)
    : IRequestHandler<SendChatMessageCommand, SendChatMessageVm>
{
    private const string FallbackErrorMessage = ".متأسفانه در حال حاضر امکان پاسخگویی وجود ندارد. لطفاً کمی بعد دوباره تلاش کنید.";

    public async Task<SendChatMessageVm> Handle(SendChatMessageCommand request, CancellationToken cancellationToken)
    {
        Silo.Domains.Entities.ChatSessions? existingSession = null;
        var state = new ChatSessionStateDto();

        if (request.SessionId != 0)
        {
            existingSession = await context.ChatSessions
                .FirstOrDefaultAsync(s => s.SessionId == request.SessionId && s.UserId == request.UserId, cancellationToken);

            if (existingSession?.SessionData.HasValue() == true)
            {
                try
                {
                    state = JsonSerializer.Deserialize<ChatSessionStateDto>(existingSession.SessionData) ?? state;
                }
                catch (JsonException)
                {
                    state = new ChatSessionStateDto();
                }
            }
        }

        var files = request.Files?.Where(f => f is not null && f.Length > 0).ToList() ?? [];

        var hasFiles = files.Count > 0;

        var result = hasFiles
            ? await siloAiClient.SendWithFilesAsync(state.ConversationId, request.Message, request.Mode, files, cancellationToken)
            : await siloAiClient.SendAsync(state.ConversationId, request.Message, request.Mode, cancellationToken);

        if (result is null)
        {
            logger.LogWarning("Silo AI request failed for user {UserId}, sessionId {SessionId}", request.UserId, request.SessionId);

            return new SendChatMessageVm
            {
                ResponseText = FallbackErrorMessage,
                SessionId = request.SessionId,
                StatusCode = hasFiles ? 500 : null
            };
        }

        if (result.StatusCode == HttpStatusCode.PaymentRequired)
        {
            return new SendChatMessageVm
            {
                StatusCode = 402,
                SessionId = request.SessionId
            };
        }

        // The AI API explains why it refused an attachment (too big, unsupported type, model cannot read images...).
        // Show that reason to the user; the page keeps the attachments so they can be fixed and sent again.
        if (hasFiles && result.StatusCode == HttpStatusCode.BadRequest && result.ErrorMessage.HasValue())
        {
            return new SendChatMessageVm
            {
                ResponseText = result.ErrorMessage,
                SessionId = request.SessionId,
                StatusCode = 400
            };
        }

        // SiloAiClient reports any non-success response as a result carrying only StatusCode (no
        // conversation id, no text). Treating that like a normal answer used to overwrite the saved
        // conversation id with Guid.Empty and store an empty reply, which broke the conversation
        // for every following message. A failed turn must leave the stored session untouched.
        if (result.StatusCode is not null)
        {
            logger.LogWarning(
                "Silo AI returned {StatusCode} for user {UserId}, sessionId {SessionId}",
                (int)result.StatusCode, request.UserId, request.SessionId);

            return new SendChatMessageVm
            {
                ResponseText = FallbackErrorMessage,
                SessionId = request.SessionId,
                StatusCode = hasFiles ? 500 : null
            };
        }

        var priceUsage = result.Price?.Toman ?? result.PriceUsage;

        var hasChart = AiCommandTools.TryExtractChartBlock(
            result.ResponseText ?? string.Empty,
            out var cleanResponseText,
            out var chartType,
            out var chartQuery);

        var sqlCommands = new List<string>();

        cleanResponseText = AiCommandTools.StripSqlBlocks(cleanResponseText, sqlCommands);

        var configCommands = new List<string>();

        cleanResponseText = AiCommandTools.StripConfigBlocks(
            cleanResponseText,
            configCommands);

        AiReportCommandType? reportType = hasChart ? chartType : null;

        var sqlResults = new List<List<object>>();

        if (hasChart)
        {
            try
            {
                var data = DataTableTools.DataTableToObjects(
                    dataAccess.SqlDataAdapter(chartQuery));

                sqlResults.Add(data);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to execute chart SQL command from AI response for user {UserId}",
                    request.UserId);
            }
        }

        else if (sqlCommands.Count > 0)
        {
            try
            {
                var data = DataTableTools.DataTableToObjects(
                    dataAccess.SqlDataAdapter(sqlCommands[0]));

                sqlResults.Add(data);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to execute SQL command from AI response for user {UserId}",
                    request.UserId);
            }
        }

        if (configCommands.Count > 0)
        {
            logger.LogInformation(
                "Received {ConfigCommandCount} CONFIG command(s) from AI for user {UserId}",
                configCommands.Count,
                request.UserId);
        }

        state.ConversationId = result.ConversationId;

        state.Messages.Add(new ChatMessageDto
        {
            Text = request.Message,
            IsUser = true,
            Datetime = DateTime.Now,
            Attachments = files.Select(f => f.FileName).ToList()
        });

        state.Messages.Add(new ChatMessageDto { 
            Text = cleanResponseText,
            IsUser = false,
            Datetime = DateTime.Now});

        var updatedJson = JsonSerializer.Serialize(state);

        int sessionId = request.SessionId;

        if (existingSession is null)
        {
            var chatSession = new Silo.Domains.Entities.ChatSessions
            {
                UserId = request.UserId,
                SessionData = updatedJson,
                TokenUsage = JsonSerializer.Serialize(result.TokenUsage ?? new ChatTokenUsageDto()),
                PriceUsage = priceUsage,
                Mode = (int)request.Mode,
                CreatedDate = DateTime.Now,
                LastUpdated = DateTime.Now
            };

            context.ChatSessions.Add(chatSession);

            await context.SaveChangesAsync(cancellationToken);

            sessionId = chatSession.SessionId;
        }
        else
        {
            existingSession.SessionData = updatedJson;

            if (result.TokenUsage is not null)
            {
                ChatTokenUsageDto usage;

                if (existingSession.TokenUsage.HasNoValue())
                {
                    usage = new ChatTokenUsageDto();
                }
                else
                {
                    usage = JsonSerializer.Deserialize<ChatTokenUsageDto>(existingSession.TokenUsage) ?? new ChatTokenUsageDto();
                }

                usage.InputTokenCount += result.TokenUsage.InputTokenCount;
                usage.OutputTokenCount += result.TokenUsage.OutputTokenCount;
                usage.CachedInputTokenCount += result.TokenUsage.CachedInputTokenCount;
                usage.TotalTokenCount += result.TokenUsage.TotalTokenCount;

                existingSession.TokenUsage = JsonSerializer.Serialize(usage);
            }

            existingSession.PriceUsage += priceUsage;

            existingSession.LastUpdated = DateTime.Now;

            await context.SaveChangesAsync(cancellationToken);
        }

        AiGeneratedQueries? aiQuery = null;

        if (sqlCommands.Count > 0)
        {
            aiQuery = new AiGeneratedQueries
            {
                UserId = request.UserId,
                SessionId = sessionId,
                QueryText = sqlCommands[0],
                CreatedDate = DateTime.Now
            };

            context.AiGeneratedQueries.Add(aiQuery);

            await context.SaveChangesAsync(cancellationToken);
        }

        return new SendChatMessageVm
        {
            ResponseText = cleanResponseText,
            SessionId = sessionId,
            SqlCommandsResults = sqlResults,
            QueryId = aiQuery?.Id,
            ReportType = reportType
        };
    }
}
