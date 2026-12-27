using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Primitives;
using System.Globalization;

namespace SIStatisticsService.Services;

internal sealed class StatisticsCachePolicy : IOutputCachePolicy
{
    public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        // These public endpoints return the same data even when a client sends credentials.
        var cacheable = HttpMethods.IsGet(context.HttpContext.Request.Method)
            && NormalizeTimeRange(context.HttpContext.Request);
        context.EnableOutputCaching = cacheable;
        context.AllowCacheLookup = cacheable;
        context.AllowCacheStorage = cacheable;
        context.AllowLocking = cacheable;
        return ValueTask.CompletedTask;
    }

    private static bool NormalizeTimeRange(HttpRequest request)
    {
        var query = new Dictionary<string, StringValues>(request.Query, StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow;

        if (!NormalizeTime(query, "from", now.AddDays(-1)) || !NormalizeTime(query, "to", now))
        {
            return false;
        }

        request.Query = new QueryCollection(query);
        return true;
    }

    private static bool NormalizeTime(Dictionary<string, StringValues> query, string key, DateTimeOffset defaultValue)
    {
        var value = defaultValue;
        if (query.TryGetValue(key, out var values)
            && (values.Count != 1
                || !DateTimeOffset.TryParse(values[0], CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out value)))
        {
            return false;
        }

        var ticks = value.UtcTicks;
        var roundedTicks = (ticks + TimeSpan.TicksPerHour / 2) / TimeSpan.TicksPerHour * TimeSpan.TicksPerHour;
        roundedTicks = Math.Min(roundedTicks, DateTimeOffset.MaxValue.Ticks / TimeSpan.TicksPerHour * TimeSpan.TicksPerHour);
        query[key] = new DateTimeOffset(roundedTicks, TimeSpan.Zero).ToString("O", CultureInfo.InvariantCulture);
        return true;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;
        if (response.StatusCode != StatusCodes.Status200OK || response.Headers.ContainsKey("Set-Cookie"))
        {
            context.AllowCacheStorage = false;
        }

        return ValueTask.CompletedTask;
    }
}
