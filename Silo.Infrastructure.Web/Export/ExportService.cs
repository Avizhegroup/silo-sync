using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Silo.Infrastructure.Web;
public partial class ExportService(IJSRuntime JSRuntime
    , IMemoryCache Cache
    , ILogger<ExportService> Logger) : IExport
{
    public async Task ExportAndDownload(MemoryStream stream, string fileName)
    {
        DotNetStreamReference streamRef = new(stream: stream);

        await JSRuntime.InvokeVoidAsync("downloadFileFromStream", fileName, streamRef);
    }

    public async Task ExportAndDownload(string path, string fileName)
    {
        using FileStream fileStream = System.IO.File.OpenRead(path);

        using MemoryStream stream = new();

        byte[] bytes = new byte[fileStream.Length];

        await fileStream.ReadAsync(bytes, 0, (int)fileStream.Length);

        stream.Write(bytes, 0, bytes.Length);

        stream.Seek(0, SeekOrigin.Begin);

        DotNetStreamReference streamRef = new(stream: stream);

        await JSRuntime.InvokeVoidAsync("downloadFileFromStream", fileName, streamRef);
    }

    public async Task ExportAndPrint(MemoryStream stream, string mimeType)
    {
        DotNetStreamReference streamRef = new(stream: stream);

        await JSRuntime.InvokeVoidAsync("printFileFromStream", streamRef, mimeType);
    }

    public async Task ShowReport(MemoryStream stream, string title)
    {
        string key = Guid.NewGuid().ToString("N");

        byte[] content = stream.ToArray();

        Cache.Set(ReportViewEntry.CacheKey(key)
            , new ReportViewEntry(content, title)
            , new MemoryCacheEntryOptions
            {
                Size = Math.Max(1, content.Length / 1024),
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
            });

        await JSRuntime.InvokeVoidAsync("window.open", $"report/view/{key}", "_blank");
    }
}
