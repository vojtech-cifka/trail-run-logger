using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.Activities;

public sealed class ActivityComparisonService : IActivityComparisonService
{
    private const int MinimumMatchScore = 45;

    private readonly IJsonStorageService _storageService;
    private readonly ISessionState _sessionState;

    public ActivityComparisonService(IJsonStorageService storageService, ISessionState sessionState)
    {
        _storageService = storageService;
        _sessionState = sessionState;
    }

    public async Task<List<ActivityComparison>> GetSimilarActivitiesAsync(
        Guid activityId,
        int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        var currentUser = _sessionState.CurrentUser ?? throw new InvalidOperationException("User is not logged in.");
        var activities = (await _storageService.LoadActivitiesAsync(cancellationToken))
            .Where(a => a.UserId == currentUser.Id)
            .ToList();

        var selectedActivity = activities.SingleOrDefault(a => a.Id == activityId)
            ?? throw new InvalidOperationException("Activity not found.");

        if (selectedActivity.DistanceKm <= 0)
        {
            return new List<ActivityComparison>();
        }

        return activities
            .Where(a => a.Id != selectedActivity.Id)
            .Select(candidate => BuildComparison(selectedActivity, candidate))
            .Where(comparison => comparison.MatchScore >= MinimumMatchScore)
            .OrderByDescending(comparison => comparison.MatchScore)
            .ThenByDescending(comparison => comparison.Date)
            .Take(Math.Max(1, maxResults))
            .ToList();
    }

    private static ActivityComparison BuildComparison(Activity selectedActivity, Activity candidate)
    {
        var score = 0.0;
        var reasons = new List<string>();

        if (candidate.Type == selectedActivity.Type)
        {
            score += 25;
            reasons.Add("same type");
        }

        var distanceSimilarity = CalculateRelativeSimilarity(candidate.DistanceKm, selectedActivity.DistanceKm, 0.15);
        if (distanceSimilarity > 0)
        {
            score += 30 * distanceSimilarity;
            reasons.Add(distanceSimilarity >= 0.90 ? "very similar distance" : "similar distance");
        }

        var elevationSimilarity = CalculateElevationSimilarity(candidate.ElevationGainM, selectedActivity.ElevationGainM);
        if (elevationSimilarity > 0)
        {
            score += 20 * elevationSimilarity;
            reasons.Add(elevationSimilarity >= 0.90 ? "very similar elevation" : "similar elevation");
        }

        var sharedTagCount = candidate.TagIds.Intersect(selectedActivity.TagIds).Count();
        if (sharedTagCount > 0)
        {
            var distinctTagCount = selectedActivity.TagIds.Distinct().Count();
            var tagSimilarity = distinctTagCount == 0
                ? 0
                : Math.Min(1.0, sharedTagCount / (double)distinctTagCount);
            score += 15 * tagSimilarity;
            reasons.Add(sharedTagCount == 1 ? "shared tag" : $"{sharedTagCount} shared tags");
        }

        if (!string.IsNullOrWhiteSpace(candidate.LocationName) &&
            !string.IsNullOrWhiteSpace(selectedActivity.LocationName) &&
            string.Equals(candidate.LocationName.Trim(), selectedActivity.LocationName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            score += 10;
            reasons.Add("same location");
        }

        var selectedPace = CalculatePace(selectedActivity);
        var candidatePace = CalculatePace(candidate);
        var paceDelta = candidatePace - selectedPace;
        var durationDelta = candidate.Duration - selectedActivity.Duration;

        return new ActivityComparison
        {
            ActivityId = candidate.Id,
            Date = candidate.Date,
            Name = candidate.Name,
            DistanceKm = candidate.DistanceKm,
            ElevationGainM = candidate.ElevationGainM,
            Duration = candidate.Duration,
            PaceMinutesPerKm = candidatePace,
            PaceDeltaMinutesPerKm = paceDelta,
            DurationDelta = durationDelta,
            DistanceDeltaKm = candidate.DistanceKm - selectedActivity.DistanceKm,
            ElevationDeltaM = candidate.ElevationGainM - selectedActivity.ElevationGainM,
            MatchScore = Math.Min(100, (int)Math.Round(score)),
            MatchReasons = string.Join(", ", reasons),
            Summary = BuildSummary(candidate, paceDelta, durationDelta),
            Detail = BuildDetail(candidate, selectedActivity, candidatePace),
        };
    }

    private static double CalculateRelativeSimilarity(double candidateValue, double selectedValue, double tolerance)
    {
        if (selectedValue <= 0)
        {
            return 0;
        }

        var relativeDifference = Math.Abs(candidateValue - selectedValue) / selectedValue;
        if (relativeDifference > tolerance)
        {
            return 0;
        }

        return 1 - (relativeDifference / tolerance);
    }

    private static double CalculateElevationSimilarity(int candidateElevation, int selectedElevation)
    {
        if (selectedElevation == 0)
        {
            return candidateElevation > 50 ? 0 : 1 - (candidateElevation / 50.0);
        }

        return CalculateRelativeSimilarity(candidateElevation, selectedElevation, 0.30);
    }

    private static double CalculatePace(Activity activity) =>
        activity.DistanceKm <= 0 ? 0 : activity.Duration.TotalMinutes / activity.DistanceKm;

    private static string BuildSummary(Activity candidate, double paceDelta, TimeSpan durationDelta)
    {
        var paceText = FormatPaceDelta(paceDelta);
        var durationText = FormatDurationDelta(durationDelta);
        return $"{candidate.Date:MMM d, yyyy}: {paceText}, {durationText}";
    }

    private static string BuildDetail(Activity candidate, Activity selectedActivity, double candidatePace)
    {
        var distanceDelta = candidate.DistanceKm - selectedActivity.DistanceKm;
        var elevationDelta = candidate.ElevationGainM - selectedActivity.ElevationGainM;

        return $"{candidate.DistanceKm:0.##} km, {FormatPace(candidatePace)}, " +
            $"{FormatSigned(distanceDelta, "0.##")} km, {FormatSigned(elevationDelta, "0")} m D+";
    }

    private static string FormatPace(double minutesPerKm)
    {
        if (minutesPerKm <= 0)
        {
            return "pace n/a";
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

    private static string FormatPaceDelta(double minutesPerKm)
    {
        if (Math.Abs(minutesPerKm) < 0.01)
        {
            return "same pace";
        }

        var totalSeconds = (int)Math.Round(Math.Abs(minutesPerKm) * 60);
        return minutesPerKm > 0
            ? $"{totalSeconds} sec/km slower"
            : $"{totalSeconds} sec/km faster";
    }

    private static string FormatDurationDelta(TimeSpan durationDelta)
    {
        if (durationDelta == TimeSpan.Zero)
        {
            return "same duration";
        }

        var totalMinutes = (int)Math.Round(Math.Abs(durationDelta.TotalMinutes));
        return durationDelta > TimeSpan.Zero
            ? $"{totalMinutes} min longer"
            : $"{totalMinutes} min shorter";
    }

    private static string FormatSigned(double value, string format) =>
        value >= 0 ? $"+{value.ToString(format)}" : value.ToString(format);
}
