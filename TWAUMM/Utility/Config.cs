using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace TWAUMM.Utility
{
    public sealed class AppConfig
    {
        [JsonPropertyName("outputDir")]
        public required string outputDir { get; init; }

        [JsonPropertyName("worldRegistryUrl")]
        public required string worldRegistryUrl { get; init; }

        [JsonPropertyName("colors")]
        public required List<List<float>> colors { get; init; }
    }

    public sealed class WorldRegistry
    {
        [JsonPropertyName("schemaVersion")]
        public uint SchemaVersion { get; init; }

        [JsonPropertyName("defaultDurationDays")]
        public uint DefaultDurationDays { get; init; }

        [JsonPropertyName("worlds")]
        public required List<RegistryWorld> Worlds { get; init; }

        public IReadOnlyList<RegistryWorld> GetActiveWorlds(DateTimeOffset nowUtc)
        {
            return Worlds.Where(world => world.StartsAt <= nowUtc).ToList();
        }
    }

    public sealed class RegistryWorld
    {
        [JsonPropertyName("id")]
        public required string Id { get; init; }

        [JsonPropertyName("name")]
        public required string Name { get; init; }

        [JsonPropertyName("url")]
        public required string Url { get; init; }

        [JsonPropertyName("market")]
        public required string Market { get; init; }

        [JsonPropertyName("category")]
        public required string Category { get; init; }

        [JsonPropertyName("startsAt")]
        public required string StartsAtValue { get; init; }

        [JsonIgnore]
        public DateTimeOffset StartsAt { get; internal set; }

        [JsonPropertyName("durationDays")]
        public uint? DurationDays { get; init; }

        public string BaseUrl => Url.TrimEnd('/');
    }

    public sealed class WorldRegistryClient
    {
        private static readonly Regex WorldIdPattern = new("^[a-z][a-z0-9]*[0-9]+$", RegexOptions.CultureInvariant);
        private static readonly Regex MarketPattern = new("^[a-z][a-z0-9-]*$", RegexOptions.CultureInvariant);
        private static readonly Regex DateTimeOffsetPattern = new(
            "^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(?:\\.[0-9]+)?(?:Z|[+-][0-9]{2}:[0-9]{2})$",
            RegexOptions.CultureInvariant);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        private readonly HttpClient _httpClient;

        public WorldRegistryClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<WorldRegistry> LoadAsync(Uri registryUri, CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.GetAsync(registryUri, cancellationToken);
            response.EnsureSuccessStatusCode();

            WorldRegistry? registry;
            try
            {
                await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
                registry = await JsonSerializer.DeserializeAsync<WorldRegistry>(content, JsonOptions, cancellationToken);
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("The world registry contains invalid JSON.", ex);
            }

            if (registry == null)
            {
                throw new InvalidDataException("The world registry response was empty.");
            }

            Validate(registry);
            return registry;
        }

        private static void Validate(WorldRegistry registry)
        {
            if (registry.SchemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported world registry schema version: {registry.SchemaVersion}.");
            }

            ValidateDuration(registry.DefaultDurationDays, "defaultDurationDays");

            if (registry.Worlds == null || registry.Worlds.Count == 0)
            {
                throw new InvalidDataException("The world registry must contain at least one world.");
            }

            var worldIds = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < registry.Worlds.Count; index++)
            {
                var world = registry.Worlds[index];
                var path = $"worlds[{index}]";

                if (world == null)
                {
                    throw new InvalidDataException($"{path} must be an object.");
                }

                if (string.IsNullOrEmpty(world.Id) || !WorldIdPattern.IsMatch(world.Id))
                {
                    throw new InvalidDataException($"{path}.id is invalid.");
                }

                if (!worldIds.Add(world.Id))
                {
                    throw new InvalidDataException($"Duplicate world id: {world.Id}.");
                }

                if (string.IsNullOrEmpty(world.Name))
                {
                    throw new InvalidDataException($"{path}.name must not be empty.");
                }

                if (string.IsNullOrEmpty(world.Url)
                    || !Uri.TryCreate(world.Url, UriKind.Absolute, out var worldUri)
                    || (worldUri.Scheme != Uri.UriSchemeHttp && worldUri.Scheme != Uri.UriSchemeHttps))
                {
                    throw new InvalidDataException($"{path}.url must be an absolute HTTP(S) URL.");
                }

                if (string.IsNullOrEmpty(world.Market) || !MarketPattern.IsMatch(world.Market))
                {
                    throw new InvalidDataException($"{path}.market is invalid.");
                }

                if (string.IsNullOrEmpty(world.Category))
                {
                    throw new InvalidDataException($"{path}.category must not be empty.");
                }

                if (string.IsNullOrEmpty(world.StartsAtValue)
                    || !DateTimeOffsetPattern.IsMatch(world.StartsAtValue)
                    || !DateTimeOffset.TryParse(
                        world.StartsAtValue,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var startsAt))
                {
                    throw new InvalidDataException($"{path}.startsAt must be an RFC 3339 date-time with a UTC offset.");
                }

                world.StartsAt = startsAt;

                if (world.DurationDays.HasValue)
                {
                    ValidateDuration(world.DurationDays.Value, $"{path}.durationDays");
                }
            }
        }

        private static void ValidateDuration(uint durationDays, string path)
        {
            if (durationDays is < 1 or > 365)
            {
                throw new InvalidDataException($"{path} must be between 1 and 365.");
            }
        }
    }

    /// <summary>
    /// Loads repository-specific settings and the shared world registry.
    /// </summary>
    public sealed class Config
    {
        private static readonly HttpClient RegistryHttpClient = new(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            UseCookies = false
        })
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        private static readonly Config _singleton = new();
        private const string ConfigFilename = "./config.json";

        private AppConfig? _info;
        private WorldRegistry? _worldRegistry;

        private Config() { }

        public static Config Instance => _singleton;

        public async Task RefreshConfigAsync(CancellationToken cancellationToken = default)
        {
            var text = await File.ReadAllTextAsync(ConfigFilename, cancellationToken);
            var info = JsonSerializer.Deserialize<AppConfig>(text, JsonOptions)
                ?? throw new InvalidDataException("The application config was empty.");

            if (string.IsNullOrWhiteSpace(info.outputDir))
            {
                throw new InvalidDataException("outputDir must not be empty.");
            }

            if (!Uri.TryCreate(info.worldRegistryUrl, UriKind.Absolute, out var registryUri)
                || (registryUri.Scheme != Uri.UriSchemeHttp && registryUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidDataException("worldRegistryUrl must be an absolute HTTP(S) URL.");
            }

            var registry = await new WorldRegistryClient(RegistryHttpClient)
                .LoadAsync(registryUri, cancellationToken);

            _info = info;
            _worldRegistry = registry;
        }

        public AppConfig GetRequiredConfigInfo() => _info
            ?? throw new InvalidOperationException("Application config was not loaded.");

        public WorldRegistry? GetWorldRegistry() => _worldRegistry;
    }
}
