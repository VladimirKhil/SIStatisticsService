using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SIStatisticsService.Contract.Models;
using SIStatisticsService.Services;
using System.Net;
using System.Net.Http.Json;

namespace SIStatisticsService.UnitTests.Services;

internal sealed class StatisticsCachePolicyTests
{
    [Test]
    public async Task StatisticsCache_UsesRoundedBoundsForFilteringAndCacheKeys()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseKestrel().UseUrls("http://127.0.0.1:0");
        builder.Services.AddOutputCache(options => options.AddPolicy("Statistics", policy =>
            policy.AddPolicy<StatisticsCachePolicy>().Expire(TimeSpan.FromMinutes(10)).SetVaryByQuery("*"),
            excludeDefaultPolicy: true));

        await using var app = builder.Build();
        app.UseOutputCache();
        var calls = 0;
        app.MapGet("/stats", ([AsParameters] StatisticFilter filter) =>
            new Response(filter.From, filter.To, Interlocked.Increment(ref calls))).CacheOutput("Statistics");
        await app.StartAsync();

        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var client = new HttpClient { BaseAddress = new Uri(address) };

        var first = await client.GetFromJsonAsync<Response>(
            "/stats?platform=Local&from=2025-01-01T10:29:59Z&to=2025-01-01T12:30:00Z&count=1");
        var same = await client.GetFromJsonAsync<Response>(
            "/stats?platform=Local&from=2025-01-01T12:10:00%2B02:00&to=2025-01-01T12:45:00Z&count=1");
        var noOffsets = await client.GetFromJsonAsync<Response>(
            "/stats?platform=Local&from=2025-01-01T10:10:00&to=2025-01-01T12:45:00&count=1");
        var differentHour = await client.GetFromJsonAsync<Response>(
            "/stats?platform=Local&from=2025-01-01T10:30:00Z&to=2025-01-01T12:45:00Z&count=1");
        var differentEndHour = await client.GetFromJsonAsync<Response>(
            "/stats?platform=Local&from=2025-01-01T10:10:00Z&to=2025-01-01T12:29:59Z&count=1");
        var differentParameter = await client.GetFromJsonAsync<Response>(
            "/stats?platform=Local&from=2025-01-01T10:10:00Z&to=2025-01-01T12:45:00Z&count=2");
        var defaults = await client.GetFromJsonAsync<Response>("/stats?platform=Local");
        var explicitDefaults = await client.GetFromJsonAsync<Response>(
            $"/stats?platform=Local&from={Uri.EscapeDataString(defaults!.From.ToString("O"))}&to={Uri.EscapeDataString(defaults.To.ToString("O"))}");
        var max = await client.GetFromJsonAsync<Response>(
            "/stats?platform=Local&from=0001-01-01T00:00:00Z&to=9999-12-31T23:59:59Z");
        var invalid = await client.GetAsync("/stats?platform=Local&from=invalid&to=2025-01-01T12:00:00Z");
        var repeated = await client.GetAsync("/stats?platform=Local&from=invalid&from=2025-01-01T10:00:00Z");

        Assert.Multiple(() =>
        {
            Assert.That(first!.From, Is.EqualTo(DateTimeOffset.Parse("2025-01-01T10:00:00Z")));
            Assert.That(first.To, Is.EqualTo(DateTimeOffset.Parse("2025-01-01T13:00:00Z")));
            Assert.That(same, Is.EqualTo(first));
            Assert.That(noOffsets, Is.EqualTo(first));
            Assert.That(differentHour!.From, Is.EqualTo(DateTimeOffset.Parse("2025-01-01T11:00:00Z")));
            Assert.That(differentHour.Call, Is.Not.EqualTo(first.Call));
            Assert.That(differentEndHour!.To, Is.EqualTo(DateTimeOffset.Parse("2025-01-01T12:00:00Z")));
            Assert.That(differentEndHour.Call, Is.Not.EqualTo(first.Call));
            Assert.That(differentParameter!.Call, Is.Not.EqualTo(first.Call));
            Assert.That(defaults!.From.Ticks % TimeSpan.TicksPerHour, Is.Zero);
            Assert.That(defaults.To - defaults.From, Is.EqualTo(TimeSpan.FromDays(1)));
            Assert.That(explicitDefaults, Is.EqualTo(defaults));
            Assert.That(max!.To, Is.EqualTo(DateTimeOffset.Parse("9999-12-31T23:00:00Z")));
            Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(repeated.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        });
    }

    private sealed record Response(DateTimeOffset From, DateTimeOffset To, int Call);
}
