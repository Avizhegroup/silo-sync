using AutoMapper;
using Newtonsoft.Json;
using Silo.Application;
using Silo.Application.Shared.Features;
using Silo.Shared.Components;

namespace Silo.Modules.Product.Pages;
public partial class AddActionType
{
    public bool IsLoading = true;
    public string UserId;
    public string MessageText;
    public bool IsAllActionControlsChoosen = false;
    public CreateNewActionTypeCommand Request = new();
    public List<GetAllActionTypesDto> ActionTypes ;
    public List<GetAllDocumentStatusVm> DocumentStatuses;
    public List<GetAllWarehouseTypesDto> Warehouses { get; set; }
    public List<GetAllActionTypeControlsDto> ActionControls;
    public List<GetAllProductTypeVm> Types;
    public bool IsChangeTagLocation { get; set; }
    public bool IsCodeReadOnly { get; set; }

    [Inject] public IFormalDataCache FormalCache { get; set; }
    [Inject] public RfidConnectApi Api { get; set; }
    [Inject] public IMapper Mapper { get; set; }
    [CascadingParameter] public DialogFactory Dialog { get; set; }

    public Modal ModalAction { get; set; }
    public Modal ModalMessage { get; set; }
    public Modal ModalActionControls { get; set; }

    public List<ActionTypeKindItem> ActionTypeKinds { get; set; } = new()
    {
    new() { Value = ActionTypeKindEnum.Movement, Title = "جابجایی" },
    new() { Value = ActionTypeKindEnum.Register, Title = "رجیستر" }
    };

    public Modal ModalActionTypeMenu { get; set; }

    public List<GetAllMenuLinksVm> ActionTypeParentLinks { get; set; } = new();

    public int SelectedActionMenuParentId { get; set; }

    public int SelectedReportMenuParentId { get; set; }

    public async Task OnRefreshClick(MouseEventArgs e)
    {
        Request = new();

        IsChangeTagLocation = false;

        IsCodeReadOnly = false;

    }

    protected override async Task SiloInitializer()
    {
        SiloContext.NavbarFilterClicked = null;

        ActionTypes = (await Api.SendAsyncObjectByUri<GetAllActionTypesVm>(HttpMethod.Get
               , "ActionType/ReadAll")).Value.List;

        Warehouses = (await Api.SendAsyncObjectByUri<GetAllWarehouseTypesVm>(HttpMethod.Get
               , "WarehouseType/GetAll")).Value.List;

        DocumentStatuses = (await Api.PostAsyncByUriAndContext<List<GetAllDocumentStatusVm>>("wms/Document", "SGetAllDocumentStatus"
        , new GetAllDocumentStatusVmContext())).Value;

        ActionControls = (await Api.SendAsyncObjectByUri<GetAllActionTypeControlsVm>(HttpMethod.Get
         , "ActionTypeControls/GetAll")).Value.List;

        Types = await FormalCache.GetTypes();

        IsLoading = false;
    }

    public async Task OnOpenModalClick(MouseEventArgs e)
    {
        IsLoading = true;

        ActionTypes = (await Api.SendAsyncObjectByUri<GetAllActionTypesVm>(HttpMethod.Get
              , "ActionType/ReadAll")).Value.List;

        IsLoading = false;

        await ModalAction.Open(new());
    }

    public async Task OnValidSubmit(EditContext context)
    {

        if (Request.ActionTypeKind == ActionTypeKindEnum.Register)
        {
            if (Request.ChoosenToWarehouseTypes.Count == 0)
            {
                Notification.Show("انتخاب نوع انبار مقصد الزامی است.", "error");
                return;
            }
        }
        else if (Request.ActionTypeKind == ActionTypeKindEnum.Movement)
        {
            if (Request.ChoosenFromWarehouseTypes.Count == 0 ||
                Request.ChoosenToWarehouseTypes.Count == 0)
            {
                Notification.Show(
                    "انتخاب نوع انبار مبدأ و مقصد الزامی است.",
                    "error");

                return;
            }
        }

        IsLoading = true;

        BuildActiveControlsJson();

        Request.ChangeTagLocation = IsChangeTagLocation ? 1 : 0;

        if (Request.ActionTypeKind == ActionTypeKindEnum.Register)
        {
            Request.ChoosenFromWarehouseTypes.Clear();
        }

        if (Request.Id.HasNoValue())
        {
            var result = (await Api.SendAsyncObjectByUri<CreateNewActionTypeVm>(HttpMethod.Post
               , "ActionType/Create"
               , Request)).Value;

            if (result.Result > 0)
            {
                Request.Id = result.Result;

                Request.Code = result.Code;

                await ReloadActionTypes();

                Notification.Show(
                    TextResources.APP_StringKeys_Alert_Success,
                    "success");

                await LoadActionTypeParentLinks();

                await ModalActionTypeMenu.Open(new());
            }
            else
            {
                Notification.Show(TextResources.APP_StringKeys_Alert_Fail
                    , "error");

            }

        }
        else
        {

            var response = (await Api.SendAsyncObjectByUri<UpdateActionTypeByIdVm>(HttpMethod.Put,"ActionType/Update",Request)).Value.Result;

            if (response)
            {
                Notification.Show(
                    TextResources.APP_StringKeys_Alert_Success,
                    "success");

                await LoadActionTypeParentLinks();

                await ModalActionTypeMenu.Open(new());
            }
            else
            {
                Notification.Show(
                    TextResources.APP_StringKeys_Alert_Fail,
                    "error");
            }

        }

        IsLoading = false;

    }

    private void BuildActiveControlsJson()
    {
        var dict = ActionControls.ToDictionary(
            c => c.Code,
            c => Request.ChoosenActionControls.Contains(c.Code)
        );

        Request.ActiveControls = JsonConvert.SerializeObject(dict);
    }

    public async Task OnSelectType(GetAllActionTypesDto actiontype, bool isCopy = false)
    {
        Request = Mapper.Map<CreateNewActionTypeCommand>(actiontype);

        if (isCopy)
        {
            Request.Id = default;

            Request.Code = null;

            IsCodeReadOnly = false;
        }
        else
        {
            IsCodeReadOnly = true;
        }

        Request.ActionTypeKind = Enum.IsDefined(
            typeof(ActionTypeKindEnum),
            actiontype.ActionTypeKind)
                ? (ActionTypeKindEnum)actiontype.ActionTypeKind
                : ActionTypeKindEnum.Movement;
        IsChangeTagLocation = actiontype.ChangeTagLocation == 1;

        if (Request.ActionTypeKind == ActionTypeKindEnum.Movement && !string.IsNullOrWhiteSpace(actiontype.From))
        {
            var fromCodes = actiontype.From.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries);

            Request.ChoosenFromWarehouseTypes = Warehouses
                .Where(w => fromCodes.Contains(w.Code))
                .Select(w => w.Code!)
                .ToList();
        }

        if (Request.ActionTypeKind == ActionTypeKindEnum.Movement &&
        !string.IsNullOrWhiteSpace(actiontype.From))
        {
            var fromCodes = actiontype.From.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries);

            Request.ChoosenFromWarehouseTypes = Warehouses
                .Where(w => fromCodes.Contains(w.Code))
                .Select(w => w.Code!)
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(actiontype.To))
        {
            var toCodes = actiontype.To.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries);

            Request.ChoosenToWarehouseTypes = Warehouses
                .Where(w => toCodes.Contains(w.Code))
                .Select(w => w.Code!)
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(actiontype.DocStatusPermitted))
        {
            Request.ChoosenDocumentPermittedStatuses = actiontype.DocStatusPermitted
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(actiontype.DocStatusChange))
        {
            Request.ChoosenDocumentChangeStatuses = actiontype.DocStatusChange
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .ToList();
        }

        if (actiontype.ActiveControls.Contains(","))
        {
            var dict = JsonConvert.DeserializeObject<Dictionary<string, bool>>(actiontype.ActiveControls);

            Request.ChoosenActionControls = dict
                .Where(x => x.Value)
                .Select(x => x.Key)   
                .ToList();
        }

        await ModalAction.Close(new());
    }

    private async Task ReloadActionTypes()
    {
        IsLoading = true;

        var ActionTypes = (await Api.SendAsyncObjectByUri<GetAllActionTypesVm>(HttpMethod.Get
               , "ActionType/ReadAll")).Value.List;

        Warehouses = (await Api.SendAsyncObjectByUri<GetAllWarehouseTypesVm>(HttpMethod.Get
               , "WarehouseType/GetAll")).Value.List;

        DocumentStatuses = (await Api.PostAsyncByUriAndContext<List<GetAllDocumentStatusVm>>("wms/Document", "SGetAllDocumentStatus"
        , new GetAllDocumentStatusVmContext())).Value;

        IsLoading = false;
    }

    public async Task OnRemoveClick(MouseEventArgs e)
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

        IsLoading = true;

        var result = (await Api.SendAsyncObjectByUri<DeleteActionTypeByIdVm>(HttpMethod.Delete
           , "ActionType/Delete"
           , Request)).Value.Result; 

        if (result)
        {
            await ReloadActionTypes();

            Request = new CreateNewActionTypeCommand();

            IsChangeTagLocation = false;

            IsCodeReadOnly = false;

            Notification.Show(TextResources.APP_StringKeys_Alert_Success
                , "success");
        }
        else
        {
            Notification.Show(TextResources.APP_StringKeys_Alert_Fail
                , "error");
        }

        IsLoading = false;
    }

    public async Task OnActionControlsModalOpen()
    {
        foreach (GetAllActionTypeControlsDto control in ActionControls)
        {
            control.IsChoosen = Request.ChoosenActionControls.Any(p => p.Equals(control.Code));
        }

        await ModalActionControls.Open(new());
    }

    public async Task OnActionControlsModalClose()
    {
        Request.ChoosenActionControls.Clear();

        foreach (var control in ActionControls)
        {
            if (control.IsChoosen)
            {
                Request.ChoosenActionControls.Add(control.Code);
            }
        }
    }
    public string GetActionControlsText() =>
    Request.ChoosenActionControls.Count > 0
     ? string.Join(", ",
         Request.ChoosenActionControls
             .Select(code => ActionControls.First(c => c.Code == code).Name))
     : string.Empty;

    private void OnActionTypeKindChanged()
    {
        if (Request.ActionTypeKind != ActionTypeKindEnum.Movement)
        {
            IsChangeTagLocation = false;

            Request.ChangeTagLocation = 0;
        }
    }

    private async Task LoadActionTypeParentLinks()
    {
        var links = (await Api.PostAsyncByContext<List<GetAllMenuLinksVm>>(
            "SGetAllMenuLinks",
            new GetAllMenuLinksVmContext())).Value;

        var allLinks = links ?? new();

        var levelOneLinks = allLinks
            .Where(x => x.Level == 1)
            .ToDictionary(x => x.Id, x => x.Title);

        ActionTypeParentLinks = allLinks
            .Where(x => x.Level == 2)
            .Select(x =>
            {
                x.DisplayTitle = levelOneLinks.TryGetValue(
                    x.ParentId,
                    out var parentTitle)
                        ? $"{parentTitle} >> {x.Title}"
                        : x.Title;

                return x;
            })
            .OrderBy(x => x.ParentId)
            .ThenBy(x => x.Id)
            .ToList();

        var actionMenuUrl = $"/location/place/2/0/{Request.Code}";

        var reportMenuUrl = $"/report/exitaction/0/{Request.Code}";

        var actionMenu = allLinks.FirstOrDefault(x =>
            x.Level == 3 && x.Url == actionMenuUrl);

        var reportMenu = allLinks.FirstOrDefault(x =>
            x.Level == 3 && x.Url == reportMenuUrl);

        SelectedActionMenuParentId =
            actionMenu != null &&
            ActionTypeParentLinks.Any(x => x.Id == actionMenu.ParentId)
                ? actionMenu.ParentId
                : 0;

        SelectedReportMenuParentId =
            reportMenu != null &&
            ActionTypeParentLinks.Any(x => x.Id == reportMenu.ParentId)
                ? reportMenu.ParentId
                : 0;
    }

    public async Task OnConfirmActionTypeMenu(MouseEventArgs e)
    {
        if (SelectedActionMenuParentId == 0 ||
            SelectedReportMenuParentId == 0)
        {
            Notification.Show("لطفاً والد هر دو منو را انتخاب کنید.", "error");
            return;
        }

        var result = (await Api.PostAsyncByUri<bool>(
            "wms/ReportFormat",
            "SSaveActionTypeMenuLinks",
            new KeyValuePair<string, object>("actionTypeCode", Request.Code),
            new KeyValuePair<string, object>("actionTypeTitle", Request.Title),
            new KeyValuePair<string, object>("actionMenuParentId", SelectedActionMenuParentId),
            new KeyValuePair<string, object>("reportMenuParentId", SelectedReportMenuParentId)
        )).Value;

        if (result)
        {
            await ModalActionTypeMenu.Close(new());

            Notification.Show("منوهای نوع عملیات با موفقیت ثبت شدند.", "success");
        }
        else
        {
            Notification.Show(TextResources.APP_StringKeys_Alert_Fail, "error");
        }
    }

}
