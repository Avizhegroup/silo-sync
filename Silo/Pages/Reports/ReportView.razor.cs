using AReport.Services;
using Microsoft.Extensions.Caching.Memory;

namespace Silo.Pages.Reports;
public partial class ReportView
{
    public ReportResult? Report;
    public string Title = "گزارش";

    [Inject] public IMemoryCache Cache { get; set; }

    [Parameter] public string Key { get; set; } = string.Empty;

    protected override void OnParametersSet()
    {
        if (Cache.TryGetValue(ReportViewEntry.CacheKey(Key), out ReportViewEntry? entry) && entry is not null)
        {
            Title = entry.Title;

            Report = new ReportResult(entry.Content, $"{entry.Title}.pdf", "application/pdf", 0, []);
        }
    }
}
