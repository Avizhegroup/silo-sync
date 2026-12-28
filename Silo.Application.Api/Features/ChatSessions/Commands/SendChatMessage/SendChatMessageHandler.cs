using System.Net;
using System.Text.Json;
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

        var result = await siloAiClient.SendAsync(state.ConversationId, request.Message, request.Mode, cancellationToken);

        // The AI API answers 404 when the stored conversation id is unknown to the calling account
        // (deleted, or started by another API key / customer / workspace). The local transcript is
        // kept, so continue the same session on a fresh remote conversation instead of failing forever.
        if (result?.StatusCode == HttpStatusCode.NotFound && state.ConversationId.HasValue)
        {
            logger.LogWarning(
                "Silo AI conversation {ConversationId} was not found for user {UserId}, sessionId {SessionId}; starting a new one",
                state.ConversationId, request.UserId, request.SessionId);

            state.ConversationId = null;

            result = await siloAiClient.SendAsync(null, request.Message, request.Mode, cancellationToken);
        }

        if (result is null)
        {
            logger.LogWarning("Silo AI request failed for user {UserId}, sessionId {SessionId}", request.UserId, request.SessionId);

            return new SendChatMessageVm
            {
                ResponseText = FallbackErrorMessage,
                SessionId = request.SessionId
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

        // SiloAiClient reports any non-success response as a result carrying only StatusCode (no
        // conversation id, no text). Treating that like a normal answer used to overwrite the saved
        // conversation id with Guid.Empty and store an empty reply, which broke the conversation
        // for every following message. A failed turn must leave the stored session untouched.
        if (result.StatusCode is not null)
        {
            logger.LogWarning(
                "Silo AI returned {StatusCode} ({ErrorMessage}) for user {UserId}, sessionId {SessionId}",
                (int)result.StatusCode, result.ErrorMessage, request.UserId, request.SessionId);

            return new SendChatMessageVm
            {
                ResponseText = FallbackErrorMessage,
                SessionId = request.SessionId
            };
        }


        var conversationId = result.ConversationId;
        var priceUsage = result.Price?.Toman ?? result.PriceUsage;

        var tokenUsage = result.TokenUsage ?? new ChatTokenUsageDto();

        var hasChart = AiCommandTools.TryExtractChartBlock(
            result.ResponseText ?? string.Empty,
            out var cleanResponseText,
            out var chartType,
            out var chartQuery);

        var sqlCommands = new List<string>();
        var searchCommands = new List<string>();

        cleanResponseText = AiCommandTools.StripSqlBlocks(
            cleanResponseText,
            sqlCommands);

        cleanResponseText = AiCommandTools.StripSearchBlocks(
            cleanResponseText,
            searchCommands);

        AiReportCommandType? reportType = hasChart ? chartType : null;

        var searchResults = new List<List<object>>();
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

        if (searchCommands.Count > 0)
        {
            var finalAnswerGenerated = false;

            try
            {
                var data = DataTableTools.DataTableToObjects(
                    dataAccess.SqlDataAdapter(searchCommands[0]));

                searchResults.Add(data);

                var databaseResultsJson = JsonSerializer.Serialize(data);

                try
                {
                    var finalResult = await siloAiClient.SendFinalAnswerAsync(
                        conversationId,
                        request.Message,
                        databaseResultsJson,
                        request.Mode,
                        cancellationToken);

                    if (finalResult is not null &&
                        finalResult.StatusCode is null or HttpStatusCode.OK &&
                        finalResult.ResponseText.HasValue())
                    {
                        var finalSqlCommands = new List<string>();
                        var finalSearchCommands = new List<string>();
                        var finalConfigCommands = new List<string>();

                        var finalText = AiCommandTools.StripSqlBlocks(
                            finalResult.ResponseText,
                            finalSqlCommands);

                        finalText = AiCommandTools.StripSearchBlocks(
                            finalText,
                            finalSearchCommands);

                        if (finalText.HasValue())
                        {
                            cleanResponseText = finalText;

                            if (finalResult.ConversationId != Guid.Empty)
                                conversationId = finalResult.ConversationId;

                            finalAnswerGenerated = true;
                        }

                        if (finalResult.PriceUsage.HasValue)
                        {
                            priceUsage = (priceUsage ?? 0m)
                                + finalResult.PriceUsage.Value;
                        }

                        if (finalResult.TokenUsage is not null)
                        {
                            tokenUsage.InputTokenCount +=
                                finalResult.TokenUsage.InputTokenCount;

                            tokenUsage.OutputTokenCount +=
                                finalResult.TokenUsage.OutputTokenCount;

                            tokenUsage.CachedInputTokenCount +=
                                finalResult.TokenUsage.CachedInputTokenCount;

                            tokenUsage.TotalTokenCount +=
                                finalResult.TokenUsage.TotalTokenCount;
                        }
                    }
                    else
                    {
                        logger.LogWarning(
                            "Silo AI final-answer generation returned no usable response for user {UserId}",
                            request.UserId);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(
                        ex,
                        "Silo AI final-answer generation failed after Search execution for user {UserId}",
                        request.UserId);
                }

                if (data.Count == 0 && !finalAnswerGenerated)
                {
                    cleanResponseText = cleanResponseText.HasNoValue()
                        ? "نتیجه‌ای برای جستجو پیدا نشد."
                        : $"{cleanResponseText}\n\nنتیجه‌ای برای جستجو پیدا نشد.";
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to execute Search command for user {UserId}",
                    request.UserId);

                cleanResponseText = cleanResponseText.HasNoValue()
                    ? "اجرای جستجو با خطا مواجه شد."
                    : $"{cleanResponseText}\n\nاجرای جستجو با خطا مواجه شد.";
            }
        }

        state.ConversationId = conversationId;

        state.Messages.Add(new ChatMessageDto
        {
            Text = request.Message,
            IsUser = true,
            Datetime = DateTime.Now
        });

        state.Messages.Add(new ChatMessageDto
        {
            Text = cleanResponseText,
            IsUser = false,
            Datetime = DateTime.Now
        });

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
                    usage = JsonSerializer.Deserialize<ChatTokenUsageDto>(
                                existingSession.TokenUsage)
                            ?? new ChatTokenUsageDto();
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
            ReportType = reportType,
            SearchCommandsResults = searchResults
        };
    }
}
