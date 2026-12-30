using AReport;
using AReport.Blazor;

namespace Silo.Extensions;
public static class AReportConfigExtensions
{
    public static void AddAReportConfig(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(sp =>
        {
            string webRoot = sp.GetRequiredService<IWebHostEnvironment>().WebRootPath;

            ReportOptions options = new()
            {
                ReportsDirectory = Path.Combine(webRoot, "reports"),
            };
            
            options.Fonts.UseSystemFonts = true;

            options.Fonts.Directories.Add(configuration["AReport:FontsDirectory"]);

            return options;
        });

        services.AddAReport();
    }
}
