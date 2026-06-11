using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Storage;

public sealed class AppFileService : IAppFileService
{
    public string DefaultExportFolderPath => Path.Combine(FileSystem.AppDataDirectory, "exports");

    public bool FileExists(string filePath) => File.Exists(filePath);

    public string GetFileName(string filePath) => Path.GetFileName(filePath);

    public string GetExtension(string filePath) => Path.GetExtension(filePath);

    public async Task<string> SaveExportAsync(
        string exportFolderPath,
        string fileName,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(content);

        var folderPath = string.IsNullOrWhiteSpace(exportFolderPath)
            ? DefaultExportFolderPath
            : exportFolderPath.Trim();

        Directory.CreateDirectory(folderPath);
        var filePath = Path.Combine(folderPath, fileName);
        await File.WriteAllBytesAsync(filePath, content, cancellationToken);
        return filePath;
    }

    public async Task<string> CopyPackagedSampleToCacheAsync(
        string packageFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageFileName);

        var importPath = Path.Combine(FileSystem.CacheDirectory, packageFileName);
        await using var sourceStream = await FileSystem.OpenAppPackageFileAsync(packageFileName);
        await using var destinationStream = new FileStream(importPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        await sourceStream.CopyToAsync(destinationStream, cancellationToken);
        return importPath;
    }
}
