using TrailRunLogger.Models.Enums;

namespace TrailRunLogger.Services.Abstractions;

public sealed record ActivityExportData(string FileName, byte[] Content);

public interface IImportExportService
{
    Task<ActivityExportData> ExportActivitiesAsync(ExportFormat format, CancellationToken cancellationToken = default);
    Task<int> ImportActivitiesAsync(string filePath, ExportFormat format, CancellationToken cancellationToken = default);
}
