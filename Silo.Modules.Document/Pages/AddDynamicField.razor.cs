using AutoMapper;
using Silo.Domains.Entities;
using Silo.Identity.Client;
using Silo.Shared.Components;

namespace Silo.Modules.Document.Pages;
public partial class AddDynamicField
{
    public bool IsLoading = true;
    public string UserToken;
    public bool IsCopyMode;
    public SaveDynamicFieldCommand DynamicField = new();
    public List<GetAllDynamicFieldVm> DynamicFields = new();
    public List<GetAllActionTypesDto> ActionTypes;
    public List<GetAllDynamicFieldSectionsVm> Sections;
    public List<GetAllDynamicFieldVm> ParentFields;
    public List<GetAllDynamicFieldSectionsVm> FilteredSections;
    public List<FieldTypeVm> FieldTypes = new();
    public List<ValueTypeVm> ValueTypes = new();
    public List<DynamicFieldUiTypeVm> UiFieldTypes = new();
    public List<GetAllProductTypeVm> Types = new();
    public List<GetAllActionTypesDto> FilteredActionTypes => GetFilteredActionTypes();
    public List<FieldTypeVm> TrafficFieldTypes { get; set; } = new();
    public DynamicFieldUiType? SelectedUiFieldType { get; set; }
    public DynamicFieldType? SelectedOperationFieldType { get; set; }
    public DynamicFieldType? SelectedTruckCrossFieldType { get; set; }


    [Inject] public RfidConnectApi Api { get; set; }
    [Inject] public SiloAuthenticationStateProvider AuthenticationStateProvider { get; set; }
    [Inject] public IMapper Mapper { get; set; }
    [Inject] public IFormalDataCache FormalCache { get; set; }

    public EditForm EditForm { get; set; }
    public Modal ModalRemove { get; set; }
    public Modal ModalDynamicFields { get; set; }
    public TelerikDropDownList<string, string> ValueOptionsDropDown { get; set; }

    protected override async Task SiloInitializer()
    {

        ActionTypes = (await Api.SendAsyncObjectByUri<GetAllActionTypesVm>(HttpMethod.Get
               , "ActionType/ReadAll")).Value.List;

        Sections = (await Api.PostAsyncByUri<List<GetAllDynamicFieldSectionsVm>>("wms/Document","GetAllDynamicFieldSections")).Value;

        UiFieldTypes = new()
         {
            new() { Code = DynamicFieldUiType.ProductField, Title = TextResources.APP_StringKeys_ProductField },
            new() { Code = DynamicFieldUiType.OperationInfo, Title = TextResources.APP_StringKeys_OperationInfo },
            new() { Code = DynamicFieldUiType.TrafficInfo, Title = TextResources.APP_StringKeys_TruckCrossInfo },
            new() { Code = DynamicFieldUiType.ProductSerialInfo, Title = TextResources.APP_StringKeys_ProductSerialInfo }
         };

        ValueTypes = new List<ValueTypeVm>
        {
            new() { Code = DynamicFieldValueType.TextBox, Title = TextResources.APP_StringKeys_Textbox },
            new() { Code = DynamicFieldValueType.Barcode, Title = TextResources.APP_StringKeys_Barcode },
            new() { Code = DynamicFieldValueType.DropDown, Title = TextResources.APP_StringKeys_Dropdown },
            new() { Code = DynamicFieldValueType.Numeric, Title = TextResources.APP_StringKeys_Numeric },
            new() { Code = DynamicFieldValueType.RichTextEditor, Title = TextResources.APP_StringKeys_RichTextEditor },
            new() { Code = DynamicFieldValueType.Plaque, Title = TextResources.APP_StringKeys_Plaque }
        };

        TrafficFieldTypes = new()
        {
           new() { Code = DynamicFieldType.TruckCrossPresent, Title = TextResources.APP_StringKeys_TruckCrossPresent },
           new() { Code = DynamicFieldType.TruckCrossEnter, Title = TextResources.APP_StringKeys_TruckCrossEnter },
           new() { Code = DynamicFieldType.TruckCrossExit, Title = TextResources.APP_StringKeys_TruckCrossExit }
        };

        DynamicFields = (await Api.PostAsyncByUri<List<GetAllDynamicFieldVm>>("wms/Document", "SGetAllDynamicFields")).Value;

        Types = await FormalCache.GetTypes();

        RebuildParentFields();

        IsLoading = false;
    }

    #region Events
    public async Task OnValidSubmit(EditContext editContext)
    {
        IsLoading = true;

        if(DynamicField.ValueType == DynamicFieldValueType.DropDown && DynamicField.ValueOptionList.Count == 0)
        {
            Notification.Show(TextResources.APP_StringKeys_Validation_Choose_One_ValueOption, "error");

            IsLoading = false;

            return;
        }

        if (IsCopyMode)
        {
            DynamicField.Id = 0;
        }

        if (DynamicField.Id == 0)
        {
            DynamicField.DateTime = DateTime.Now;
        }

        var selectedActionType = ActionTypes.FirstOrDefault(x => x.Code?.ToString() == DynamicField.ActionType?.ToString());

        if (selectedActionType == null)
        {
            Notification.Show(TextResources.APP_StringKeys_Validation_Choose, "error");

            IsLoading = false;

            return;
        }

        DynamicField.ProductType = selectedActionType.ProductType;

        FixRelatedTitleForSave();

        int result = (await Api.PostAsyncByUri<int>("wms/Document", "SSaveDynamicField",
            new KeyValuePair<string, object>("dynamicField", DynamicField))).Value;

        FixRelatedTitleForShow();

        if (DynamicField.Id == 0 && result > 0)
        {
            DynamicField.Id = result;

            IsCopyMode = false;
        }

        Notification.Show(result > 0 ? TextResources.APP_StringKeys_Message_Success : TextResources.APP_StringKeys_Alert_Fail
            , result > 0 ? "success" : "warning");

        IsLoading = false;
    }

    public void OnClearClick(MouseEventArgs e)
    {
        DynamicField = new();

        SelectedUiFieldType = null;

        SelectedOperationFieldType = null;

        SelectedTruckCrossFieldType = null;

        DynamicFields = new();

        IsCopyMode = false;
    }
    #endregion

    #region Dynamic Field Modal
    public async Task OnSelectDynamicField(GetAllDynamicFieldVm dynamicField)
    {
        DynamicField = Mapper.Map<SaveDynamicFieldCommand>(dynamicField);

        SyncUiSelectionFromFieldType();

        RebuildParentFields();

        FixRelatedTitleForShow();

        await InvokeAsync(StateHasChanged);

        await ModalDynamicFields.Close(new());
    }

    public async Task OnCopyDynamicField(GetAllDynamicFieldVm dynamicField)
    {
        DynamicField = Mapper.Map<SaveDynamicFieldCommand>(dynamicField);

        DynamicField.Id = 0;

        IsCopyMode = true;

        SyncUiSelectionFromFieldType();

        RebuildParentFields();

        FixRelatedTitleForShow();

        await InvokeAsync(StateHasChanged);

        await ModalDynamicFields.Close(new());
    }

    private void RebuildParentFields()
    {
        if (!DynamicField.FieldType.HasValue)
        {
            ParentFields = new();

            DynamicField.ParentId = null;

            return;
        }

        ParentFields = DynamicFields
            .Where(f =>
                f.Id != DynamicField.Id &&
                f.FieldType == DynamicField.FieldType.Value
            )
            .ToList();

        if (DynamicField.ParentId.HasValue && !ParentFields.Any(p => p.Id == DynamicField.ParentId))
        {
            DynamicField.ParentId = null;
        }
    }

    private void OnFieldTypeChanged()
    {
        RebuildParentFields();
    }

    public async Task OnModalDynamicFieldsClick(MouseEventArgs e)
    {
        DynamicFields = new();

        IsLoading = true;

        DynamicFields = (await Api.PostAsyncByUri<List<GetAllDynamicFieldVm>>("wms/Document", "SGetAllDynamicFields")).Value;
        foreach (var field in DynamicFields)
        {
            var typeVm = FieldTypes.FirstOrDefault(f => f.Code == field.FieldType);

            field.FieldTypeTitle = typeVm != null ? typeVm.Title : string.Empty;
        }

        IsLoading = false;

        await ModalDynamicFields.Open(e);
    }
    #endregion

    #region Option
    public async Task OnRemoveOptionClick(string option)
    {
        DynamicField.ValueOptionList.Remove(option);

        ValueOptionsDropDown.Rebind();
    }

    public async Task OnAddOptionClick(MouseEventArgs e)
    {
        if (DynamicField.ValueOption.HasValue())
        {
            DynamicField.ValueOptionList.Add(DynamicField.ValueOption);

            DynamicField.ValueOption = string.Empty;

            ValueOptionsDropDown.Rebind();
        }
        else
        {
            Notification.Show(TextResources.APP_StringKeys_Validation_Empty, "error");

            return;
        }
    }
    #endregion

    #region Remove Modal
    public async Task OnRemoveModalClick(MouseEventArgs e)
    {
        if (DynamicField.Id == 0)
        {
            Notification.Show(TextResources.APP_StringKeys_Validation_Choose, "warning");
        }
        else
        {
            await ModalRemove.Open(e);
        }
    }

    public async Task OnRemoveClick(MouseEventArgs e)
    {
        IsLoading = true;

        bool result = (await Api.PostAsyncByUri<bool>("wms/Document", "SDeleteDynamicField",
                          new KeyValuePair<string, object>("dynamicFieldId", DynamicField.Id))).Value;

        IsLoading = false;

        Notification.Show(result ? TextResources.APP_StringKeys_Message_Success : TextResources.APP_StringKeys_Alert_Fail
                        , result ? "success" : "warning");

        if (result)
        {
            OnClearClick(new());
        }
    }
    #endregion

    #region Private
    private void FixRelatedTitleForSave()
    {
        DynamicField.RelatedTitle1 = DynamicField.RelatedTitle1.HasNoValue() ? "fake" : DynamicField.RelatedTitle1;
        DynamicField.RelatedTitle2 = DynamicField.RelatedTitle2.HasNoValue() ? "fake" : DynamicField.RelatedTitle2;
        DynamicField.RelatedTitle3 = DynamicField.RelatedTitle3.HasNoValue() ? "fake" : DynamicField.RelatedTitle3;
    }

    private void FixRelatedTitleForShow()
    {
        DynamicField.RelatedTitle1 = DynamicField.RelatedTitle1.Equals("fake") ? string.Empty : DynamicField.RelatedTitle1;
        DynamicField.RelatedTitle2 = DynamicField.RelatedTitle2.Equals("fake") ? string.Empty : DynamicField.RelatedTitle2;
        DynamicField.RelatedTitle3 = DynamicField.RelatedTitle3.Equals("fake") ? string.Empty : DynamicField.RelatedTitle3;
    }

    private void OnUiFieldTypeChanged()
    {
        if (SelectedUiFieldType == DynamicFieldUiType.OperationInfo)
        {
            SelectedTruckCrossFieldType = null;

            if (DynamicField.FieldType != DynamicFieldType.HeaderData &&
                DynamicField.FieldType != DynamicFieldType.ItemData &&
                DynamicField.FieldType != DynamicFieldType.OperationInfo)
            {
                SelectedOperationFieldType = DynamicFieldType.OperationInfo;
            }

            DynamicField.FieldType = SelectedOperationFieldType;
        }
        else if (SelectedUiFieldType == DynamicFieldUiType.TrafficInfo)
        {
                SelectedOperationFieldType = null;

            if (DynamicField.FieldType != DynamicFieldType.TruckCrossPresent &&
                DynamicField.FieldType != DynamicFieldType.TruckCrossEnter &&
                DynamicField.FieldType != DynamicFieldType.TruckCrossExit)
            {
                SelectedTruckCrossFieldType = null;

                DynamicField.FieldType = null;

                DynamicField.SectionId = null;
            }
            else
            {
                SelectedTruckCrossFieldType = DynamicField.FieldType;
            }
        }
        else
        {
            SelectedOperationFieldType = null;

            SelectedTruckCrossFieldType = null;

            DynamicField.FieldType = SelectedUiFieldType switch
            {
                DynamicFieldUiType.ProductField => DynamicFieldType.ProductField,
                DynamicFieldUiType.ProductSerialInfo => DynamicFieldType.ProductSerialInfo,
                _ => null
            };

            DynamicField.SectionId = null;
        }

        if (SelectedUiFieldType != DynamicFieldUiType.OperationInfo ||
            (SelectedOperationFieldType != DynamicFieldType.HeaderData &&
             SelectedOperationFieldType != DynamicFieldType.ItemData))
        {
            DynamicField.IsSystematicField = false;

            DynamicField.IsHeaderKey = false;
        }

        RebuildParentFields();

        if (!FilteredActionTypes.Any(x => x.Code?.ToString() == DynamicField.ActionType?.ToString()))
        {
            DynamicField.ActionType = null;
        }
    }

    private void OnOperationFieldTypeChanged()
    {
        DynamicField.FieldType = SelectedOperationFieldType;

        if (SelectedOperationFieldType != DynamicFieldType.HeaderData && SelectedOperationFieldType != DynamicFieldType.ItemData)
        {
            DynamicField.IsSystematicField = false;

            DynamicField.IsHeaderKey = false;
        }

        RebuildParentFields();
    }

    private void SyncUiSelectionFromFieldType()
    {
        switch (DynamicField.FieldType)
        {
            case DynamicFieldType.HeaderData:
            case DynamicFieldType.ItemData:
            case DynamicFieldType.OperationInfo:
                SelectedUiFieldType = DynamicFieldUiType.OperationInfo;
                SelectedOperationFieldType = DynamicField.FieldType;
                SelectedTruckCrossFieldType = null;
                break;

            case DynamicFieldType.ProductField:
                SelectedUiFieldType = DynamicFieldUiType.ProductField;
                SelectedOperationFieldType = null;
                SelectedTruckCrossFieldType = null;
                break;

            case DynamicFieldType.TruckCrossPresent:
            case DynamicFieldType.TruckCrossEnter:
            case DynamicFieldType.TruckCrossExit:
                SelectedUiFieldType = DynamicFieldUiType.TrafficInfo;
                SelectedTruckCrossFieldType = DynamicField.FieldType;
                SelectedOperationFieldType = null;
                break;

            case DynamicFieldType.ProductSerialInfo:
                SelectedUiFieldType = DynamicFieldUiType.ProductSerialInfo;
                SelectedOperationFieldType = null;
                SelectedTruckCrossFieldType = null;
                break;

            default:
                SelectedUiFieldType = null;
                SelectedOperationFieldType = null;
                SelectedTruckCrossFieldType = null;
                break;
        }
    }

    private List<GetAllActionTypesDto> GetFilteredActionTypes()
    {
        if (!SelectedUiFieldType.HasValue || ActionTypes == null)
        {
            return new();
        }

        return SelectedUiFieldType.Value switch
        {
            DynamicFieldUiType.ProductSerialInfo => ActionTypes.Where(x => GetFromValues(x.From).Contains(-1)).ToList(),

            DynamicFieldUiType.OperationInfo => ActionTypes.Where(x => GetFromValues(x.From).Any(value => value >= 0)).ToList(),

            _ => ActionTypes
        };
    }

    private List<int> GetFromValues(string? from)
    {
        if (from.HasNoValue())
        {
            return new();
        }

        return from.Split(',', StringSplitOptions.RemoveEmptyEntries)
                   .Select(value => int.TryParse(value.Trim(), out var number)
                       ? (int?)number
                       : null)
                   .Where(value => value.HasValue)
                   .Select(value => value.Value)
                   .ToList();
    }

    private void OnActionTypeChanged()
    {
        var selectedActionType = ActionTypes.FirstOrDefault(x => x.Code == DynamicField.ActionType);

        DynamicField.ProductType = selectedActionType?.ProductType;
    }

    private void OnTrafficFieldTypeChanged()
    {
        DynamicField.FieldType = SelectedTruckCrossFieldType;

        DynamicField.SectionId = null;

        RebuildParentFields();
    }

    private string? ProductTypeTitle => Types?.FirstOrDefault(x =>  (x.Code) == DynamicField.ProductType)?.Title;
    #endregion
}
