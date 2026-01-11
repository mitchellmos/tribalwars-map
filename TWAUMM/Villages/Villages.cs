using System.IO.Compression;
using TWAUMM.Players;
using TWAUMM.Utility;

namespace TWAUMM.Villages
{
    using Id = UInt64;

    public class Village
    {
        public (UInt64, UInt64) coords { get; set; }
        public UInt64 points { get; set; }
        public Player? player { get; set; }
    }

    public class Villages
    {
        private SortedDictionary<Id, Village> _villages = new SortedDictionary<Id, Village>();
        private static readonly Villages _singleton = new Villages();
        private float _zoom = 1.0f;
        private UInt64[] continentTotalPoints { get; set; } = new UInt64[100];

        private Villages() { }

        public static Villages Instance { get { return _singleton; } }

        public SortedDictionary<Id, Village> GetVillages() { return _villages; }

        public List<Village> GetBarbarianVillages()
        {
            return _villages.Where(village => village.Value.player == null)
                .Select(kvp => kvp.Value)
                .ToList();
        }

        public float GetZoom() { return _zoom; }

        public UInt64 GetContinentTotalPoints(UInt64 continent) { return continentTotalPoints[continent]; }

        public void ClearVillageData()
        {
            _villages.Clear();
        }

        public void ReadVillageData(string baseUrl)
        {
            continentTotalPoints = new UInt64[100];
            ClearVillageData();
            ReadVillageBaseData(baseUrl);
        }

        /// <summary>
        /// Reads in the base village data
        /// </summary>
        /// <param name="baseUrl"></param>
        public void ReadVillageBaseData(string baseUrl)
        {
            var task = Downloader.DownloadFile(baseUrl + "/map/village.txt.gz", "village.txt.gz");
            task.Wait();

            var players = Players.Players.Instance.GetPlayers();
            UInt64 lowestXCoordVillage = 500;

            using (var stream = File.OpenRead("village.txt.gz"))
            using (var gzipStream = new GZipStream(stream, CompressionMode.Decompress))
            using (var reader = new StreamReader(gzipStream))
            {
                // $village_id, $name, $x, $y, $player_id, $points, $special
                for (string? line = reader.ReadLine(); line != null && line.Length > 0; line = reader.ReadLine())
                {
                    var lineValues = line.Split(',');
                    var villageId = Id.Parse(lineValues[0]);
                    _villages.Add(villageId, new Village
                    {
                        coords = (UInt64.Parse(lineValues[2]), UInt64.Parse(lineValues[3])),
                        points = UInt64.Parse(lineValues[5]),
                    });

                    // link player and village together
                    var playerId = Id.Parse(lineValues[4]);
                    if (playerId > 0)
                    {
                        try
                        {
                            _villages[villageId].player = players[playerId];
                            players[playerId].AddVillage(_villages[villageId]);
                            // we ignore all barbarian villages for this
                            continentTotalPoints[Continent.ContinentFromVillage(_villages[villageId])] += _villages[villageId].points;
                        } catch(Exception ex)
                        {
                            Console.WriteLine(ex.Message);
                        }
                    }

                    if (_villages[villageId].coords.Item1 < lowestXCoordVillage)
                    {
                        lowestXCoordVillage = _villages[villageId].coords.Item1;
                    }
                }
            }

            float denominator = 530f - (float)lowestXCoordVillage;
            if (denominator <= 0f || float.IsNaN(denominator) || float.IsInfinity(denominator))
            {
                Console.WriteLine($"[Villages] WARNING: Invalid denominator ({denominator}) for lowestXCoordVillage={lowestXCoordVillage}, defaulting zoom to 1.0");
                _zoom = 1.0f;
            }
            else
            {
                _zoom = (float)Math.Round(500f / denominator, 1, MidpointRounding.AwayFromZero);
                
                // Validate zoom is a valid positive number
                if (_zoom < 1.0f || float.IsNaN(_zoom) || float.IsInfinity(_zoom))
                {
                    Console.WriteLine($"[Villages] WARNING: Invalid zoom calculated ({_zoom}) for denominator={denominator}, defaulting to 1.0");
                    _zoom = 1.0f;
                }
            }
        }
    }
}
