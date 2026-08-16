using System.Net.Http.Json;

namespace TWAUMM.Utility;

internal interface IFailureNotifier
{
    Task NotifyWorldFailureAsync(WorldFailure failure);
    Task NotifyRunSummaryAsync(PipelineRunResult result);
}

internal sealed class DiscordNotifier : IFailureNotifier
{
    internal const string WebhookEnvironmentVariable = "DISCORD_WEBHOOK_URL";

    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    private readonly Uri? _webhookUri;

    internal DiscordNotifier(string? webhookUrl)
    {
        if (!string.IsNullOrWhiteSpace(webhookUrl)
            && Uri.TryCreate(webhookUrl, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps)
        {
            _webhookUri = uri;
        }
        else if (!string.IsNullOrWhiteSpace(webhookUrl))
        {
            Console.Error.WriteLine(
                $"[Discord] {WebhookEnvironmentVariable} is not a valid HTTPS URL; notifications are disabled.");
        }
    }

    internal static DiscordNotifier FromEnvironment() =>
        new(Environment.GetEnvironmentVariable(WebhookEnvironmentVariable));

    public Task NotifyWorldFailureAsync(WorldFailure failure)
    {
        var status = failure.StatusCode.HasValue
            ? $"{(int)failure.StatusCode.Value} {failure.StatusCode.Value}"
            : "n/a";
        var endpoint = failure.Endpoint ?? "n/a";
        var content = $"""
            **Tribal Wars map generation failed**
            World: `{failure.WorldId}`
            Stage: `{failure.Stage}`
            Endpoint: `{endpoint}`
            HTTP status: `{status}`
            Error: `{Limit(failure.Message, 800)}`
            Remaining worlds will continue.
            """;

        return TrySendAsync(content);
    }

    public Task NotifyRunSummaryAsync(PipelineRunResult result)
    {
        if (result.Failures.Count == 0)
        {
            return Task.CompletedTask;
        }

        var failedWorlds = string.Join(", ", result.Failures.Select(failure => failure.WorldId));
        var content = $"""
            **Tribal Wars map run completed with failures**
            Successful worlds: `{result.SuccessCount}`
            Failed worlds: `{result.Failures.Count}`
            Failed world IDs: `{Limit(failedWorlds, 1000)}`
            """;

        return TrySendAsync(content);
    }

    private async Task TrySendAsync(string content)
    {
        if (_webhookUri == null)
        {
            return;
        }

        try
        {
            using var response = await HttpClient.PostAsJsonAsync(_webhookUri, new { content });
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            // Alerting must never affect map generation or the final pipeline result.
            Console.Error.WriteLine($"[Discord] Failed to send notification: {ex.Message}");
        }
    }

    private static string Limit(string value, int maximumLength) =>
        value.Length <= maximumLength ? value : value[..maximumLength] + "...";
}
