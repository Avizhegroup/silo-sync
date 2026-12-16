namespace Silo.Application.Features;
public class GetAllPrintFormatDto
{
    public int Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string Name { get; set; }

    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string PageTitle { get; set; }

    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string Path { get; set; }

    public int? ActionTypeId { get; set; }

    /// <summary>
    /// کد قالب چاپ (SetPrintFormat تیم‌یار)
    /// </summary>
    public string? PrintFormatCode { get; set; }
}
