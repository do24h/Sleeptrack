using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;

namespace Sleeptrack_SaaS.Services;

public record TimeZoneOption(string Id, string DisplayName, TimeSpan BaseUtcOffset)
{
    public string CityName
    {
        get
        {
            if (Id == "America/Toronto") return "Montréal / Toronto";
            if (Id == "America/Halifax") return "Halifax";
            if (Id == "America/Vancouver") return "Vancouver";
            if (Id == "Europe/Paris") return "Paris";
            var city = Id[(Id.LastIndexOf('/') + 1)..].Replace('_', ' ');
            return city == "UTC" ? "UTC" : city;
        }
    }
    public string Label =>
        $"(UTC{(BaseUtcOffset < TimeSpan.Zero ? "−" : "+")}{BaseUtcOffset:hh\\:mm}) {CityName} · {Id}";
}

public interface IUserClock
{
    Task<TimeZoneInfo> GetTimeZoneAsync(CancellationToken ct = default);

    Task<DateTime> TodayAsync(CancellationToken ct = default);

    Task<DateTime> ToUserTimeAsync(DateTime utc, CancellationToken ct = default);
}

public class UserClock(ICurrentUser currentUser, AppDbContext db) : IUserClock
{
    private TimeZoneInfo? _cached;

    public async Task<TimeZoneInfo> GetTimeZoneAsync(CancellationToken ct = default)
    {
        if (_cached is not null) return _cached;

        var userId = await currentUser.GetUserIdAsync(ct);
        var id = await db.Users.Where(u => u.Id == userId)
            .Select(u => u.Timezone)
            .FirstOrDefaultAsync(ct);

        return _cached = TimeZones.Find(id) ?? TimeZoneInfo.Utc;
    }

    public async Task<DateTime> TodayAsync(CancellationToken ct = default)
    {
        var zone = await GetTimeZoneAsync(ct);
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
    }

    public async Task<DateTime> ToUserTimeAsync(DateTime utc, CancellationToken ct = default)
    {
        var zone = await GetTimeZoneAsync(ct);
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
    }
}

public static class TimeZones
{
    private static IReadOnlyList<TimeZoneOption>? _all;

    public const string Default = "America/Toronto";

    public static IReadOnlyList<TimeZoneOption> All => _all ??= Build();

    public static TimeZoneInfo? Find(string? ianaId)
    {
        if (string.IsNullOrWhiteSpace(ianaId)) return null;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(ianaId);
        }
        catch (TimeZoneNotFoundException)
        {
            return null;
        }
        catch (InvalidTimeZoneException)
        {
            return null;
        }
    }

    public static bool IsValid(string? ianaId) => Find(ianaId) is not null;

    private static List<TimeZoneOption> Build()
    {
        var list = new List<TimeZoneOption>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var zone in TimeZoneInfo.GetSystemTimeZones())
        {
            var id = zone.HasIanaId
                ? zone.Id
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var iana) ? iana : null;

            if (id is null || !seen.Add(id)) continue;
            list.Add(new TimeZoneOption(id, zone.DisplayName, zone.BaseUtcOffset));
        }

        // Windows exposes a smaller set of native IDs than the IANA database.
        // Keep the common Canadian choices available even when not emitted by
        // the host OS's timezone list.
        foreach (var id in new[] { "America/Toronto", "America/Halifax", "America/Vancouver", "Europe/Paris", "UTC" })
        {
            var zone = Find(id);
            if (zone is null && TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId))
                zone = Find(windowsId);
            if (!seen.Add(id) || zone is null) continue;
            list.Add(new TimeZoneOption(id, zone.DisplayName, zone.BaseUtcOffset));
        }

        return list
            .OrderBy(z => z.BaseUtcOffset)
            .ThenBy(z => z.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
