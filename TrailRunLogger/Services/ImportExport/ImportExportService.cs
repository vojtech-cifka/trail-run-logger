using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CsvHelper;
using TrailRunLogger.Models;
using TrailRunLogger.Models.Enums;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.Services.ImportExport;

public sealed class ImportExportService : IImportExportService
{
    private static readonly JsonSerializerOptions PortableJsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly IJsonStorageService _storageService;
    private readonly ISessionState _sessionState;

    public ImportExportService(IJsonStorageService storageService, ISessionState sessionState)
    {
        _storageService = storageService;
        _sessionState = sessionState;
    }

    public async Task<ActivityExportData> ExportActivitiesAsync(ExportFormat format, CancellationToken cancellationToken = default)
    {
        var currentUser = GetRequiredCurrentUser();
        var activities = (await _storageService.LoadActivitiesAsync(cancellationToken))
            .Where(a => a.UserId == currentUser.Id)
            .OrderByDescending(a => a.Date)
            .ToList();

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        var extension = format == ExportFormat.Json ? "json" : "csv";
        var fileName = $"activities-{timestamp}.{extension}";

        await using var stream = new MemoryStream();

        switch (format)
        {
            case ExportFormat.Json:
                await ExportJsonAsync(stream, activities, cancellationToken);
                break;
            case ExportFormat.Csv:
                await ExportCsvAsync(stream, activities, cancellationToken);
                break;
            default:
                throw new InvalidOperationException($"Unsupported export format: {format}.");
        }

        return new ActivityExportData(fileName, stream.ToArray());
    }

    public async Task<int> ImportActivitiesAsync(string filePath, ExportFormat format, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Import file does not exist.", filePath);
        }

        var currentUser = GetRequiredCurrentUser();
        List<Activity> importedActivities = format switch
        {
            ExportFormat.Json => await ImportJsonAsync(filePath, currentUser.Id, cancellationToken),
            ExportFormat.Csv => await ImportCsvAsync(filePath, currentUser.Id, cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported import format: {format}.")
        };

        await _storageService.UpdateActivitiesAsync(activities =>
        {
            activities.AddRange(importedActivities);
            return true;
        }, cancellationToken);

        return importedActivities.Count;
    }

    private async Task ExportJsonAsync(Stream stream, IReadOnlyCollection<Activity> activities, CancellationToken cancellationToken)
    {
        var currentUser = GetRequiredCurrentUser();
        var tags = (await _storageService.LoadTagsAsync(cancellationToken))
            .Where(t => t.UserId == currentUser.Id)
            .ToDictionary(t => t.Id, t => t.Name);

        var records = activities.Select(activity => new JsonActivityRecord
        {
            Date = activity.Date,
            Name = activity.Name,
            Type = activity.Type,
            DistanceKm = activity.DistanceKm,
            ElevationGainM = activity.ElevationGainM,
            DurationMinutes = Math.Max(0, (int)activity.Duration.TotalMinutes),
            EffortRating = activity.EffortRating,
            Notes = activity.Notes,
            Tags = activity.TagIds
                .Where(tags.ContainsKey)
                .Select(tagId => tags[tagId])
                .ToList(),
            LocationName = activity.LocationName,
            StartLatitude = activity.StartLatitude,
            StartLongitude = activity.StartLongitude,
            Weather = activity.Weather,
        }).ToList();

        await JsonSerializer.SerializeAsync(stream, records, PortableJsonOptions, cancellationToken);
    }

    private async Task ExportCsvAsync(Stream stream, IReadOnlyCollection<Activity> activities, CancellationToken cancellationToken)
    {
        var currentUser = GetRequiredCurrentUser();
        var tags = (await _storageService.LoadTagsAsync(cancellationToken))
            .Where(t => t.UserId == currentUser.Id)
            .ToDictionary(t => t.Id, t => t.Name);

        await using var writer = new StreamWriter(stream, leaveOpen: true);
        await using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        var records = activities.Select(activity => new CsvActivityRecord
        {
            Date = activity.Date.ToString("yyyy-MM-dd"),
            Name = activity.Name,
            Type = activity.Type.ToString(),
            DistanceKm = activity.DistanceKm,
            ElevationGainM = activity.ElevationGainM,
            DurationMinutes = (int)activity.Duration.TotalMinutes,
            EffortRating = activity.EffortRating.ToString(),
            Notes = activity.Notes,
            Tags = string.Join(";", activity.TagIds
                .Where(tags.ContainsKey)
                .Select(tagId => tags[tagId])),
        }).ToList();

        await csv.WriteRecordsAsync(records, cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }

    private async Task<List<Activity>> ImportJsonAsync(string filePath, Guid currentUserId, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var usesPortableFormat = await UsesPortableJsonFormatAsync(stream, cancellationToken);
        stream.Position = 0;

        if (usesPortableFormat)
        {
            var jsonRecords = await JsonSerializer.DeserializeAsync<List<JsonActivityRecord>>(
                    stream,
                    PortableJsonOptions,
                    cancellationToken)
                ?? new List<JsonActivityRecord>();
            return await _storageService.UpdateTagsAsync(tags =>
            {
                var userTags = tags.Where(t => t.UserId == currentUserId).ToList();
                var userTagMap = userTags.ToDictionary(t => t.Name, t => t, StringComparer.OrdinalIgnoreCase);

                return jsonRecords.Select(record => new Activity
                {
                    Id = Guid.NewGuid(),
                    UserId = currentUserId,
                    Date = record.Date,
                    Name = record.Name,
                    Type = record.Type,
                    DistanceKm = record.DistanceKm,
                    ElevationGainM = record.ElevationGainM,
                    Duration = TimeSpan.FromMinutes(Math.Max(0, record.DurationMinutes)),
                    EffortRating = record.EffortRating,
                    Notes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes,
                    TagIds = ResolveTagIds(record.Tags, currentUserId, tags, userTagMap),
                    LocationName = record.LocationName,
                    StartLatitude = record.StartLatitude,
                    StartLongitude = record.StartLongitude,
                    Weather = record.Weather,
                }).ToList();
            }, cancellationToken);
        }

        var activities = await JsonSerializer.DeserializeAsync<List<Activity>>(stream, cancellationToken: cancellationToken)
            ?? new List<Activity>();

        return activities.Select(activity => CloneForImport(activity, currentUserId)).ToList();
    }

    private async Task<List<Activity>> ImportCsvAsync(string filePath, Guid currentUserId, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
        var records = csv.GetRecords<CsvActivityRecord>().ToList();

        return await _storageService.UpdateTagsAsync(tags =>
        {
            var userTags = tags.Where(t => t.UserId == currentUserId).ToList();
            var userTagMap = userTags.ToDictionary(t => t.Name, t => t, StringComparer.OrdinalIgnoreCase);
            var importedActivities = new List<Activity>();

            foreach (var record in records)
            {
                if (!DateOnly.TryParse(record.Date, out var date))
                {
                    throw new InvalidOperationException($"Invalid date in CSV record: {record.Date}");
                }

                if (!Enum.TryParse<ActivityType>(record.Type, true, out var type))
                {
                    throw new InvalidOperationException($"Invalid activity type in CSV record: {record.Type}");
                }

                if (!Enum.TryParse<EffortRating>(record.EffortRating, true, out var effortRating))
                {
                    throw new InvalidOperationException($"Invalid effort rating in CSV record: {record.EffortRating}");
                }

                var tagIds = ResolveTagIds(SplitTagNames(record.Tags), currentUserId, tags, userTagMap);

                importedActivities.Add(new Activity
                {
                    Id = Guid.NewGuid(),
                    UserId = currentUserId,
                    Date = date,
                    Name = record.Name,
                    Type = type,
                    DistanceKm = record.DistanceKm,
                    ElevationGainM = record.ElevationGainM,
                    Duration = TimeSpan.FromMinutes(Math.Max(0, record.DurationMinutes)),
                    EffortRating = effortRating,
                    Notes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes,
                    TagIds = tagIds,
                });
            }

            return importedActivities;
        }, cancellationToken);
    }

    private static Activity CloneForImport(Activity activity, Guid currentUserId) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = currentUserId,
            Date = activity.Date,
            Name = activity.Name,
            Type = activity.Type,
            DistanceKm = activity.DistanceKm,
            ElevationGainM = activity.ElevationGainM,
            Duration = activity.Duration,
            EffortRating = activity.EffortRating,
            Notes = activity.Notes,
            TagIds = activity.TagIds.ToList(),
            LocationName = activity.LocationName,
            StartLatitude = activity.StartLatitude,
            StartLongitude = activity.StartLongitude,
            Weather = activity.Weather,
        };

    private static List<Guid> ResolveTagIds(
        IEnumerable<string> tagNames,
        Guid currentUserId,
        List<Tag> allTags,
        IDictionary<string, Tag> userTagMap)
    {
        var result = new List<Guid>();
        foreach (var tagName in tagNames.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!userTagMap.TryGetValue(tagName, out var existingTag))
            {
                existingTag = new Tag
                {
                    Id = Guid.NewGuid(),
                    UserId = currentUserId,
                    Name = tagName,
                };
                allTags.Add(existingTag);
                userTagMap[tagName] = existingTag;
            }

            result.Add(existingTag.Id);
        }

        return result;
    }

    private static IEnumerable<string> SplitTagNames(string? tagsCell) =>
        string.IsNullOrWhiteSpace(tagsCell)
            ? Enumerable.Empty<string>()
            : tagsCell.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static async Task<bool> UsesPortableJsonFormatAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return true;
        }

        if (document.RootElement.GetArrayLength() == 0)
        {
            return false;
        }

        var firstRecord = document.RootElement[0];
        return firstRecord.TryGetProperty(nameof(JsonActivityRecord.DurationMinutes), out _) ||
            firstRecord.TryGetProperty(nameof(JsonActivityRecord.Tags), out _);
    }

    private User GetRequiredCurrentUser() =>
        _sessionState.CurrentUser ?? throw new InvalidOperationException("User is not logged in.");
}
