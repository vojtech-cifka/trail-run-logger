using Microsoft.Extensions.DependencyInjection;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger;

public partial class AppShell : Shell
{
    private bool _loginNavigationQueued;

    public AppShell()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (_loginNavigationQueued)
        {
            return;
        }

        _loginNavigationQueued = true;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), async () =>
        {
            try
            {
                await ShowLoginIfNeededAsync();
            }
            finally
            {
                _loginNavigationQueued = false;
            }
        });
    }

    private static async Task ShowLoginIfNeededAsync()
    {
        var services = Application.Current?.Handler?.MauiContext?.Services
            ?? throw new InvalidOperationException("Service provider is not available.");

        var sessionState = services.GetRequiredService<ISessionState>();
        if (sessionState.CurrentUser is null)
        {
            var navigationService = services.GetRequiredService<IAppNavigationService>();
            await navigationService.ShowLoginAsync();
        }
    }
}
