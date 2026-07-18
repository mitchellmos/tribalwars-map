using TWAUMM.Draw;
using TWAUMM.Utility;

namespace TWAUMM.Program
{
    partial class Program
    {
        static async Task Main(string[] args)
        {
            var config = Config.Instance;
            await config.RefreshConfigAsync();

            var configInfo = config.GetConfigInfo()
                ?? throw new InvalidOperationException("Application config was not loaded.");
            var registry = config.GetWorldRegistry()
                ?? throw new InvalidOperationException("World registry was not loaded.");
            var activeWorlds = registry.GetActiveWorlds(DateTimeOffset.UtcNow);

            if (activeWorlds.Count == 0)
            {
                throw new InvalidDataException("The world registry contains no worlds that have started.");
            }

            Directory.CreateDirectory(configInfo.outputDir);
            IterateWorlds(configInfo, registry, activeWorlds);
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
        static void IterateWorlds(
            AppConfig configInfo,
            WorldRegistry registry,
            IReadOnlyList<RegistryWorld> worlds)
        {
            foreach (var world in worlds)
            {
                var duration = world.DurationDays ?? registry.DefaultDurationDays;
                var worldPath = Path.Combine(configInfo.outputDir, world.Id);

                if (!FileManager.WorldExistsOnDisk(worldPath))
                {
                    FileManager.CreateDirectory(worldPath);
                }
                else
                {
                    FileManager.CopyExistingFilesToBackup(worldPath);
                }

                var tribes = Tribes.Tribes.Instance;
                tribes.ReadTribeData(world.BaseUrl);

                var players = Players.Players.Instance;
                players.ReadPlayerData(world.BaseUrl);

                var villages = Villages.Villages.Instance;
                villages.ReadVillageData(world.BaseUrl);

                Conquers.Conquers.ReadConquerData(world.BaseUrl, duration);

                Draws.DrawMaps(world.Id, duration);

                tribes.ClearTribeData();
                players.ClearPlayerData();
                villages.ClearVillageData();
            }
        }
    }
}
