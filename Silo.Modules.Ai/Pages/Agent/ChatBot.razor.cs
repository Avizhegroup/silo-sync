using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using AutoMapper;
using Markdig;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Silo.Identity.Client;

namespace Silo.Modules.Ai.Pages.Agent;

public partial class ChatBot : SiloBasePage
{
    private List<ChatMessageDto> chatMessages = new();
    private string currentMessage = string.Empty;
    private bool IsLoading = true;
    private bool IsSending = false;
    private bool IsInitialLoading = true;
    private string UserId = string.Empty;
    private ElementReference chatMessagesElement;
    private readonly Markdig.MarkdownPipeline markdownPipeline;
    private bool ShowModeSelectionDialog = false;
    private RagDocType selectedMode = RagDocType.GeneralChat;
    private bool isSidebarExpanded = false;
    private List<ChatHistoryDto> chatHistories = new();
    private int currentChatId = 0;
    private RagDocType? ActiveMode;

    // Attachment rules of POST /api/rag/chat/send-with-files (see Docs/RAG-Chat-Guide.md, section 5.1).
    private const int MaxAttachmentCount = 5;
    private const long MaxAttachmentBytes = 10L * 1024 * 1024;
    private const long MaxTotalAttachmentBytes = 25L * 1024 * 1024;

    private static readonly List<string> AllowedAttachmentExtensions =
    [
        ".png", ".jpg", ".jpeg", ".webp",
        ".pdf",
        ".txt", ".md", ".csv", ".json", ".xml", ".yaml", ".yml", ".log"
    ];

    private List<PendingAttachment> pendingAttachments = new();
    private Guid fileSelectKey = Guid.NewGuid();

    [Parameter] public int? Mode { get; set; }

    [Inject] public IJSRuntime JSRuntime { get; set; }
    [Inject] public RfidConnectApi Api { get; set; }
    [Inject] public IMapper Mapper { get; set; }
    [Inject] public ILogger<ChatBot> Logger { get; set; }
    [Inject] public IExcelExport ExcelExporter { get; set; }
    [Inject] public NavigationManager NavigationManager { get; set; }


    [CascadingParameter] public DialogFactory Dialog { get; set; }


    public ChatBot()
    {
        markdownPipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();
    }

    protected override async Task SiloInitializer()
    {
        if (Mode is null)
        {
            ShowModeSelectionDialog = true;

            IsLoading = false;

            IsInitialLoading = false;

            StateHasChanged();
            return;
        }

        if (!Enum.IsDefined(typeof(RagDocType), Mode.Value) || Mode.Value > 1)
        {
            ShowModeSelectionDialog = true;

            IsLoading = false;

            IsInitialLoading = false;

            StateHasChanged();
            return;
        }

        var selectedRouteMode = (RagDocType)Mode.Value;

        selectedMode = selectedRouteMode;

        await InitializeChatWithMode(selectedRouteMode);
    }

    private async Task<bool> LoadUserChatHistoriesFromDb()
    {
        chatHistories = new List<ChatHistoryDto>();

        UserId = (await AuthState.GetAuthenticationStateAsync()).User.GetUserId();

        var response = await Api.SendAsyncObjectByUri<GetChatHistoriesVm>(
            HttpMethod.Post,
            $"ChatSessions/GetChatHistories",
              new GetChatHistoriesQuery
              {
                  UserId = UserId,
                  Mode = ActiveMode!.Value
              }
        );

        if (response.Value?.Histories is null || response.Value.Histories.Count == 0)
        {
            return false;
        }

        chatHistories = response.Value.Histories;

        return true;
    }


    private async Task InitializeChatWithMode(RagDocType mode)
    {
        ActiveMode = mode;

        ShowModeSelectionDialog = false;

        await LoadUserChatHistoriesFromDb();

        currentChatId = 0;

        chatMessages = new List<ChatMessageDto>
        {
            new()
            {
                Text = "به دستیار هوشمند سیلو خوش آمدید. چطور میتوانم کمکتان کنم؟",
                IsUser = false,
                Datetime = DateTime.Now
            }
        };

        chatHistories.Insert(0, new ChatHistoryDto
        {
            Id = 0,
            Title = "گفتگوی جدید",
            Messages = new List<ChatMessageDto>(chatMessages),
            CreatedDate = DateTime.Now,
            LastUpdated = DateTime.Now
        });

        IsLoading = false;

        IsInitialLoading = false;

        StateHasChanged();
    }

    private async Task OnModeSelected()
    {
        await InitializeChatWithMode(selectedMode);
    }

    private string GetModeFriendlyName(RagDocType mode)
    {
        return mode switch
        {
            RagDocType.Report => "گزارش‌گیری",
            RagDocType.GeneralChat => "گفتگوی عمومی"
        };
    }

    private string GetModeIcon(RagDocType mode)
    {
        return mode switch
        {
            RagDocType.Report => MaterialIconsHelper.InsertChart2,
            RagDocType.GeneralChat => MaterialIconsHelper.SmartToy,
            _ => MaterialIconsHelper.Info
        };
    }

    private void ToggleSidebar()
    {
        isSidebarExpanded = !isSidebarExpanded;
        StateHasChanged();
    }

    private void LoadChatHistory(ChatHistoryDto history)
    {
        currentChatId = history.Id;

        chatMessages = (history.Messages);

        ClearPendingAttachments();

        StateHasChanged();
    }

    private async Task StartNewChat()
    {
        if (chatMessages.Count > 1)
        {
            await LoadUserChatHistoriesFromDb();
        }

        currentChatId = 0;

        ClearPendingAttachments();

        var result = await Api.SendAsyncObjectByUri<NewChatSessionVm>(
            HttpMethod.Post,
            "ChatSessions/NewSession",
            new NewChatSessionCommand
            {
                UserId = UserId,
                Mode = ActiveMode!.Value
            }
        );

        if (result?.Value?.SessionId > 0)
        {
            currentChatId = result.Value.SessionId;
        }

        chatMessages = new List<ChatMessageDto>
        {
            new()
            {
                Text = "به دستیار هوشمند سیلو خوش آمدید. چطور میتوانم کمکتان کنم؟",
                IsUser = false,
                Datetime = DateTime.Now
            }
        };

        chatHistories.Insert(0, new ChatHistoryDto
        {
            Id = 0,
            Title = "گفتگوی جدید",
            Messages = new List<ChatMessageDto>(chatMessages),
            CreatedDate = DateTime.Now,
            LastUpdated = DateTime.Now
        });

        StateHasChanged();
    }


    private void SaveCurrentChatToHistory()
    {
        if (chatMessages.Count <= 1)
        {
            return;
        }

        var firstUserMessage = chatMessages.FirstOrDefault(m => m.IsUser);

        if (firstUserMessage is null)
        {
            return;
        }

        if (currentChatId != 0)
        {
            var existingHistory = chatHistories.FirstOrDefault(h => h.Id == currentChatId);

            if (existingHistory is not null)
            {
                existingHistory.Messages =(chatMessages);

                existingHistory.LastUpdated = DateTime.Now;
            }
        }
    }

    private async Task HandleKeyPress(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && !e.ShiftKey)
        {
            await OnSendClick();
        }
    }

    private void UpdateTemporaryChatTitle()
    {
        if (currentChatId == 0 && chatHistories.Any() && chatHistories.First().Id == 0)
        {
            var tempHistory = chatHistories.First();

            var firstUserMessage = chatMessages.FirstOrDefault(m => m.IsUser);

            if (firstUserMessage is not null)
            {
                var title = firstUserMessage.Text.Length > 50
                    ? firstUserMessage.Text.Substring(0, 50) + "..."
                    : firstUserMessage.Text;

                tempHistory.Title = title;

                tempHistory.LastUpdated = DateTime.Now;

                StateHasChanged();
            }
        }
    }

    private async Task OnSendClick()
    {
        if (currentMessage.HasNoValue() || IsLoading || IsSending)
        {
            return;
        }

        IsSending = true;

        var userMessage = currentMessage.Trim();

        currentMessage = string.Empty;

        var attachmentsToSend = pendingAttachments.ToList();

        chatMessages.Add(new()
        {
            Text = userMessage,
            IsUser = true,
            Datetime = DateTime.Now,
            Attachments = attachmentsToSend.Select(a => a.Name).ToList()
        });

        UpdateTemporaryChatTitle();

        IsLoading = true;

        StateHasChanged();

        await ScrollToBottom();

        try
        {
            SendChatMessageVm? sendValue;

            if (attachmentsToSend.Count > 0)
            {
                sendValue = await SendMessageWithFilesAsync(userMessage, attachmentsToSend);
            }
            else
            {
                var sendResult = await Api.SendAsyncObjectByUri<SendChatMessageVm>(
                    HttpMethod.Post,
                    "ChatSessions/SendMessage",
                    new SendChatMessageCommand
                    {
                        UserId = UserId,
                        SessionId = currentChatId,
                        Message = userMessage,
                        Mode = ActiveMode.Value
                    }
                   );

                sendValue = sendResult?.Value;
            }

            if (sendValue?.StatusCode == 402)
            {
                await Dialog.AlertAsync(
                    "اعتبار استفاده از دستیار هوشمند شما به پایان رسیده است.",
                    "هشدار"
                );

                return;
            }

            ChatMessageDto response = new()
            {
                Text = sendValue?.ResponseText ?? string.Empty,
                IsUser = false,
                Datetime = DateTime.Now,
                QueryId = sendValue?.QueryId ?? 0,
                ReportType = sendValue?.ReportType

            };

            if (currentChatId == 0 && sendValue?.SessionId > 0)
            {
                currentChatId = sendValue.SessionId;
            }

            if (sendValue?.SqlCommandsResults is { Count: > 0 })
            {
                response.SqlCommandsResults = sendValue.SqlCommandsResults;
            }

            chatMessages.Add(response);

            // The attachments were consumed only when the AI answered. When the request failed they stay
            // attached (the answer above explains why) so the user can fix the problem and send again.
            if (attachmentsToSend.Count > 0 && sendValue is { StatusCode: null })
            {
                ClearPendingAttachments();
            }

            SaveCurrentChatToHistory();

            if (chatHistories.Any(h => h.Id == 0))
            {
                chatHistories.RemoveAll(h => h.Id == 0);

                await LoadUserChatHistoriesFromDb();

                StateHasChanged();
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error processing chat message for user {UserId}, sessionId {SessionId}", UserId, currentChatId);

            chatMessages.Add(new()
            {
                Text = "متأسفانه در پردازش درخواست شما خطایی رخ داده است. لطفاً دوباره تلاش کنید.",
                IsUser = false,
                Datetime = DateTime.Now
            });
        }

        finally
        {
            IsSending = false;

            IsLoading = false;

            StateHasChanged();

            await ScrollToBottom();
        }
    }

    private async Task OnAttachmentsSelect(FileSelectEventArgs e)
    {
        List<string> problems = new();

        foreach (var file in e.Files)
        {
            if (pendingAttachments.Count >= MaxAttachmentCount)
            {
                problems.Add($"حداکثر {MaxAttachmentCount} فایل در هر پیام مجاز است.");

                break;
            }

            var extension = Path.GetExtension(file.Name).ToLowerInvariant();

            if (!AllowedAttachmentExtensions.Contains(extension))
            {
                problems.Add($"نوع فایل «{file.Name}» پشتیبانی نمی‌شود.");

                continue;
            }

            if (file.Size == 0 || file.Stream is null)
            {
                problems.Add($"فایل «{file.Name}» خالی است.");

                continue;
            }

            if (file.Size > MaxAttachmentBytes)
            {
                problems.Add($"حجم فایل «{file.Name}» بیشتر از {MaxAttachmentBytes / 1024 / 1024} مگابایت است.");

                continue;
            }

            if (pendingAttachments.Sum(a => a.Size) + file.Size > MaxTotalAttachmentBytes)
            {
                problems.Add($"مجموع حجم فایل‌ها نباید بیشتر از {MaxTotalAttachmentBytes / 1024 / 1024} مگابایت باشد.");

                continue;
            }

            await using var memoryStream = new MemoryStream();

            await file.Stream.CopyToAsync(memoryStream);

            pendingAttachments.Add(new PendingAttachment(
                file.Name,
                GetAttachmentContentType(extension),
                memoryStream.ToArray()));
        }

        // Recreate the file selector so it does not keep the files that were already taken.
        fileSelectKey = Guid.NewGuid();

        if (problems.Count > 0)
        {
            await Dialog.AlertAsync(string.Join(Environment.NewLine, problems), "هشدار");
        }

        StateHasChanged();
    }

    private void OnRemoveAttachmentClick(PendingAttachment attachment)
    {
        pendingAttachments.Remove(attachment);

        StateHasChanged();
    }

    private void ClearPendingAttachments()
    {
        pendingAttachments = new List<PendingAttachment>();

        fileSelectKey = Guid.NewGuid();
    }

    private async Task<SendChatMessageVm?> SendMessageWithFilesAsync(string message, List<PendingAttachment> attachments)
    {
        using var content = new MultipartFormDataContent();

        content.Add(new StringContent(UserId ?? string.Empty), "UserId");
        content.Add(new StringContent(currentChatId.ToString(CultureInfo.InvariantCulture)), "SessionId");
        content.Add(new StringContent(message), "Message");
        content.Add(new StringContent(((int)ActiveMode!.Value).ToString(CultureInfo.InvariantCulture)), "Mode");

        foreach (var attachment in attachments)
        {
            var fileContent = new ByteArrayContent(attachment.Data);

            fileContent.Headers.ContentType = new MediaTypeHeaderValue(attachment.ContentType);

            content.Add(fileContent, "Files", attachment.Name);
        }

        var result = await Api.PostMultipartContentAsync<SendChatMessageVm>("ChatSessions/SendMessageWithFiles", content);

        return result?.Value;
    }

    private static string GetAttachmentContentType(string extension)
    {
        return extension switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            ".json" => "application/json",
            ".xml" => "application/xml",
            ".csv" => "text/csv",
            _ => "text/plain"
        };
    }

    private static string GetAttachmentIcon(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".png" or ".jpg" or ".jpeg" or ".webp" => MaterialIconsHelper.Image,
            ".pdf" => MaterialIconsHelper.PictureAsPdf,
            _ => MaterialIconsHelper.Description
        };
    }

    private static string FormatFileSize(long bytes)
    {
        return bytes >= 1024 * 1024
            ? $"{bytes / 1024d / 1024d:0.#} MB"
            : $"{Math.Max(1, bytes / 1024)} KB";
    }

    private async Task ScrollToBottom()
    {
        try
        {
            await Task.Delay(100);

            await JSRuntime.InvokeVoidAsync("scrollToBottom", chatMessagesElement);
        }
        catch
        {
        }
    }

    private string ConvertMarkdownToHtml(string markdown)
    {
        if (markdown.HasNoValue())
        {
            return string.Empty;
        }

        return Markdown.ToHtml(markdown, markdownPipeline);
    }

    private async Task CopyMessageToClipboard(string text)
    {
        try
        {
            await JSRuntime.InvokeVoidAsync("copyToClipboard", text);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Failed to copy message to clipboard");
        }
    }

    private async Task DeleteHistory(ChatHistoryDto history)
    {
        var resultDialog = await Dialog.ConfirmAsync(
            TextResources.APP_StringKeys_Message_Delete,
            TextResources.APP_StringKeys_Attention,
            okButtonText: TextResources.APP_StringKeys_Approve,
            cancelButtonText: TextResources.APP_StringKeys_Return
        );

        if (!resultDialog)
        {
            return;
        }

        DeleteChatSessionsCommand cmd = new()
        {
            SessionId = history.Id,
            UserId = UserId
        };

        var res = (await Api.SendAsyncObjectByUri<DeleteChatSessionsVm>(
            HttpMethod.Delete,
            "ChatSessions/Delete",
            cmd
        ))?.Value?.Result;

        chatHistories.RemoveAll(h => h.Id == history.Id);

        currentChatId = 0;

        ClearPendingAttachments();

        chatMessages = new()
        {
            new()
            {
                Text = "به دستیار هوشمند سیلو خوش آمدید. چطور میتوانم کمکتان کنم؟",
                IsUser = false,
                Datetime = DateTime.Now
            }
        };

        StateHasChanged();
    }

    private sealed record PendingAttachment(string Name, string ContentType, byte[] Data)
    {
        public long Size => Data.LongLength;
    }
}
