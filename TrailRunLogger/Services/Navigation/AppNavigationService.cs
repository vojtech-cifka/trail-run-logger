using Microsoft.Extensions.DependencyInjection;
using TrailRunLogger.Services.Abstractions;
using TrailRunLogger.Views;

namespace TrailRunLogger.Services.Navigation;

public sealed class AppNavigationService : IAppNavigationService
{
    private readonly IServiceProvider _serviceProvider;

    public AppNavigationService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task ShowLoginAsync()
    {
        var shell = GetShell();
        if (shell.Navigation.ModalStack.OfType<NavigationPage>().Any(page => page.RootPage is LoginPage))
        {
            return;
        }

        var loginPage = _serviceProvider.GetRequiredService<LoginPage>();
        await shell.Navigation.PushModalAsync(new NavigationPage(loginPage));
    }

    public async Task OpenRegisterAsync()
    {
        var registerPage = _serviceProvider.GetRequiredService<RegisterPage>();
        await GetAuthNavigationPage().Navigation.PushAsync(registerPage);
    }

    public async Task CloseRegisterAsync()
    {
        await GetAuthNavigationPage().Navigation.PopAsync();
    }

    public async Task CloseLoginAsync()
    {
        var page = GetCurrentPage();
        if (page.Navigation.ModalStack.Count > 0)
        {
            await page.Navigation.PopModalAsync();
        }
    }

    public async Task OpenActivityEditorAsync(Guid? activityId = null)
    {
        var page = _serviceProvider.GetRequiredService<ActivityEditPage>();
        if (activityId.HasValue)
        {
            page.SetActivityId(activityId.Value);
        }

        await GetCurrentPage().Navigation.PushAsync(page);
    }

    public async Task CloseCurrentPageAsync()
    {
        await GetCurrentPage().Navigation.PopAsync();
    }

    private static Shell GetShell() =>
        Application.Current?.Windows.FirstOrDefault()?.Page as Shell
        ?? throw new InvalidOperationException("Application shell is not available.");

    private static Page GetCurrentPage() =>
        Application.Current?.Windows.FirstOrDefault()?.Page
        ?? throw new InvalidOperationException("Application window is not available.");

    private static NavigationPage GetAuthNavigationPage() =>
        GetCurrentPage().Navigation.ModalStack.LastOrDefault() as NavigationPage
        ?? throw new InvalidOperationException("Authentication navigation page is not available.");
}
