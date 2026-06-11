using Microsoft.Extensions.DependencyInjection;
using TrailRunLogger.Services.Abstractions;
using TrailRunLogger.ViewModels;

namespace TrailRunLogger.Views;

public partial class ActivitiesPage : ContentPage
{
    private readonly ActivitiesViewModel _viewModel;
    private readonly IAppNavigationService _navigationService;

    public ActivitiesPage()
    {
        InitializeComponent();
        _viewModel = ResolveRequiredService<ActivitiesViewModel>();
        _navigationService = ResolveRequiredService<IAppNavigationService>();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadActivitiesAsync();
    }

    private async void OnFilterChanged(object? sender, EventArgs e)
    {
        await _viewModel.ApplyFiltersAsync();
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        await _navigationService.OpenActivityEditorAsync();
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not Guid activityId)
        {
            return;
        }

        await _navigationService.OpenActivityEditorAsync(activityId);
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not Guid activityId)
        {
            return;
        }

        var shouldDelete = await DisplayAlertAsync(
            "Delete activity",
            "Do you really want to delete this activity?",
            "Delete",
            "Cancel");
        if (!shouldDelete)
        {
            return;
        }

        await _viewModel.DeleteActivityAsync(activityId);
    }

    private static T ResolveRequiredService<T>() where T : notnull
    {
        var services = Application.Current?.Handler?.MauiContext?.Services
            ?? throw new InvalidOperationException("Service provider is not available.");
        return services.GetRequiredService<T>();
    }
}
