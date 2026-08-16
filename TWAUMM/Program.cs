using TWAUMM.Draw;
using TWAUMM.Utility;

namespace TWAUMM.Program
{
    partial class Program
    {
        static async Task<int> Main(string[] args)
        {
            var config = Config.Instance;
            await config.RefreshConfigAsync();

            var configInfo = config.GetRequiredConfigInfo();
            var registry = config.GetWorldRegistry()
                ?? throw new InvalidOperationException("World registry was not loaded.");
            var activeWorlds = registry.GetActiveWorlds(DateTimeOffset.UtcNow);

            if (activeWorlds.Count == 0)
            {
                throw new InvalidDataException("The world registry contains no worlds that have started.");
            }

            Directory.CreateDirectory(configInfo.outputDir);
            var notifier = DiscordNotifier.FromEnvironment();
            var runner = new WorldPipelineRunner(
                (world, duration) =>
                {
                    ProcessWorld(configInfo, world, duration);
                    return Task.CompletedTask;
                },
                ClearWorldData,
                notifier);
            var result = await runner.RunAsync(registry, activeWorlds);

            Console.WriteLine(
                $"[Pipeline] Completed: {result.SuccessCount} succeeded, {result.Failures.Count} failed.");
            return result.HasFailures ? 1 : 0;
        }

        /// <summary>
        /// Pause execution until the next day.
        /// </summary>
        static void DelayToNextDay()
        {
            var sleepTime = DateTime.Today.AddDays(1).Subtract(DateTime.Now);
            Thread.Sleep((int)sleepTime.TotalMilliseconds);
        }

        /// <summary>
        /// Cycles through all active worlds in the shared registry to generate maps.
        /// </summary>
        static void ProcessWorld(
            AppConfig configInfo,
            RegistryWorld world,
            uint duration)
        {
            RunStage("prepare output", () =>
            {
                var worldPath = Path.Combine(configInfo.outputDir, world.Id);
                if (!FileManager.WorldExistsOnDisk(worldPath))
                {
                    FileManager.CreateDirectory(worldPath);
                }
                else
                {
                    FileManager.CopyExistingFilesToBackup(worldPath);
                }
            });

            RunStage("read tribe data", () => Tribes.Tribes.Instance.ReadTribeData(world.BaseUrl));
            RunStage("read player data", () => Players.Players.Instance.ReadPlayerData(world.BaseUrl));
            RunStage("read village data", () => Villages.Villages.Instance.ReadVillageData(world.BaseUrl));
            RunStage("read conquer data", () => Conquers.Conquers.ReadConquerData(world.BaseUrl, duration));
            RunStage("draw maps", () => Draws.DrawMaps(world.Id, duration));
        }

        static void RunStage(string stage, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                throw new PipelineStageException(stage, ex);
            }
        }

        static void ClearWorldData()
        {
            Tribes.Tribes.Instance.ClearTribeData();
            Players.Players.Instance.ClearPlayerData();
            Villages.Villages.Instance.ClearVillageData();
        }
    }
}
