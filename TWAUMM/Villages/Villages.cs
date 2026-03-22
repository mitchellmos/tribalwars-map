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
            _zoom = 1.0f;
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

                }
            }

            _zoom = ComputeZoomFromVillageExtents();
        }

        /// <summary>
        /// World coordinates are 0–1000; the map transform is img = 500 + (world - 500) * zoom (see Common.DrawVillage).
        /// Zoom is chosen so the padded bounding box of player villages (or all villages if none are owned) fits inside the map area.
        /// </summary>
        private float ComputeZoomFromVillageExtents()
        {
            const float mapLow = 10f;
            const float mapHigh = 990f;
            const float worldMin = 0f;
            const float worldMax = 1000f;
            const float minSpan = 40f;
            const float padFraction = 0.06f;
            const float padMin = 8f;
            const float zoomMax = 80f;
            const float zoomMin = 0.25f;

            IEnumerable<Village> source = _villages.Values.Where(v => v.player != null);
            if (!source.Any())
            {
                source = _villages.Values;
            }

            if (!source.Any())
            {
                return 1.0f;
            }

            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (var v in source)
            {
                float x = v.coords.Item1;
                float y = v.coords.Item2;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            float spanX = Math.Max(maxX - minX, minSpan);
            float spanY = Math.Max(maxY - minY, minSpan);
            float padX = Math.Max(spanX * padFraction, padMin);
            float padY = Math.Max(spanY * padFraction, padMin);

            float pMinX = Math.Clamp(minX - padX, worldMin, worldMax);
            float pMaxX = Math.Clamp(maxX + padX, worldMin, worldMax);
            float pMinY = Math.Clamp(minY - padY, worldMin, worldMax);
            float pMaxY = Math.Clamp(maxY + padY, worldMin, worldMax);

            if (pMinX >= pMaxX) pMaxX = Math.Min(pMinX + minSpan, worldMax);
            if (pMinY >= pMaxY) pMaxY = Math.Min(pMinY + minSpan, worldMax);

            float zCapX = MaxZoomToFitAxis(pMinX, pMaxX, mapLow, mapHigh);
            float zCapY = MaxZoomToFitAxis(pMinY, pMaxY, mapLow, mapHigh);
            float z = Math.Min(zCapX, zCapY);

            if (float.IsNaN(z) || float.IsInfinity(z) || z <= 0f)
            {
                Console.WriteLine($"[Villages] WARNING: Invalid bbox zoom (z={z}), defaulting to 1.0");
                return 1.0f;
            }

            z = Math.Clamp(z, zoomMin, zoomMax);
            return (float)Math.Round(z, 1, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Maximum zoom such that world extents [minW, maxW] map into [mapLow, mapHigh] with transform img = 500 + (w - 500) * zoom.
        /// </summary>
        private static float MaxZoomToFitAxis(float minW, float maxW, float mapLow, float mapHigh)
        {
            float zMax = float.MaxValue;
            if (minW < 500f)
            {
                float denom = 500f - minW;
                if (denom > 1e-3f)
                {
                    float cap = (500f - mapLow) / denom;
                    if (cap > 0f) zMax = Math.Min(zMax, cap);
                }
            }
            if (maxW > 500f)
            {
                float denom = maxW - 500f;
                if (denom > 1e-3f)
                {
                    float cap = (mapHigh - 500f) / denom;
                    if (cap > 0f) zMax = Math.Min(zMax, cap);
                }
            }
            return zMax;
        }
    }
}
