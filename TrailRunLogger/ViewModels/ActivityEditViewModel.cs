using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TrailRunLogger.Models;
using TrailRunLogger.Models.Enums;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.ViewModels;

public partial class ActivityEditViewModel : ObservableObject
{
    private readonly IActivityService _activityService;
    private readonly ITagService _tagService;
    private readonly IActivityComparisonService _activityComparisonService;
    private Activity? _existingActivity;

    [ObservableProperty]
    private Guid? _activityId;

    [ObservableProperty]
    private string _title = "New Activity";

    [ObservableProperty]
    private DateTime _activityDate = DateTime.Today;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private ActivityType _selectedType = ActivityType.Run;

    [ObservableProperty]
    private string _distanceKm = string.Empty;

    [ObservableProperty]
    private string _elevationGainM = string.Empty;

    [ObservableProperty]
    private string _durationMinutes = string.Empty;

    [ObservableProperty]
    private EffortRating _selectedEffortRating = EffortRating.Medium;

    [ObservableProperty]
    private string? _notes;

    [ObservableProperty]
    private string? _locationName;

    [ObservableProperty]
    private string? _startLatitude;

    [ObservableProperty]
    private string? _startLongitude;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isNotBusy = true;

    [ObservableProperty]
    private bool _hasSimilarActivities;

    [ObservableProperty]
    private bool _showComparisonSection;

    [ObservableProperty]
    private string _similarActivitiesTitle = "Similar activities";

    public IReadOnlyList<ActivityType> ActivityTypes { get; } = Enum.GetValues<ActivityType>();
    public IReadOnlyList<EffortRating> EffortRatings { get; } = Enum.GetValues<EffortRating>();
    public ObservableCollection<TagSelectionItemViewModel> AvailableTags { get; } = new();
    public ObservableCollection<ActivityComparison> SimilarActivities { get; } = new();

    public ActivityEditViewModel(
        IActivityService activityService,
        ITagService tagService,
        IActivityComparisonService activityComparisonService)
    {
        _activityService = activityService;
        _tagService = tagService;
        _activityComparisonService = activityComparisonService;
    }

    public async Task InitializeAsync(Guid? activityId, CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            ActivityId = activityId;
            if (!activityId.HasValue)
            {
                _existingActivity = null;
                Title = "New Activity";
                ActivityDate = DateTime.Today;
                Name = string.Empty;
                SelectedType = ActivityType.Run;
                DistanceKm = string.Empty;
                ElevationGainM = string.Empty;
                DurationMinutes = string.Empty;
                SelectedEffortRating = EffortRating.Medium;
                Notes = string.Empty;
                LocationName = string.Empty;
                StartLatitude = string.Empty;
                StartLongitude = string.Empty;
                SimilarActivities.Clear();
                HasSimilarActivities = false;
                ShowComparisonSection = false;
                await LoadAvailableTagsAsync(null, cancellationToken);
                return;
            }

            var activity = await _activityService.GetActivityByIdAsync(activityId.Value, cancellationToken)
                ?? throw new InvalidOperationException("Activity not found.");
            _existingActivity = activity;

            Title = "Edit Activity";
            ActivityDate = activity.Date.ToDateTime(TimeOnly.MinValue);
            Name = activity.Name;
            SelectedType = activity.Type;
            DistanceKm = activity.DistanceKm.ToString("0.##");
            ElevationGainM = activity.ElevationGainM.ToString();
            DurationMinutes = Math.Max(0, (int)activity.Duration.TotalMinutes).ToString();
            SelectedEffortRating = activity.EffortRating;
            Notes = activity.Notes ?? string.Empty;
            LocationName = activity.LocationName ?? string.Empty;
            StartLatitude = activity.StartLatitude?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            StartLongitude = activity.StartLongitude?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            await LoadAvailableTagsAsync(activity.TagIds, cancellationToken);
            await LoadSimilarActivitiesAsync(activity.Id, cancellationToken);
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

    public async Task<bool> SaveAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var normalizedName = Name.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                throw new InvalidOperationException("Activity name is required.");
            }

            if (!double.TryParse(DistanceKm, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedDistance) ||
                parsedDistance <= 0)
            {
                throw new InvalidOperationException("Distance must be greater than 0.");
            }

            var parsedElevation = 0;
            if (!string.IsNullOrWhiteSpace(ElevationGainM) &&
                (!int.TryParse(ElevationGainM, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedElevation) ||
                    parsedElevation < 0))
            {
                throw new InvalidOperationException("Elevation gain must be a non-negative integer.");
            }

            if (!int.TryParse(DurationMinutes, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedDurationMinutes) ||
                parsedDurationMinutes <= 0)
            {
                throw new InvalidOperationException("Duration must be greater than 0 minutes.");
            }

            var activity = new Activity
            {
                Id = ActivityId ?? Guid.Empty,
                Date = DateOnly.FromDateTime(ActivityDate),
                Name = normalizedName,
                Type = SelectedType,
                DistanceKm = parsedDistance,
                ElevationGainM = parsedElevation,
                Duration = TimeSpan.FromMinutes(parsedDurationMinutes),
                EffortRating = SelectedEffortRating,
                Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
                TagIds = GetSelectedTagIds().ToList(),
                LocationName = string.IsNullOrWhiteSpace(LocationName) ? null : LocationName.Trim(),
                StartLatitude = ParseNullableCoordinate(StartLatitude, "Latitude"),
                StartLongitude = ParseNullableCoordinate(StartLongitude, "Longitude"),
            };

            if (ActivityId.HasValue)
            {
                var existingActivity = _existingActivity
                    ?? await _activityService.GetActivityByIdAsync(ActivityId.Value, cancellationToken)
                    ?? throw new InvalidOperationException("Activity not found.");

                activity.Weather = existingActivity.Weather;

                await _activityService.UpdateActivityAsync(activity, cancellationToken);
                _existingActivity = activity;
            }
            else
            {
                _existingActivity = await _activityService.CreateActivityAsync(activity, cancellationToken);
            }

            return true;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadAvailableTagsAsync(IReadOnlyCollection<Guid>? selectedTagIds, CancellationToken cancellationToken)
    {
        var tags = await _tagService.GetTagsAsync(cancellationToken);
        var selectedSet = selectedTagIds is null ? new HashSet<Guid>() : selectedTagIds.ToHashSet();

        AvailableTags.Clear();
        foreach (var tag in tags)
        {
            AvailableTags.Add(new TagSelectionItemViewModel
            {
                Id = tag.Id,
                Name = tag.Name,
                IsSelected = selectedSet.Contains(tag.Id),
            });
        }
    }

    private IEnumerable<Guid> GetSelectedTagIds() =>
        AvailableTags.Where(t => t.IsSelected).Select(t => t.Id);

    private async Task LoadSimilarActivitiesAsync(Guid activityId, CancellationToken cancellationToken)
    {
        var comparisons = await _activityComparisonService.GetSimilarActivitiesAsync(activityId, cancellationToken: cancellationToken);

        SimilarActivities.Clear();
        foreach (var comparison in comparisons)
        {
            SimilarActivities.Add(comparison);
        }

        HasSimilarActivities = SimilarActivities.Count > 0;
        ShowComparisonSection = true;
        SimilarActivitiesTitle = HasSimilarActivities
            ? $"Similar activities ({SimilarActivities.Count})"
            : "No similar activities yet";
    }

    partial void OnIsBusyChanged(bool value)
    {
        IsNotBusy = !value;
    }

    private static double? ParseNullableCoordinate(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new InvalidOperationException($"{fieldName} must be a valid decimal number.");
        }

        if (fieldName == "Latitude" && (parsed < -90 || parsed > 90))
        {
            throw new InvalidOperationException("Latitude must be between -90 and 90.");
        }

        if (fieldName == "Longitude" && (parsed < -180 || parsed > 180))
        {
            throw new InvalidOperationException("Longitude must be between -180 and 180.");
        }

        return parsed;
    }
}
