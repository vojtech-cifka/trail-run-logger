using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TrailRunLogger.Models;
using TrailRunLogger.Models.Enums;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.ViewModels;

public partial class ActivitiesViewModel : ObservableObject
{
    private static readonly Tag AllTagsSentinel = new() { Id = Guid.Empty, Name = "All tags" };

    private readonly IActivityService _activityService;
    private readonly ITagService _tagService;

    public ObservableCollection<string> YearOptions { get; } = new() { "All years" };
    public IReadOnlyList<string> MonthOptions { get; } = new[]
    {
        "All months",
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    };
    public IReadOnlyList<string> TypeOptions { get; } = new[] { "All types", "Run", "Hike", "Race" };
    public ObservableCollection<Tag> TagOptions { get; } = new() { AllTagsSentinel };
    public ObservableCollection<Activity> Activities { get; } = new();

    [ObservableProperty]
    private string _title = "Activities";

    [ObservableProperty]
    private string _selectedYear = "All years";

    [ObservableProperty]
    private string _selectedMonth = "All months";

    [ObservableProperty]
    private string _selectedType = "All types";

    [ObservableProperty]
    private Tag _selectedTag = AllTagsSentinel;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public ActivitiesViewModel(IActivityService activityService, ITagService tagService)
    {
        _activityService = activityService;
        _tagService = tagService;
    }

    public async Task LoadActivitiesAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var allActivities = await _activityService.GetActivitiesAsync(
                null,
                null,
                null,
                null,
                cancellationToken);
            UpdateYearOptions(allActivities);
            await UpdateTagOptionsAsync(cancellationToken);

            await LoadFilteredActivitiesAsync(cancellationToken);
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

    public async Task ApplyFiltersAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            await LoadFilteredActivitiesAsync(cancellationToken);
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

    public async Task DeleteActivityAsync(Guid activityId, CancellationToken cancellationToken = default)
    {
        await _activityService.DeleteActivityAsync(activityId, cancellationToken);
        await LoadActivitiesAsync(cancellationToken);
    }

    private int? ParseYearFilter()
    {
        if (string.Equals(SelectedYear, "All years", StringComparison.Ordinal))
        {
            return null;
        }

        return int.TryParse(SelectedYear, out var year) ? year : null;
    }

    private int? ParseMonthFilter()
    {
        if (string.Equals(SelectedMonth, "All months", StringComparison.Ordinal))
        {
            return null;
        }

        var monthIndex = MonthOptions.ToList().IndexOf(SelectedMonth);
        return monthIndex > 0 ? monthIndex : null;
    }

    private ActivityType? ParseTypeFilter()
    {
        if (string.Equals(SelectedType, "All types", StringComparison.Ordinal))
        {
            return null;
        }

        return Enum.TryParse<ActivityType>(SelectedType, out var value) ? value : null;
    }

    private Guid? ParseTagFilter() =>
        SelectedTag is null || SelectedTag.Id == Guid.Empty ? null : SelectedTag.Id;

    private async Task LoadFilteredActivitiesAsync(CancellationToken cancellationToken)
    {
        var activities = await _activityService.GetActivitiesAsync(
            ParseYearFilter(),
            ParseMonthFilter(),
            ParseTypeFilter(),
            ParseTagFilter(),
            cancellationToken);

        Activities.Clear();
        foreach (var activity in activities)
        {
            Activities.Add(activity);
        }
    }

    private async Task UpdateTagOptionsAsync(CancellationToken cancellationToken)
    {
        var tags = await _tagService.GetTagsAsync(cancellationToken);
        var previousId = SelectedTag?.Id ?? Guid.Empty;

        TagOptions.Clear();
        TagOptions.Add(AllTagsSentinel);
        foreach (var tag in tags)
        {
            TagOptions.Add(tag);
        }

        SelectedTag = TagOptions.FirstOrDefault(t => t.Id == previousId) ?? AllTagsSentinel;
    }

    private void UpdateYearOptions(IReadOnlyCollection<Activity> activities)
    {
        var years = activities
            .Select(a => a.Date.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .Select(y => y.ToString())
            .ToList();

        YearOptions.Clear();
        YearOptions.Add("All years");
        foreach (var year in years)
        {
            YearOptions.Add(year);
        }

        if (!YearOptions.Contains(SelectedYear))
        {
            SelectedYear = "All years";
        }
    }
}
