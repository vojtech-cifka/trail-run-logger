using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microcharts;
using SkiaSharp;
using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.ViewModels;

public partial class StatsViewModel : ObservableObject
{
    private readonly IStatsService _statsService;

    public ObservableCollection<StatsBucket> MonthlyKmBuckets { get; } = new();
    public ObservableCollection<StatsBucket> WeeklyKmBuckets { get; } = new();

    [ObservableProperty]
    private string _title = "Stats";

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string _activityTotals = string.Empty;

    [ObservableProperty]
    private string _averages = string.Empty;

    [ObservableProperty]
    private string _distanceByType = string.Empty;

    [ObservableProperty]
    private string _longestRun = string.Empty;

    [ObservableProperty]
    private string _biggestElevation = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private Chart? _monthlyKmChart;

    [ObservableProperty]
    private Chart? _weeklyKmChart;

    public StatsViewModel(IStatsService statsService)
    {
        _statsService = statsService;
    }

    public async Task LoadStatsAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var stats = await _statsService.GetStatsAsync(cancellationToken);
            Summary =
                $"Total: {stats.TotalKm:0.##} km, {stats.TotalElevationGainM} m D+ | " +
                $"Week: {stats.KmThisWeek:0.##} km | Month: {stats.KmThisMonth:0.##} km | Year: {stats.KmThisYear:0.##} km";
            ActivityTotals =
                $"Activities: {stats.ActivityCount} | Time: {FormatDuration(stats.TotalDuration)}";
            Averages =
                $"Average activity: {stats.AverageDistanceKm:0.##} km | Average pace: {FormatPace(stats.AveragePaceMinutesPerKm)}";
            DistanceByType =
                $"By type: runs {stats.RunKm:0.##} km | hikes {stats.HikeKm:0.##} km | races {stats.RaceKm:0.##} km";

            LongestRun = string.IsNullOrWhiteSpace(stats.LongestRunName)
                ? "Longest run: n/a"
                : $"Longest run: {stats.LongestRunName} ({stats.LongestRunKm:0.##} km)";

            BiggestElevation = string.IsNullOrWhiteSpace(stats.BiggestElevationName)
                ? "Biggest elevation: n/a"
                : $"Biggest elevation: {stats.BiggestElevationName} ({stats.BiggestElevationGainM} m)";

            MonthlyKmBuckets.Clear();
            foreach (var bucket in stats.MonthlyKmBuckets)
            {
                MonthlyKmBuckets.Add(bucket);
            }

            WeeklyKmBuckets.Clear();
            foreach (var bucket in stats.WeeklyKmBuckets)
            {
                WeeklyKmBuckets.Add(bucket);
            }

            MonthlyKmChart = CreateBarChart(stats.MonthlyKmBuckets);
            WeeklyKmChart = CreateLineChart(stats.WeeklyKmBuckets);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static Chart CreateBarChart(IEnumerable<StatsBucket> buckets)
    {
        var entries = buckets.Select(bucket => new ChartEntry((float)bucket.Value)
        {
            Label = bucket.Label,
            ValueLabel = bucket.Value.ToString("0.##"),
            Color = SKColor.Parse("#512BD4"),
            TextColor = SKColor.Parse("#212121"),
        }).ToList();

        return new BarChart
        {
            Entries = entries,
            LabelTextSize = 24,
            ValueLabelTextSize = 24,
        };
    }

    private static Chart CreateLineChart(IEnumerable<StatsBucket> buckets)
    {
        var entries = buckets.Select(bucket => new ChartEntry((float)bucket.Value)
        {
            Label = bucket.Label,
            ValueLabel = bucket.Value.ToString("0.##"),
            Color = SKColor.Parse("#9880E5"),
            TextColor = SKColor.Parse("#212121"),
        }).ToList();

        return new LineChart
        {
            Entries = entries,
            LabelTextSize = 24,
            ValueLabelTextSize = 24,
            LineMode = LineMode.Spline,
            PointMode = PointMode.Circle,
            PointSize = 14,
            LineSize = 6,
        };
    }

    private static string FormatDuration(TimeSpan duration)
    {
        if (duration == TimeSpan.Zero)
        {
            return "0 min";
        }

        var totalHours = (int)duration.TotalHours;
        return totalHours > 0
            ? $"{totalHours} h {duration.Minutes} min"
            : $"{duration.Minutes} min";
    }

    private static string FormatPace(double minutesPerKm)
    {
        if (minutesPerKm <= 0)
        {
            return "n/a";
        }

        var minutes = (int)Math.Floor(minutesPerKm);
        var seconds = (int)Math.Round((minutesPerKm - minutes) * 60);
        if (seconds == 60)
        {
            minutes++;
            seconds = 0;
        }

        return $"{minutes}:{seconds:00} min/km";
    }
}
