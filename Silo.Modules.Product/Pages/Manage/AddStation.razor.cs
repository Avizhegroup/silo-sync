using AutoMapper;
using Azure.Core;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Wordprocessing;
using Newtonsoft.Json;
using Silo.Application;
using Silo.Application.Dto;
using Silo.Application.Features;
using Silo.Domains.Entities;
using Silo.Shared.Components;
using Telerik.SvgIcons;

namespace Silo.Modules.Product.Pages;

public partial class AddStation
{
    public bool IsLoading = true;
    public string UserId;
    public string MessageText;
    public bool IsAllProductTypeChoosen = false;

    public CreateNewStationCommand Request = new();
    public List<GetAllStationsDto> Stations;

    public List<GetAllProductTypeVm> ProductTypes;
    public List<string> SelectedProductTypes = new();

    public List<GetAllActionTypesDto> ActionTypes;

    public List<GetAllWarehouseTypesDto> Warehouses { get; set; }
    public List<StationStatusVm> StationStatus = new();
    public List<StationTypeVm> StationType = new();

    [Inject] public RfidConnectApi Api { get; set; }
    [Inject] public SiloAuthenticationStateProvider SiloAuth { get; set; }
    [Inject] public IMapper Mapper { get; set; }
    [Inject] public IFormalDataCache FormalCache { get; set; }
    [CascadingParameter] public DialogFactory Dialog { get; set; }

    public Modal ModalAction { get; set; }
    public Modal ModalMessage { get; set; }
    public Modal ModalActionControls { get; set; }

    public async Task OnRefreshClick(MouseEventArgs e)
    {
        Request = new();
    }

    protected override async Task SiloInitializer()
    {
        SiloContext.NavbarFilterClicked = null;

        ActionTypes = (await Api.SendAsyncObjectByUri<GetAllActionTypesVm>(HttpMethod.Get
               , "ActionType/ReadAll")).Value.List;

        Warehouses = (await Api.SendAsyncObjectByUri<GetAllWarehouseTypesVm>(HttpMethod.Get
               , "WarehouseType/GetAll")).Value.List;

        Stations = (await Api.SendAsyncObjectByUri<GetAllStationsVm>(HttpMethod.Get
               , "Station/ReadAll")).Value.List;

        ProductTypes = await FormalCache.GetTypes();

        StationType = new List<StationTypeVm>
        {
            new StationTypeVm {Code = StationTypeEnum.Gate , Title =  TextResources.APP_StringKeys_Gate},
            new StationTypeVm {Code = StationTypeEnum.Handheld , Title = TextResources.APP_StringKeys_Handheld }

        };

        IsLoading = false;
    }

    public async Task OnOpenSettingsModal()
    {
        ProductTypes = await FormalCache.GetTypes();

        await ModalActionControls.Open(new());
    }

    private bool IsActive
    {
        get => Request.StationStatus == StationStatusEnum.Active;
        set => Request.StationStatus = value
            ? StationStatusEnum.Active
            : StationStatusEnum.Deactive;
    }

    public async Task OnOpenModalClick(MouseEventArgs e)
    {
        IsLoading = true;

        Stations = (await Api.SendAsyncObjectByUri<GetAllStationsVm>(HttpMethod.Get
              , "Station/ReadAll")).Value.List;

        IsLoading = false;

        await ModalAction.Open(new());
    }

    public async Task OnValidSubmit(EditContext context)
    {
        IsLoading = true;

        if (Request.Id.HasNoValue())
        {
            bool CheckCode = (await Api.SendAsyncObjectByUri<GetStationByCodeVm>(HttpMethod.Get, "Station/CheckCode", Request)).Value.Result;

            if (CheckCode)
            {
                Notification.Show(TextResources.APP_StringKeys_Validation_Code_Uniqueness
                , "error");
                return;
            }

            var result = (await Api.SendAsyncObjectByUri<CreateNewStationVm>(HttpMethod.Post
               , "Station/Create"
               , Request)).Value.Result;

            if (result > 0)
            {
                Request.Id = result;

                await ReloadStation();

                Notification.Show(TextResources.APP_StringKeys_Alert_Success
                    , "success");

            }
            else
            {
                Notification.Show(TextResources.APP_StringKeys_Alert_Fail
                    , "error");

            }

        }
        else
        {

            var response = (await Api.SendAsyncObjectByUri<UpdateStationByIdVm>(HttpMethod.Put
               , "Station/Update"
               , Request)).Value.Result;

            Notification.Show(TextResources.APP_StringKeys_Alert_Success
                   , "success");

        }

        IsLoading = false;

    }

    public async Task OnSelectType(GetAllStationsDto station)
    {
        Request = Mapper.Map<CreateNewStationCommand>(station);

        await ModalAction.Close(new());
    }

    public class StationSettings
    {
        public List<string> ProductTypes { get; set; } = new();
    }

    private async Task ReloadStation()
    {
        IsLoading = true;

        var Stations = (await Api.SendAsyncObjectByUri<GetAllStationsVm>(HttpMethod.Get
               , "Station/ReadAll")).Value.List;

        Warehouses = (await Api.SendAsyncObjectByUri<GetAllWarehouseTypesVm>(HttpMethod.Get
               , "WarehouseType/GetAll")).Value.List;

        ActionTypes = (await Api.SendAsyncObjectByUri<GetAllActionTypesVm>(HttpMethod.Get
            , "ActionType/ReadAll")).Value.List;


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

        var result = (await Api.SendAsyncObjectByUri<DeleteStationByIdVm>(HttpMethod.Delete
           , "Station/Delete"
           , Request)).Value.Result;

        if (result)
        {
            await ReloadStation();

            Request = new CreateNewStationCommand();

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
}
