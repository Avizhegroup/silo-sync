namespace Silo.Application.Features;

/// <summary>
/// تصمیم تیم‌یار درباره‌ی درخواست مصرف (ConsumptionRequest)
/// </summary>
public class ConsumptionDecisionCommand : TeamYarBaseCommand, IRequest<ConsumptionDecisionVm>
{
    /// <summary>
    /// نتیجه‌ی تصمیم: approved (تایید) یا rejected (رد)
    /// </summary>
    [Required]
    public string Status { get; set; }

    /// <summary>
    /// کد سند مصرف (برای تایید الزامی است)
    /// </summary>
    public string? DocumentCode { get; set; }

    /// <summary>
    /// تاریخ شمسی مصرف، مثلاً 1405/07/05
    /// </summary>
    public string? Date { get; set; }

    /// <summary>
    /// سری‌های ساخت تاییدشده (برای تایید الزامی است)
    /// </summary>
    public List<string>? Serials { get; set; }

    /// <summary>
    /// دلیل (برای رد)
    /// </summary>
    public string? Reason { get; set; }
}
