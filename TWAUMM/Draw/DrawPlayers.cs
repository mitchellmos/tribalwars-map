using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;
using TWAUMM.Players;
using TWAUMM.Utility;

namespace TWAUMM.Draw
{
    public class DrawPlayers
    {
        private static void DrawPlayersMap(Image img, Dictionary<UInt64, Player> players, Rgba32 borderColor, float alpha = 0.0f, Func<Player, string>? sidebarTopTextFunc = null, Func<Player, string>? sidebarBottomTextFunc = null)
        {
            var configInfo = Config.Instance.GetRequiredConfigInfo();
            var zoom = Villages.Villages.Instance.GetZoom();

            float worldLength = 10.0f / (float)zoom;
            UInt64 worldLengthFloor = (UInt64)Math.Floor(worldLength);
            UInt64 kLength = (UInt64)(100.0f * zoom);
            UInt64 wholeKCount = worldLengthFloor - (worldLengthFloor % 2);
            float partialK = (worldLength - (float)wholeKCount) / 2.0f;

            // fill in primary areas for drawing
            var headerRect = new Rectangle(0, 0, 1250, 30);
            var backgroundRect = new Rectangle(0, 30, 1000, 1000);
            var sidebarRect = new Rectangle(1000, 30, 250, 1000);
            img.Mutate(x => x.Fill(Common.blackColor, headerRect));
            img.Mutate(x => x.Fill(Common.backgroundColor, backgroundRect));
            img.Mutate(x => x.Fill(Common.whiteColor, sidebarRect));

            foreach (KeyValuePair<UInt64, Player> player in players)
            {
                var configColor = configInfo.colors[(Int32)player.Key - 1];
                Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2], alpha);
                var outlineColor = zoom < 2.0f ? color : borderColor;
                Common.DrawPlayerVillages(img, player.Value.villages, zoom, 1, outlineColor);
                Common.DrawPlayerVillages(img, player.Value.villages, zoom, 0, color);
                if (sidebarTopTextFunc != null && sidebarBottomTextFunc != null)
                {
                    Common.DrawImageTopInformation(img, player.Value.name, player.Value, sidebarTopTextFunc, sidebarBottomTextFunc, player.Key - 1, color);
                }
            }

            Common.DrawContinentDetails(img, worldLength, kLength, partialK);
        }

        private static void DrawTopPlayersMap(string world, Dictionary<UInt64, Player> players, string mapName, string filename, Func<Player, string> sidebarTopTextFunc, Func<Player, string> sidebarBottomTextFunc)
        {
            Image img = new Image<Rgba32>(1250, 1030);
            var configInfo = Config.Instance.GetRequiredConfigInfo();
            DrawPlayersMap(
                img,
                players,
                Common.charcoalColor,
                Common.noAlpha,
                sidebarTopTextFunc,
                sidebarBottomTextFunc
            );
            Common.DrawTopImageHeader(img, world, mapName);
            string outputFile = configInfo.outputDir + "/" + world + "/" + filename + ".png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }

        public static void DrawTopPlayers(string world)
        {
            DrawTopPlayersMap(
                world,
                Players.Players.Instance.GetTopPlayers(),
                "Top Players Map",
                "topPlayers",
                (Player player) => player.points.ToString("N0") + " points",
                (Player player) => player.villages.Count.ToString("N0") + " villages"
            );
        }

        public static void DrawTopODPlayers(string world)
        {
            DrawTopPlayersMap(
                world,
                Players.Players.Instance.GetTopODPlayers(),
                "Top OD Players Map",
                "topODPlayers",
                (Player player) => player.od.ToString("N0") + " OD",
                (Player player) => player.villages.Count.ToString("N0") + " villages"
            );
        }

        public static void DrawTopODAPlayers(string world)
        {
            DrawTopPlayersMap(
                world,
                Players.Players.Instance.GetTopODAPlayers(),
                "Top ODA Players Map",
                "topODAPlayers",
                (Player player) => player.oda.ToString("N0") + " ODA",
                (Player player) => player.villages.Count.ToString("N0") + " villages");
        }

        public static void DrawTopODDPlayers(string world)
        {
            DrawTopPlayersMap(
                world,
                Players.Players.Instance.GetTopODDPlayers(),
                "Top ODD Players Map",
                "topODDPlayers",
                (Player player) => player.odd.ToString("N0") + " ODD",
                (Player player) => player.villages.Count.ToString("N0") + " villages"
            );
        }

        public static void DrawTopODSPlayers(string world)
        {
            DrawTopPlayersMap(
                world,
                Players.Players.Instance.GetTopODSPlayers(),
                "Top ODS Players Map",
                "topODSPlayers",
                (Player player) => player.ods.ToString("N0") + " ODS",
                (Player player) => player.villages.Count.ToString("N0") + " villages"
            );
        }

        public static void DrawTopConqPlayers(string world, uint duration)
        {
            Image img = new Image<Rgba32>(1250, 1030);
            DrawPlayersMap(img, Players.Players.Instance.GetTopConqerPlayers(), Common.alphaCharcoalColor, Common.alpha);

            var configInfo = Config.Instance.GetRequiredConfigInfo();
            var zoom = Villages.Villages.Instance.GetZoom();

            float worldLength = 10.0f / (float)zoom;
            UInt64 worldLengthFloor = (UInt64)Math.Floor(worldLength);
            UInt64 kLength = (UInt64)(100.0f * zoom);
            UInt64 wholeKCount = worldLengthFloor - (worldLengthFloor % 2);
            float partialK = (worldLength - (float)wholeKCount) / 2.0f;

            foreach (var player in Players.Players.Instance.GetTopConqerPlayers())
            {
                var configColor = configInfo.colors[(Int32)player.Key - 1];
                Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2]);
                Common.DrawPlayerVillages(img, player.Value.conquers, zoom, 2, Common.charcoalColor);
                Common.DrawPlayerVillages(img, player.Value.conquers, zoom, 1, color);
                Common.DrawImageTopInformation(
                    img,
                    player.Value.name,
                    player.Value,
                    (Player player) => player.conquerPoints.ToString("N0") + " points",
                    (Player player) => player.conquers.Count.ToString("N0") + " villages",
                    player.Key - 1,
                    color
                );
            }
            Common.DrawTopImageHeader(img, world, "Top Nobling Players Map (" + duration + "days)");
            string outputFile = configInfo.outputDir + "/" + world + "/topConqPlayers.png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }

        public static void DrawTopLossPlayers(string world, uint duration)
        {
            Image img = new Image<Rgba32>(1250, 1030);
            DrawPlayersMap(img, Players.Players.Instance.GetTopLossPlayers(), Common.alphaCharcoalColor, Common.alpha);

            var configInfo = Config.Instance.GetRequiredConfigInfo();
            var zoom = Villages.Villages.Instance.GetZoom();

            float worldLength = 10.0f / (float)zoom;
            UInt64 worldLengthFloor = (UInt64)Math.Floor(worldLength);
            UInt64 kLength = (UInt64)(100.0f * zoom);
            UInt64 wholeKCount = worldLengthFloor - (worldLengthFloor % 2);
            float partialK = (worldLength - (float)wholeKCount) / 2.0f;

            foreach (var player in Players.Players.Instance.GetTopLossPlayers())
            {
                var configColor = configInfo.colors[(Int32)player.Key - 1];
                Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2]);
                Common.DrawPlayerVillages(img, player.Value.losses, zoom, 2, Common.charcoalColor);
                Common.DrawPlayerVillages(img, player.Value.losses, zoom, 1, color);
                Common.DrawImageTopInformation(
                    img,
                    player.Value.name,
                    player.Value,
                    (Player player) => player.lossPoints.ToString("N0") + " points",
                    (Player player) => player.losses.Count.ToString("N0") + " villages",
                    player.Key - 1,
                    color
                );
            }

            Common.DrawTopImageHeader(img, world, "Top Losing Players Map (" + duration + "days)");
            string outputFile = configInfo.outputDir + "/" + world + "/topLossPlayers.png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }

        public static void DrawTopContinentPlayers(string world)
        {
            Image img = new Image<Rgba32>(1000, 1030);
            var configInfo = Config.Instance.GetRequiredConfigInfo();
            var zoom = Villages.Villages.Instance.GetZoom();

            float worldLength = 10.0f / (float)zoom;
            UInt64 worldLengthFloor = (UInt64)Math.Floor(worldLength);
            UInt64 kLength = (UInt64)(100.0f * zoom);
            UInt64 wholeKCount = worldLengthFloor - (worldLengthFloor % 2);
            float partialK = (worldLength - (float)wholeKCount) / 2.0f;

            // fill in primary areas for drawing
            var headerRect = new Rectangle(0, 0, 1250, 30);
            var backgroundRect = new Rectangle(0, 30, 1000, 1000);
            img.Mutate(x => x.Fill(Common.blackColor, headerRect));
            img.Mutate(x => x.Fill(Common.backgroundColor, backgroundRect));

            List<UInt64> drawnPlayerRanks = new List<UInt64>();

            var startContinentNumber = (byte)(Math.Ceiling((10.0f - worldLength) / 2.0f));
            var endContinentNumber = (byte)(10 - startContinentNumber);
            var colorIndex = 0;

            for (var yContinentNumber = startContinentNumber; yContinentNumber < endContinentNumber; yContinentNumber++)
            {
                for (var xContinentNumber = startContinentNumber; xContinentNumber < endContinentNumber; xContinentNumber++)
                {
                    UInt64 continent = (UInt64)(yContinentNumber * 10 + xContinentNumber);
                    var continentTopPlayers = Players.Players.Instance.GetTopKPlayers(continent);
                    if (continentTopPlayers.Count <= 0)
                    {
                        continue;
                    }

                    if (!drawnPlayerRanks.Contains(continentTopPlayers[1].rank))
                    {
                        var configColor = configInfo.colors[colorIndex];
                        Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2]);
                        var outlineColor = zoom < 2.0f ? color : Common.charcoalColor;

                        Common.DrawPlayerVillages(img, continentTopPlayers[1].villages, zoom, 1, outlineColor);
                        Common.DrawPlayerVillages(img, continentTopPlayers[1].villages, zoom, 0, color);

                        colorIndex++;
                        drawnPlayerRanks.Add(continentTopPlayers[1].rank);
                    }
                }
            }

            Common.DrawContinentDetails(img, worldLength, kLength, partialK);

            // draw each continent's top two player percentage information after drawing villages
            // this avoids the possibility that a player's villages might overlap the details
            var firstFont = Fonts.Instance.GetFont("Arial Unicode MS", 10 + zoom, FontStyle.Regular);
            var secondFont = Fonts.Instance.GetFont("Arial Unicode MS", 8 + zoom, FontStyle.Regular);
            for (var yContinentNumber = startContinentNumber; yContinentNumber < endContinentNumber; yContinentNumber++)
            {
                for (var xContinentNumber = startContinentNumber; xContinentNumber < endContinentNumber; xContinentNumber++)
                {
                    UInt64 continent = (UInt64)(yContinentNumber * 10 + xContinentNumber);
                    var continentTopPlayers = Players.Players.Instance.GetTopKPlayers(continent);
                    var continentTotalPoints = Villages.Villages.Instance.GetContinentTotalPoints(continent);
                    if (continentTopPlayers.Count <= 0)
                    {
                        continue;
                    }

                    var HalfOffscreenContinents = (10.0f - worldLength) / 2.0f;
                    var firstPlayerPercentage = (float)continentTopPlayers[1].continentTotalPoints[continent] * 100.0f / (float)continentTotalPoints;
                    var firstPlayerTextPoint = new PointF(
                            ((xContinentNumber - HalfOffscreenContinents + 0.5f) * kLength),
                            ((yContinentNumber - HalfOffscreenContinents + 0.125f) * kLength + 30)
                        );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopPlayers[1].name}\n{firstPlayerPercentage.ToString("0.00")}%",
                        firstFont,
                        firstPlayerTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.blackColor,
                        Common.blackColor,
                        4.0f
                    );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopPlayers[1].name}\n{firstPlayerPercentage.ToString("0.00")}%",
                        firstFont,
                        firstPlayerTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.whiteColor,
                        Common.whiteColor
                    );

                    // there may not be a second player in the continent, verify first
                    if (!continentTopPlayers.ContainsKey(2))
                    {
                        continue;
                    }
                    var secondPlayerPercentage = (float)continentTopPlayers[2].continentTotalPoints[continent] * 100.0f / (float)continentTotalPoints;
                    var secondPlayerTextPoint = new PointF(
                            ((xContinentNumber - HalfOffscreenContinents + 0.5f) * kLength),
                            ((yContinentNumber - HalfOffscreenContinents + 0.125f) * kLength + (50 * zoom) + 30)
                        );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopPlayers[2].name}\n{secondPlayerPercentage.ToString("0.00")}%",
                        secondFont,
                        secondPlayerTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.blackColor,
                        Common.blackColor,
                        4.0f
                    );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopPlayers[2].name}\n{secondPlayerPercentage.ToString("0.00")}%",
                        secondFont,
                        secondPlayerTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.whiteColor,
                        Common.whiteColor
                    );
                }
            }

            Common.DrawNoSidebarImageHeader(img, world, "Continent Dominance Players Map");
            string outputFile = configInfo.outputDir + "/" + world + "/topDominancePlayers.png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }
    }
}
