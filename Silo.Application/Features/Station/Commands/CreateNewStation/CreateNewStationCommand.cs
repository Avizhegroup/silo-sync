namespace Silo.Application.Features;

public class CreateNewStationCommand : IRequest<CreateNewStationVm>
{
    public int? Id { get; set; }

    [Display(ResourceType = typeof(TextResources), Name = nameof(TextResources.APP_StringKeys_Code))]
    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string? Code { get; set; }

    [Display(ResourceType = typeof(TextResources), Name = nameof(TextResources.APP_StringKeys_Title))]
    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string? Name { get; set; }

    public StationTypeEnum? Type { get; set; }
    public StationStatusEnum? StationStatus { get; set; }
    public string? Readers { get; set; }
    public string? Desc { get; set; }
    public string? Settings { get; set; }
    public string? From { get; set; }
    public string? To { get; set; }
    public int? ActionType { get; set; }
    public string? MacAddress { get; set; }

}
