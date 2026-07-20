using System.IO.Compression;
using TWAUMM.Utility;
using TWAUMM.Villages;

namespace TWAUMM.Conquers
{
    using Id = UInt64;

    internal readonly record struct ConquerRecord(
        Id VillageId,
        long Timestamp,
        Id NewOwnerId,
        Id OldOwnerId);

    internal readonly record struct NetConquer(
        Id VillageId,
        Id NewOwnerId,
        Id OldOwnerId);

    public class Conquers
    {
        public static void ReadConquerData(string baseUrl, uint duration)
        {
            var task = Downloader.DownloadFile(baseUrl + "/map/conquer.txt.gz", "conquer.txt.gz");
            task.Wait();

            var players = Players.Players.Instance.GetPlayers();
            var villages = Villages.Villages.Instance.GetVillages();
            var now = DateTime.UtcNow;

            using (var stream = File.OpenRead("conquer.txt.gz"))
            using (var gzipStream = new GZipStream(stream, CompressionMode.Decompress))
            using (var reader = new StreamReader(gzipStream))
            {
                var netConquers = ReduceToNetChanges(ReadRecentConquers(reader, villages, now, duration));

                foreach (var netConquer in netConquers)
                {
                    var village = villages[netConquer.VillageId];
                    if (players.TryGetValue(netConquer.NewOwnerId, out var conquerer))
                    {
                        conquerer.conquers.Add(village);
                        conquerer.conquerPoints += village.points;

                        // Attribute the net conquer to the player's current tribe.
                        if (conquerer.tribe != null)
                        {
                            conquerer.tribe.conquers.Add(village);
                            conquerer.tribe.conquerPoints += village.points;
                        }
                    }

                    if (players.TryGetValue(netConquer.OldOwnerId, out var loser))
                    {
                        loser.losses.Add(village);
                        loser.lossPoints += village.points;

                        // Attribute the net loss to the player's current tribe.
                        if (loser.tribe != null)
                        {
                            loser.tribe.losses.Add(village);
                            loser.tribe.lossPoints += village.points;
                        }
                    }
                }
            }
        }

        private static IEnumerable<ConquerRecord> ReadRecentConquers(
            StreamReader reader,
            SortedDictionary<Id, Village> villages,
            DateTime now,
            uint duration)
        {
            // $village_id, $unix_timestamp, $new_owner, $old_owner
            for (string? line = reader.ReadLine(); line != null && line.Length > 0; line = reader.ReadLine())
            {
                var lineValues = line.Split(',');
                var villageId = Id.Parse(lineValues[0]);
                var timestamp = Int64.Parse(lineValues[1]);
                var datetime = DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;

                if (now - datetime > TimeSpan.FromDays(duration) || !villages.ContainsKey(villageId))
                {
                    continue;
                }

                yield return new ConquerRecord(
                    villageId,
                    timestamp,
                    Id.Parse(lineValues[2]),
                    Id.Parse(lineValues[3]));
            }
        }

        internal static IReadOnlyList<NetConquer> ReduceToNetChanges(IEnumerable<ConquerRecord> records)
        {
            var chains = new Dictionary<Id, OwnershipChain>();
            long sequence = 0;

            foreach (var record in records)
            {
                if (!chains.TryGetValue(record.VillageId, out var chain))
                {
                    chains.Add(record.VillageId, new OwnershipChain(record, sequence));
                }
                else
                {
                    chain.Include(record, sequence);
                }

                sequence++;
            }

            return chains
                .Where(entry => entry.Value.InitialOwnerId != entry.Value.FinalOwnerId)
                .Select(entry => new NetConquer(
                    entry.Key,
                    entry.Value.FinalOwnerId,
                    entry.Value.InitialOwnerId))
                .ToList();
        }

        private sealed class OwnershipChain
        {
            private (long Timestamp, long Sequence) _earliest;
            private (long Timestamp, long Sequence) _latest;

            public Id InitialOwnerId { get; private set; }
            public Id FinalOwnerId { get; private set; }

            public OwnershipChain(ConquerRecord record, long sequence)
            {
                _earliest = (record.Timestamp, sequence);
                _latest = (record.Timestamp, sequence);
                InitialOwnerId = record.OldOwnerId;
                FinalOwnerId = record.NewOwnerId;
            }

            public void Include(ConquerRecord record, long sequence)
            {
                var position = (record.Timestamp, sequence);
                if (position.CompareTo(_earliest) < 0)
                {
                    _earliest = position;
                    InitialOwnerId = record.OldOwnerId;
                }

                if (position.CompareTo(_latest) > 0)
                {
                    _latest = position;
                    FinalOwnerId = record.NewOwnerId;
                }
            }
        }
    }
}
