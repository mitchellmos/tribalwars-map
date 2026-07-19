using System.Net;
using System.Text;
using TWAUMM.Utility;
using Xunit;

namespace TWAUMM.Tests;

public sealed class WorldRegistryClientTests
{
    private static readonly Uri RegistryUri = new("https://config.example/worlds.json");

    [Fact]
    public async Task LoadAsync_LoadsWorldsAndDurationSettings()
    {
        var client = CreateClient(ValidRegistry(
            secondWorld: """
                ,
                {
                  "id": "nl99",
                  "name": "Nederland 99",
                  "url": "https://nl99.tribalwars.nl/",
                  "market": "nl",
                  "category": "regular",
                  "startsAt": "2026-07-18T12:00:00+02:00",
                  "durationDays": 7
                }
                """));

        var registry = await client.LoadAsync(RegistryUri);

        Assert.Equal((uint)2, registry.DefaultDurationDays);
        Assert.Equal(2, registry.Worlds.Count);
        Assert.Null(registry.Worlds[0].DurationDays);
        Assert.Equal("regular", registry.Worlds[0].Category);
        Assert.Equal((uint)7, registry.Worlds[1].DurationDays);
        Assert.Equal("https://nl99.tribalwars.nl", registry.Worlds[1].BaseUrl);
    }

    [Fact]
    public async Task GetActiveWorlds_IncludesAllMarketsAtOrBeforeStartTime()
    {
        var client = CreateClient(ValidRegistry(
            firstStart: "2026-07-18T10:00:00Z",
            secondWorld: """
                ,
                {
                  "id": "de200",
                  "name": "Deutschland 200",
                  "url": "https://de200.die-staemme.de",
                  "market": "de",
                  "category": "regular",
                  "startsAt": "2026-07-18T10:00:00Z"
                }
                """));
        var registry = await client.LoadAsync(RegistryUri);

        var activeWorlds = registry.GetActiveWorlds(DateTimeOffset.Parse("2026-07-18T10:00:00Z"));

        Assert.Equal(["en156", "de200"], activeWorlds.Select(world => world.Id));
    }

    [Fact]
    public async Task GetActiveWorlds_ExcludesFutureWorlds()
    {
        var client = CreateClient(ValidRegistry(firstStart: "2026-07-18T10:00:01Z"));
        var registry = await client.LoadAsync(RegistryUri);

        var activeWorlds = registry.GetActiveWorlds(DateTimeOffset.Parse("2026-07-18T10:00:00Z"));

        Assert.Empty(activeWorlds);
    }

    [Fact]
    public async Task LoadAsync_PropagatesHttpFailure()
    {
        var handler = new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var client = new WorldRegistryClient(new HttpClient(handler));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.LoadAsync(RegistryUri));
    }

    [Fact]
    public async Task LoadAsync_PropagatesNetworkFailure()
    {
        var handler = new StubHttpMessageHandler(_ =>
            throw new HttpRequestException("Network unavailable"));
        var client = new WorldRegistryClient(new HttpClient(handler));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.LoadAsync(RegistryUri));
    }

    [Fact]
    public async Task LoadAsync_RejectsMalformedJson()
    {
        var client = CreateClient("{not-json");

        await Assert.ThrowsAsync<InvalidDataException>(() => client.LoadAsync(RegistryUri));
    }

    public static TheoryData<string> InvalidRegistries => new()
    {
        ValidRegistry().Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2"),
        ValidRegistry().Replace("\"defaultDurationDays\": 2", "\"defaultDurationDays\": 0"),
        """
        {
          "schemaVersion": 1,
          "defaultDurationDays": 2,
          "worlds": []
        }
        """,
        ValidRegistry().Replace("\"id\": \"en156\"", "\"id\": \"invalid\""),
        ValidRegistry().Replace("\"name\": \"World 156\"", "\"name\": \"\""),
        ValidRegistry().Replace("https://en156.tribalwars.net", "ftp://en156.tribalwars.net"),
        ValidRegistry().Replace("\"market\": \"en\"", "\"market\": \"EN\""),
        ValidRegistry().Replace("\"category\": \"regular\"", "\"category\": \"\""),
        ValidRegistry().Replace("\"startsAt\": \"2026-06-17T09:00:00Z\"", "\"startsAt\": null"),
        ValidRegistry().Replace("\n      \"startsAt\": \"2026-06-17T09:00:00Z\"", ""),
        ValidRegistry().Replace("2026-06-17T09:00:00Z", "2026-06-17T09:00:00"),
        ValidRegistry().Replace("2026-06-17T09:00:00Z", "2026-06-17 09:00:00Z"),
        ValidRegistry().Replace("\n    }", ",\n      \"unexpected\": true\n    }"),
        ValidRegistry(secondWorld: "," + WorldJson())
    };

    [Theory]
    [MemberData(nameof(InvalidRegistries))]
    public async Task LoadAsync_RejectsInvalidRegistry(string json)
    {
        var client = CreateClient(json);

        await Assert.ThrowsAsync<InvalidDataException>(() => client.LoadAsync(RegistryUri));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public async Task LoadAsync_RejectsInvalidWorldDuration(uint durationDays)
    {
        var json = ValidRegistry().Replace(
            "\"startsAt\": \"2026-06-17T09:00:00Z\"",
            $"\"startsAt\": \"2026-06-17T09:00:00Z\",\n      \"durationDays\": {durationDays}");
        var client = CreateClient(json);

        await Assert.ThrowsAsync<InvalidDataException>(() => client.LoadAsync(RegistryUri));
    }

    private static WorldRegistryClient CreateClient(string json)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        return new WorldRegistryClient(new HttpClient(handler));
    }

    private static string ValidRegistry(
        string firstStart = "2026-06-17T09:00:00Z",
        string secondWorld = "")
    {
        return $$"""
            {
              "schemaVersion": 1,
              "defaultDurationDays": 2,
              "worlds": [
                {
                  "id": "en156",
                  "name": "World 156",
                  "url": "https://en156.tribalwars.net",
                  "market": "en",
                  "category": "regular",
                  "startsAt": "{{firstStart}}"
                }{{secondWorld}}
              ]
            }
            """;
    }

    private static string WorldJson()
    {
        return """
            {
              "id": "en156",
              "name": "World 156",
              "url": "https://en156.tribalwars.net",
              "market": "en",
              "category": "regular",
              "startsAt": "2026-06-17T09:00:00Z"
            }
            """;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}
