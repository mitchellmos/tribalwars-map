using System.Net;

namespace TWAUMM.Utility;

internal sealed record WorldFailure(
    string WorldId,
    string Stage,
    string Message,
    string? Endpoint,
    HttpStatusCode? StatusCode);

internal sealed record PipelineRunResult(int SuccessCount, IReadOnlyList<WorldFailure> Failures)
{
    public bool HasFailures => Failures.Count > 0;
}

internal sealed class WorldPipelineRunner
{
    private readonly Func<RegistryWorld, uint, Task> _processWorld;
    private readonly Action _cleanup;
    private readonly IFailureNotifier _notifier;

    internal WorldPipelineRunner(
        Func<RegistryWorld, uint, Task> processWorld,
        Action cleanup,
        IFailureNotifier notifier)
    {
        _processWorld = processWorld;
        _cleanup = cleanup;
        _notifier = notifier;
    }

    internal async Task<PipelineRunResult> RunAsync(
        WorldRegistry registry,
        IReadOnlyList<RegistryWorld> worlds)
    {
        var failures = new List<WorldFailure>();
        var successCount = 0;

        foreach (var world in worlds)
        {
            try
            {
                var duration = world.DurationDays ?? registry.DefaultDurationDays;
                await _processWorld(world, duration);
                successCount++;
            }
            catch (Exception ex)
            {
                var failure = CreateFailure(world.Id, ex);
                failures.Add(failure);
                Console.Error.WriteLine(
                    $"[Pipeline] World {world.Id} failed during {failure.Stage}: {failure.Message}");
                await NotifySafelyAsync(() => _notifier.NotifyWorldFailureAsync(failure));
            }
            finally
            {
                try
                {
                    _cleanup();
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[Pipeline] Cleanup failed after world {world.Id}: {ex.Message}");
                }
            }
        }

        var result = new PipelineRunResult(successCount, failures);
        await NotifySafelyAsync(() => _notifier.NotifyRunSummaryAsync(result));
        return result;
    }

    private static WorldFailure CreateFailure(string worldId, Exception exception)
    {
        var exceptions = Flatten(exception).ToList();
        var stageException = exceptions.OfType<PipelineStageException>().FirstOrDefault();
        var downloadException = exceptions.OfType<DownloadException>().FirstOrDefault();
        var rootCause = exceptions.LastOrDefault(candidate => candidate is not AggregateException)
            ?? exception;

        return new WorldFailure(
            worldId,
            stageException?.Stage ?? "unknown",
            rootCause.Message,
            downloadException?.Uri,
            downloadException?.StatusCode);
    }

    private static IEnumerable<Exception> Flatten(Exception exception)
    {
        yield return exception;

        if (exception is AggregateException aggregate)
        {
            foreach (var inner in aggregate.InnerExceptions)
            {
                foreach (var nested in Flatten(inner))
                {
                    yield return nested;
                }
            }
        }
        else if (exception.InnerException != null)
        {
            foreach (var nested in Flatten(exception.InnerException))
            {
                yield return nested;
            }
        }
    }

    private static async Task NotifySafelyAsync(Func<Task> notify)
    {
        try
        {
            await notify();
        }
        catch (Exception ex)
        {
            // Protect the pipeline even when a different notifier implementation is used.
            Console.Error.WriteLine($"[Pipeline] Failure notification could not be sent: {ex.Message}");
        }
    }
}

internal sealed class PipelineStageException : Exception
{
    internal string Stage { get; }

    internal PipelineStageException(string stage, Exception innerException)
        : base($"Pipeline stage '{stage}' failed.", innerException)
    {
        Stage = stage;
    }
}
