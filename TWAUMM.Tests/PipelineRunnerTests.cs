using System.Net;
using TWAUMM.Utility;
using Xunit;

namespace TWAUMM.Tests;

public sealed class PipelineRunnerTests
{
    [Fact]
    public async Task RunAsync_ContinuesAfterFailedWorldAndAlwaysCleansUp()
    {
        var processed = new List<string>();
        var cleanupCount = 0;
        var notifier = new RecordingNotifier();
        var runner = new WorldPipelineRunner(
            (world, _) =>
            {
                processed.Add(world.Id);
                if (world.Id == "en1")
                {
                    throw new PipelineStageException("draw maps", new InvalidOperationException("broken image"));
                }

                return Task.CompletedTask;
            },
            () => cleanupCount++,
            notifier);

        var result = await runner.RunAsync(Registry(), [World("en1"), World("en2")]);

        Assert.Equal(["en1", "en2"], processed);
        Assert.Equal(2, cleanupCount);
        Assert.Equal(1, result.SuccessCount);
        var failure = Assert.Single(result.Failures);
        Assert.Equal("en1", failure.WorldId);
        Assert.Equal("draw maps", failure.Stage);
        Assert.Equal("broken image", failure.Message);
        Assert.Single(notifier.WorldFailures);
        Assert.Same(result, notifier.Summary);
    }

    [Fact]
    public async Task RunAsync_ReportsEndpointAndHttpStatusFromWrappedDownloadFailure()
    {
        const string endpoint = "https://en1.example/map/ally.txt.gz";
        var runner = new WorldPipelineRunner(
            (_, _) => throw new PipelineStageException(
                "read tribe data",
                new AggregateException(new DownloadException(
                    endpoint,
                    new HttpRequestException(
                        "Not Found",
                        inner: null,
                        HttpStatusCode.NotFound)))),
            () => { },
            new RecordingNotifier());

        var result = await runner.RunAsync(Registry(), [World("en1")]);

        var failure = Assert.Single(result.Failures);
        Assert.Equal("read tribe data", failure.Stage);
        Assert.Equal(endpoint, failure.Endpoint);
        Assert.Equal(HttpStatusCode.NotFound, failure.StatusCode);
        Assert.Equal("Not Found", failure.Message);
    }

    [Fact]
    public async Task RunAsync_NotifierFailureDoesNotStopRemainingWorlds()
    {
        var processed = new List<string>();
        var runner = new WorldPipelineRunner(
            (world, _) =>
            {
                processed.Add(world.Id);
                throw new InvalidOperationException("world failed");
            },
            () => { },
            new ThrowingNotifier());

        var result = await runner.RunAsync(Registry(), [World("en1"), World("en2")]);

        Assert.Equal(["en1", "en2"], processed);
        Assert.Equal(2, result.Failures.Count);
    }

    [Fact]
    public async Task RunAsync_UsesWorldDurationOverrideAndRegistryDefault()
    {
        var durations = new List<uint>();
        var runner = new WorldPipelineRunner(
            (_, duration) =>
            {
                durations.Add(duration);
                return Task.CompletedTask;
            },
            () => { },
            new RecordingNotifier());

        await runner.RunAsync(Registry(), [World("en1"), World("en2", 7)]);

        Assert.Equal([(uint)2, (uint)7], durations);
    }

    private static WorldRegistry Registry() => new()
    {
        SchemaVersion = 1,
        DefaultDurationDays = 2,
        Worlds = []
    };

    private static RegistryWorld World(string id, uint? duration = null) => new()
    {
        Id = id,
        Name = id,
        Url = $"https://{id}.example",
        Market = "en",
        Category = "regular",
        StartsAtValue = "2026-01-01T00:00:00Z",
        DurationDays = duration
    };

    private sealed class RecordingNotifier : IFailureNotifier
    {
        internal List<WorldFailure> WorldFailures { get; } = [];
        internal PipelineRunResult? Summary { get; private set; }

        public Task NotifyWorldFailureAsync(WorldFailure failure)
        {
            WorldFailures.Add(failure);
            return Task.CompletedTask;
        }

        public Task NotifyRunSummaryAsync(PipelineRunResult result)
        {
            Summary = result;
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingNotifier : IFailureNotifier
    {
        public Task NotifyWorldFailureAsync(WorldFailure failure) =>
            throw new InvalidOperationException("Discord unavailable");

        public Task NotifyRunSummaryAsync(PipelineRunResult result) =>
            throw new InvalidOperationException("Discord unavailable");
    }
}
