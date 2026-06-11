using Microsoft.Extensions.DependencyInjection;
using TrailRunLogger.ViewModels;

namespace TrailRunLogger.Views;

public partial class StatsPage : ContentPage
{
    private readonly StatsViewModel _viewModel;

    public StatsPage()
    {
        InitializeComponent();
        _viewModel = ResolveRequiredService<StatsViewModel>();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadStatsAsync();
    }

    private static T ResolveRequiredService<T>() where T : notnull
    {
        var services = Application.Current?.Handler?.MauiContext?.Services
            ?? throw new InvalidOperationException("Service provider is not available.");
        return services.GetRequiredService<T>();
    }
}
