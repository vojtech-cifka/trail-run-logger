using Microsoft.Extensions.DependencyInjection;
using TrailRunLogger.Services.Abstractions;
using TrailRunLogger.ViewModels;

namespace TrailRunLogger.Views;

public partial class ActivityEditPage : ContentPage
{
    private readonly ActivityEditViewModel _viewModel;
    private readonly IAppNavigationService _navigationService;
    private Guid? _activityId;
    private bool _initialized;

    public ActivityEditPage()
    {
        InitializeComponent();
        _viewModel = ResolveRequiredService<ActivityEditViewModel>();
        _navigationService = ResolveRequiredService<IAppNavigationService>();
        BindingContext = _viewModel;
    }

    public void SetActivityId(Guid activityId)
    {
        if (_initialized)
        {
            throw new InvalidOperationException("Activity edit page has already been initialized.");
        }

        _activityId = activityId;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        await _viewModel.InitializeAsync(_activityId);
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var wasSaved = await _viewModel.SaveAsync();
        if (!wasSaved)
        {
            return;
        }

        await _navigationService.CloseCurrentPageAsync();
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        await _navigationService.CloseCurrentPageAsync();
    }

    private static T ResolveRequiredService<T>() where T : notnull
    {
        var services = Application.Current?.Handler?.MauiContext?.Services
            ?? throw new InvalidOperationException("Service provider is not available.");
        return services.GetRequiredService<T>();
    }
}
