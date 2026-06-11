using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TrailRunLogger.Models.Enums;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IImportExportService _importExportService;
    private readonly IAppFileService _fileService;
    private readonly IAppNavigationService _navigationService;
    private readonly IAuthService _authService;

    [ObservableProperty]
    private string _title = "Settings";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _importFilePath = string.Empty;

    [ObservableProperty]
    private string _exportFolderPath;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isNotBusy = true;

    public SettingsViewModel(
        IImportExportService importExportService,
        IAppFileService fileService,
        IAppNavigationService navigationService,
        IAuthService authService)
    {
        _importExportService = importExportService;
        _fileService = fileService;
        _navigationService = navigationService;
        _authService = authService;
        _exportFolderPath = fileService.DefaultExportFolderPath;
    }

    [RelayCommand]
    private async Task ExportJsonAsync()
    {
        await ExportAsync(ExportFormat.Json);
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        await ExportAsync(ExportFormat.Csv);
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = string.Empty;

        try
        {
            if (string.IsNullOrWhiteSpace(ImportFilePath))
            {
                StatusMessage = "Enter a CSV or JSON file path, or use one of the sample import buttons.";
                return;
            }

            await ImportFromPathAsync(ImportFilePath.Trim());
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ImportSampleCsvAsync()
    {
        await ImportPackagedSampleAsync("import-sample-activities.csv");
    }

    [RelayCommand]
    private async Task ImportSampleJsonAsync()
    {
        await ImportPackagedSampleAsync("import-sample-portable.json");
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = string.Empty;

        try
        {
            await _authService.LogoutAsync();
            await _navigationService.ShowLoginAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExportAsync(ExportFormat format)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = string.Empty;

        try
        {
            var exportData = await _importExportService.ExportActivitiesAsync(format);
            var filePath = await SaveExportToPathAsync(exportData.FileName, exportData.Content);
            StatusMessage = $"Exported to: {filePath}";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ImportPackagedSampleAsync(string packageFileName)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = string.Empty;

        try
        {
            var importPath = await _fileService.CopyPackagedSampleToCacheAsync(packageFileName);
            await ImportFromPathAsync(importPath);
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ImportFromPathAsync(string filePath)
    {
        if (!_fileService.FileExists(filePath))
        {
            throw new FileNotFoundException("Import file does not exist.", filePath);
        }

        var format = ResolveFormat(filePath);
        var importedCount = await _importExportService.ImportActivitiesAsync(filePath, format);
        StatusMessage = $"Imported {importedCount} activities from {_fileService.GetFileName(filePath)}.";
    }

    private async Task<string> SaveExportToPathAsync(string fileName, byte[] content)
    {
        return await _fileService.SaveExportAsync(ExportFolderPath, fileName, content);
    }

    partial void OnIsBusyChanged(bool value)
    {
        IsNotBusy = !value;
    }

    private ExportFormat ResolveFormat(string filePath)
    {
        var extension = _fileService.GetExtension(filePath);
        if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            return ExportFormat.Json;
        }

        if (extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return ExportFormat.Csv;
        }

        throw new InvalidOperationException("Unsupported file type. Please pick a JSON or CSV file.");
    }
}
