namespace Silo.Application.Features;
public class CreatePrintFormatCommand : IRequest<CreatePrintFormatVm>
{
    public int? Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string Name { get; set; }

    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string PageTitle { get; set; }

    [Required(ErrorMessageResourceType = typeof(TextResources), ErrorMessageResourceName = nameof(TextResources.APP_StringKeys_Validation_Required))]
    public string Path { get; set; }

    public int? ActionTypeId { get; set; }

    /// <summary>
    /// کد قالب چاپ؛ تیم‌یار با همین کد قالب چاپ را برای سری‌های ساخت مشخص می‌کند (اکشن SetPrintFormat)
    /// </summary>
    [MaxLength(50)]
    public string? PrintFormatCode { get; set; }
}
