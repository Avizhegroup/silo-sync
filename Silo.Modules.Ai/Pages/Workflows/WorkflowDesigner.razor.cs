using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Silo.Identity.Client;

namespace Silo.Modules.Ai.Pages.Workflows;

public partial class WorkflowDesigner : SiloBasePage
{
    private const string PageUrl = "/ai/workflows";
    private const int NodeWidth = 180;
    private const int NodeHeight = 64;

    private bool IsLoading = true;
    private string savedState = string.Empty;
    private int WorkflowId;
    private string Name = string.Empty;
    private string Input = string.Empty;
    private WorkflowDefinitionDto Definition = new();
    private WorkflowNodeDto? Selected;
    private WorkflowNodeDto? PendingSource;
    private string? PendingBranch;
    private WorkflowNodeDto? Dragged;
    private double lastX;
    private double lastY;
    private List<GetAllAiWorkflowsDto> Workflows = new();
    private List<GetAiWorkflowRunsDto> Runs = new();
    private RunAiWorkflowVm? RunResult;

    private bool IsDirty => savedState != GetState();

    [Inject] public RfidConnectApi Api { get; set; } = default!;
    [Inject] public ILogger<WorkflowDesigner> Logger { get; set; } = default!;

    [CascadingParameter] public DialogFactory Dialog { get; set; } = default!;

    protected override async Task SiloInitializer()
    {
        // Explicit check: the page must stay closed to a user who has no claims at all.
        if (!await ClaimManager.IsUserAdmin()
            && !(await ClaimManager.GetUserClaims()).Any(c => c.Type == ClaimTypes.Authentication && c.Value.Trim() == PageUrl))
        {
            NavigationManager.NavigateTo("/account/deadend", true);

            return;
        }

        ResetDefinition();

        await CallAsync(LoadListAsync);
    }

    private async Task CallAsync(Func<Task> action)
    {
        IsLoading = true;

        StateHasChanged();

        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "AI workflow request failed");

            Notification.Show(TextResources.APP_StringKeys_Alert_Fail, "error");
        }
        finally
        {
            IsLoading = false;

            StateHasChanged();
        }
    }

    private async Task<T> SendAsync<T>(string action, object request, HttpMethod? method = null)
    {
        var response = await Api.SendAsyncObjectByUri<T>(method ?? HttpMethod.Post, $"AiWorkflows/{action}", request);

        return response is { Successful: true, Value: not null }
            ? response.Value
            : throw new InvalidOperationException($"AiWorkflows/{action} failed.");
    }

    private async Task LoadListAsync()
        => Workflows = (await SendAsync<GetAllAiWorkflowsVm>("ReadAll", new GetAllAiWorkflowsQuery())).Workflows;

    private async Task LoadRunsAsync()
        => Runs = (await SendAsync<GetAiWorkflowRunsVm>("ReadRuns", new GetAiWorkflowRunsQuery { WorkflowId = WorkflowId })).Runs;

    private void ResetDefinition()
    {
        WorkflowId = 0;
        Name = string.Empty;
        Definition = new();
        Selected = null;
        PendingSource = null;
        RunResult = null;
        Runs = new();

        var start = CreateNode(WorkflowNodeType.Start, 300, 30);
        var agent = CreateNode(WorkflowNodeType.Agent, 300, 180);
        var output = CreateNode(WorkflowNodeType.Output, 300, 330);

        Connect(start, null, agent.Id);
        Connect(agent, null, output.Id);

        savedState = string.Empty;
    }

    private string GetState() => JsonSerializer.Serialize(new { Name, Definition });

    private async Task OnWorkflowValueChanged(int id)
    {
        if (id == 0)
        {
            return;
        }

        await CallAsync(async () =>
        {
            var workflow = await SendAsync<GetAiWorkflowByIdVm>("ReadById", new GetAiWorkflowByIdQuery { Id = id });

            WorkflowId = workflow.Id;
            Name = workflow.Name;
            Definition = workflow.Definition;
            Selected = null;
            PendingSource = null;
            RunResult = null;
            savedState = GetState();

            await LoadRunsAsync();
        });
    }

    private void OnNameValueChanged(string value) => Name = value;

    private void OnNewClick() => ResetDefinition();

    private async Task OnSaveClick()
    {
        var error = string.IsNullOrWhiteSpace(Name)
            ? TextResources.APP_StringKeys_AiWorkflow_NameRequired
            : WorkflowDefinitionValidator.Validate(Definition);

        if (error is not null)
        {
            Notification.Show(error, "error");

            return;
        }

        await CallAsync(async () =>
        {
            var result = await SendAsync<SaveAiWorkflowVm>("Save",
                new SaveAiWorkflowCommand { Id = WorkflowId, Name = Name, Definition = Definition });

            if (result.Error is not null)
            {
                Notification.Show(result.Error, "error");

                return;
            }

            WorkflowId = result.Id;
            savedState = GetState();

            await LoadListAsync();

            Notification.Show(TextResources.APP_StringKeys_Alert_Success, "success");
        });
    }

    private async Task OnDeleteClick()
    {
        if (!await Dialog.ConfirmAsync(TextResources.APP_StringKeys_Message_Delete, TextResources.APP_StringKeys_Attention,
                okButtonText: TextResources.APP_StringKeys_Approve, cancelButtonText: TextResources.APP_StringKeys_Return))
        {
            return;
        }

        await CallAsync(async () =>
        {
            await SendAsync<DeleteAiWorkflowVm>("Delete", new DeleteAiWorkflowCommand { Id = WorkflowId }, HttpMethod.Delete);

            ResetDefinition();

            await LoadListAsync();
        });
    }

    private async Task OnRunClick()
    {
        if (string.IsNullOrWhiteSpace(Input))
        {
            Notification.Show(TextResources.APP_StringKeys_AiWorkflow_InputRequired, "error");

            return;
        }

        await CallAsync(async () =>
        {
            RunResult = await SendAsync<RunAiWorkflowVm>("Run",
                new RunAiWorkflowCommand { WorkflowId = WorkflowId, Input = Input });

            await LoadRunsAsync();
        });
    }

    private void AddNode(WorkflowNodeType type)
    {
        if (Definition.Nodes.Count >= WorkflowDefinitionValidator.MaxNodes)
        {
            return;
        }

        var offset = Definition.Nodes.Count % 8 * 30;

        Selected = CreateNode(type, 40 + offset, 60 + offset);
    }

    private WorkflowNodeDto CreateNode(WorkflowNodeType type, double x, double y)
    {
        WorkflowNodeDto node = new()
        {
            Id = Guid.NewGuid().ToString("N"),
            Type = type,
            Title = GetTypeName(type),
            X = x,
            Y = y
        };

        Definition.Nodes.Add(node);

        return node;
    }

    private void OnRemoveNodeClick()
    {
        Definition.Edges.RemoveAll(e => e.SourceId == Selected!.Id || e.TargetId == Selected.Id);

        Definition.Nodes.Remove(Selected!);

        Selected = null;
        PendingSource = null;
    }

    private void OnDisconnectClick()
    {
        Definition.Edges.RemoveAll(e => e.SourceId == Selected!.Id);
    }

    private void OnSourceClick(WorkflowNodeDto node, string? branch)
    {
        Selected = node;
        PendingSource = node;
        PendingBranch = branch;
    }

    private void OnTargetClick(WorkflowNodeDto node)
    {
        if (PendingSource is null || PendingSource == node)
        {
            return;
        }

        Connect(PendingSource, PendingBranch, node.Id);

        PendingSource = null;
    }

    private void Connect(WorkflowNodeDto source, string? branch, string? targetId)
    {
        Definition.Edges.RemoveAll(e => e.SourceId == source.Id && (e.Branch == branch || e.TargetId == targetId));

        if (!string.IsNullOrEmpty(targetId))
        {
            Definition.Edges.Add(new() { SourceId = source.Id, TargetId = targetId, Branch = branch });
        }
    }

    private void OnNodePointerDown(PointerEventArgs e, WorkflowNodeDto node)
    {
        Selected = node;
        Dragged = node;
        lastX = e.ClientX;
        lastY = e.ClientY;
    }

    private void OnCanvasPointerMove(PointerEventArgs e)
    {
        if (Dragged is null)
        {
            return;
        }

        Dragged.X = Math.Clamp(Dragged.X + e.ClientX - lastX, 0, 1600 - NodeWidth);
        Dragged.Y = Math.Clamp(Dragged.Y + e.ClientY - lastY, 10, 900 - NodeHeight - 10);
        lastX = e.ClientX;
        lastY = e.ClientY;
    }

    private void OnCanvasPointerUp(PointerEventArgs e) => Dragged = null;

    private static IEnumerable<(string? Branch, int X)> GetOutputPorts(WorkflowNodeDto node)
        => node.Type switch
        {
            WorkflowNodeType.Output => [],
            WorkflowNodeType.Condition =>
            [
                (WorkflowDefinitionValidator.YesBranch, NodeWidth / 4),
                (WorkflowDefinitionValidator.NoBranch, NodeWidth * 3 / 4)
            ],
            _ => [(null, NodeWidth / 2)]
        };

    private IEnumerable<WorkflowNodeDto> GetTargets(WorkflowNodeDto source)
        => Definition.Nodes.Where(n => n != source && n.Type != WorkflowNodeType.Start).ToList();

    private string? GetTargetId(WorkflowNodeDto source, string? branch)
        => Definition.Edges.FirstOrDefault(e => e.SourceId == source.Id && e.Branch == branch)?.TargetId;

    private static string GetTransform(WorkflowNodeDto node)
        => string.Create(CultureInfo.InvariantCulture, $"translate({node.X},{node.Y})");

    private string GetEdgePath(WorkflowEdgeDto edge)
    {
        var source = Definition.Nodes.First(n => n.Id == edge.SourceId);
        var target = Definition.Nodes.First(n => n.Id == edge.TargetId);
        var startX = source.X + GetOutputPorts(source).First(p => p.Branch == edge.Branch).X;
        var startY = source.Y + NodeHeight;
        var endX = target.X + NodeWidth / 2;

        return string.Create(CultureInfo.InvariantCulture,
            $"M {startX} {startY} C {startX} {startY + 60}, {endX} {target.Y - 60}, {endX} {target.Y}");
    }

    private static string GetTypeName(WorkflowNodeType type) => type switch
    {
        WorkflowNodeType.Start => TextResources.APP_StringKeys_AiWorkflow_Start,
        WorkflowNodeType.Agent => TextResources.APP_StringKeys_AiWorkflow_Agent,
        WorkflowNodeType.Condition => TextResources.APP_StringKeys_AiWorkflow_Condition,
        _ => TextResources.APP_StringKeys_AiWorkflow_Output
    };

    private static string? GetBranchName(string? branch) => branch switch
    {
        WorkflowDefinitionValidator.YesBranch => TextResources.APP_StringKeys_AiWorkflow_Yes,
        WorkflowDefinitionValidator.NoBranch => TextResources.APP_StringKeys_AiWorkflow_No,
        _ => null
    };
}
