using Microsoft.Extensions.DependencyInjection;
using TrailRunLogger.ViewModels;

namespace TrailRunLogger.Views;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage()
    {
        InitializeComponent();
        _viewModel = ResolveRequiredService<SettingsViewModel>();
        BindingContext = _viewModel;
    }

    private static T ResolveRequiredService<T>() where T : notnull
    {
        var services = Application.Current?.Handler?.MauiContext?.Services
            ?? throw new InvalidOperationException("Service provider is not available.");
        return services.GetRequiredService<T>();
    }
}
