using CommunityToolkit.Maui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microcharts.Maui;
using TrailRunLogger.Services.Activities;
using TrailRunLogger.Services.Abstractions;
using TrailRunLogger.Services.Auth;
using TrailRunLogger.Services.ImportExport;
using TrailRunLogger.Services.Navigation;
using TrailRunLogger.Services.Storage;
using TrailRunLogger.Services.Stats;
using TrailRunLogger.Services.Tags;
using TrailRunLogger.Services.Weather;
using TrailRunLogger.ViewModels;
using TrailRunLogger.Views;

namespace TrailRunLogger;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseMicrocharts()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services.AddSingleton<IJsonStorageService, JsonStorageService>();
        builder.Services.AddSingleton<ISessionState, SessionState>();
        builder.Services.AddSingleton<IAuthService, AuthService>();
        builder.Services.AddSingleton(new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15),
        });
        builder.Services.AddSingleton<IWeatherService, WeatherService>();
        builder.Services.AddSingleton<IActivityService, ActivityService>();
        builder.Services.AddSingleton<IActivityComparisonService, ActivityComparisonService>();
        builder.Services.AddSingleton<ITagService, TagService>();
        builder.Services.AddSingleton<IImportExportService, ImportExportService>();
        builder.Services.AddSingleton<IAppFileService, AppFileService>();
        builder.Services.AddSingleton<IAppNavigationService, AppNavigationService>();
        builder.Services.AddSingleton<IStatsService, StatsService>();
        builder.Services.AddTransient<ActivitiesViewModel>();
        builder.Services.AddTransient<ActivityEditViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<StatsViewModel>();
        builder.Services.AddTransient<TagsViewModel>();
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<RegisterViewModel>();
        builder.Services.AddTransient<ActivitiesPage>();
        builder.Services.AddTransient<ActivityEditPage>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<TagsPage>();
        builder.Services.AddTransient<StatsPage>();
        builder.Services.AddTransient<SettingsPage>();

        return builder.Build();
    }
}
