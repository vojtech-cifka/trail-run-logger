namespace TrailRunLogger.Services.Abstractions;

public interface IAppFileService
{
    string DefaultExportFolderPath { get; }
    bool FileExists(string filePath);
    string GetFileName(string filePath);
    string GetExtension(string filePath);
    Task<string> SaveExportAsync(string exportFolderPath, string fileName, byte[] content, CancellationToken cancellationToken = default);
    Task<string> CopyPackagedSampleToCacheAsync(string packageFileName, CancellationToken cancellationToken = default);
}
