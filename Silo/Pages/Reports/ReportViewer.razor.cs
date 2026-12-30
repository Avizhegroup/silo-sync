using AReport.Services;
using Microsoft.Extensions.Caching.Memory;

namespace Silo.Pages.Reports;

public partial class ReportViewer
{
    public bool IsLoading = true;
    public string Title = "گزارش";
    public ReportResult? Report;
    public byte[]? DataArray;

    [Inject] public IMemoryCache Cache { get; set; }

    [Parameter] public string Key { get; set; } = string.Empty;

    protected override async Task SiloInitializer()
    {
        if (Cache.TryGetValue(ReportViewEntry.CacheKey(Key), out ReportViewEntry? entry) && entry is not null)
        {
            Title = entry.Title;

            Report = new ReportResult(entry.Content, $"{entry.Title}.pdf", "application/pdf", 0, []);

            DataArray = Report.Content;
        }

        IsLoading = false;
    }
}
