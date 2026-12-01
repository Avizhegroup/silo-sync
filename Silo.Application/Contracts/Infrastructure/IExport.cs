namespace Silo.Application;
public interface IExport
{
    Task ExportAndDownload(MemoryStream stream, string fileName);
    Task ExportAndDownload(string path, string fileName);
    Task ExportAndPrint(MemoryStream stream, string mimeType);

    /// <summary>Opens the generated report PDF in a new browser tab (report viewer page).</summary>
    Task ShowReport(MemoryStream stream, string title);
}

/// <summary>A generated report kept for a short time so the report viewer page can display it.</summary>
public sealed record ReportViewEntry(byte[] Content, string Title)
{
    public static string CacheKey(string key) => $"report-view:{key}";
}
