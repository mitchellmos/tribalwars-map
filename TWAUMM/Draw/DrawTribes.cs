using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using TWAUMM.Tribes;
using TWAUMM.Utility;

namespace TWAUMM.Draw
{
    public class DrawTribes
    {
        private static void DrawTribesMap(Image img, Dictionary<UInt64, Tribe> tribes, Rgba32 borderColor, float alpha = 0.0f, Func<Tribe, string>? sidebarTopTextFunc = null, Func<Tribe, string>? sidebarBottomTextFunc = null)
        {
            var configInfo = Config.Instance.GetConfigInfo();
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

            foreach (KeyValuePair<UInt64, Tribe> tribe in tribes)
            {
                var configColor = configInfo?.colors[(Int32)tribe.Key - 1];
                Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2], alpha);
                var outlineColor = zoom < 2.0f ? color : borderColor;
                foreach (var player in tribe.Value.players)
                {
                    Common.DrawPlayerVillages(img, player.villages, zoom, 1, outlineColor);
                }
                foreach (var player in tribe.Value.players)
                {
                    Common.DrawPlayerVillages(img, player.villages, zoom, 0, color);
                }
                if (sidebarTopTextFunc != null && sidebarBottomTextFunc != null)
                {
                    Common.DrawImageTopInformation<Tribe>(img, tribe.Value.tag, tribe.Value, sidebarTopTextFunc, sidebarBottomTextFunc, tribe.Key - 1, color);
                }
            }

            Common.DrawContinentDetails(img, worldLength, kLength, partialK);
        }

        private static void DrawTopTribesMap(string world, Dictionary<UInt64, Tribe> tribes, Func<Tribe, string> sidebarTopTextFunc, Func<Tribe, string> sidebarBottomTextFunc, string mapName, string filename)
        {
            Image img = new Image<Rgba32>(1250, 1030);
            var configInfo = Config.Instance.GetConfigInfo();
            DrawTribesMap(
                img,
                tribes,
                Common.charcoalColor,
                Common.noAlpha,
                sidebarTopTextFunc,
                sidebarBottomTextFunc
            );
            Common.DrawTopImageHeader(img, world, mapName);
            string outputFile = configInfo?.outputDir + "/" + world + "/" + filename + ".png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }

        public static void DrawTopTribes(string world)
        {
            DrawTopTribesMap(
                world,
                Tribes.Tribes.Instance.GetTopTribes(),
                (Tribe tribe) => tribe.totalPoints.ToString("N0") + " points",
                (Tribe tribe) => tribe.villageCount.ToString("N0") + " villages",
                "Top Tribes Map",
                "topTribes"
            );
        }

        public static void DrawTopODTribes(string world)
        {
            DrawTopTribesMap(
                world,
                Tribes.Tribes.Instance.GetTopODTribes(),
                (Tribe tribe) => tribe.od.ToString("N0") + " OD",
                (Tribe tribe) => tribe.villageCount.ToString("N0") + " villages",
                "Top OD Tribes Map",
                "topODTribes"
            );
        }

        public static void DrawTopODATribes(string world)
        {
            DrawTopTribesMap(
                world,
                Tribes.Tribes.Instance.GetTopODATribes(),
                (Tribe tribe) => tribe.oda.ToString("N0") + " ODA",
                (Tribe tribe) => tribe.villageCount.ToString("N0") + " villages",
                "Top ODA Tribes Map",
                "topODATribes"
            );
        }

        public static void DrawTopODDTribes(string world)
        {
            DrawTopTribesMap(world,
                Tribes.Tribes.Instance.GetTopODDTribes(),
                (Tribe tribe) => tribe.odd.ToString("N0") + " ODD",
                (Tribe tribe) => tribe.villageCount.ToString("N0") + " villages",
                "Top ODD Tribes Map",
                "topODDTribes"
            );
        }

        public static void DrawTopConquerTribes(string world, uint duration)
        {
            Image img = new Image<Rgba32>(1250, 1030);
            DrawTribesMap(
                img,
                Tribes.Tribes.Instance.GetTopConquerTribes(),
                Common.alphaCharcoalColor,
                Common.alpha
            );

            var configInfo = Config.Instance.GetConfigInfo();
            var zoom = Villages.Villages.Instance.GetZoom();

            float worldLength = 10.0f / (float)zoom;
            UInt64 worldLengthFloor = (UInt64)Math.Floor(worldLength);
            UInt64 kLength = (UInt64)(100.0f * zoom);
            UInt64 wholeKCount = worldLengthFloor - (worldLengthFloor % 2);
            float partialK = (worldLength - (float)wholeKCount) / 2.0f;

            foreach (var tribe in Tribes.Tribes.Instance.GetTopConquerTribes())
            {
                var configColor = configInfo?.colors[(Int32)tribe.Key - 1];
                Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2]);
                foreach (var player in tribe.Value.players)
                {
                    Common.DrawPlayerVillages(img, player.conquers, zoom, 2, Common.charcoalColor);
                    Common.DrawPlayerVillages(img, player.conquers, zoom, 1, color);
                }
                Common.DrawImageTopInformation(
                    img,
                    tribe.Value.name,
                    tribe.Value,
                    (Tribe tribe) => tribe.conquerPoints.ToString("N0") + " points",
                    (Tribe tribe) => tribe.conquers.Count.ToString("N0") + " villages",
                    tribe.Key - 1,
                    color
                );
            }

            Common.DrawTopImageHeader(img, world, "Top Nobling Tribes Map (" + duration + "days)");
            string outputFile = configInfo?.outputDir + "/" + world + "/topConqTribes.png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }

        public static void DrawTopLossTribes(string world, uint duration)
        {
            Image img = new Image<Rgba32>(1250, 1030);
            DrawTribesMap(img, Tribes.Tribes.Instance.GetTopLossTribes(), Common.alphaCharcoalColor, Common.alpha);

            var configInfo = Config.Instance.GetConfigInfo();
            var zoom = Villages.Villages.Instance.GetZoom();

            float worldLength = 10.0f / (float)zoom;
            UInt64 worldLengthFloor = (UInt64)Math.Floor(worldLength);
            UInt64 kLength = (UInt64)(100.0f * zoom);
            UInt64 wholeKCount = worldLengthFloor - (worldLengthFloor % 2);
            float partialK = (worldLength - (float)wholeKCount) / 2.0f;

            foreach (var tribe in Tribes.Tribes.Instance.GetTopLossTribes())
            {
                var configColor = configInfo?.colors[(Int32)tribe.Key - 1];
                Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2]);
                foreach (var player in tribe.Value.players)
                {
                    Common.DrawPlayerVillages(img, player.conquers, zoom, 2, Common.charcoalColor);
                }
                foreach (var player in tribe.Value.players)
                {
                    Common.DrawPlayerVillages(img, player.conquers, zoom, 1, color);
                }
                Common.DrawImageTopInformation(
                    img,
                    tribe.Value.name,
                    tribe.Value,
                    (Tribe tribe) => tribe.lossPoints.ToString("N0") + " points",
                    (Tribe tribe) => tribe.losses.Count.ToString("N0") + " villages",
                    tribe.Key - 1,
                    color
                );
            }

            Common.DrawTopImageHeader(img, world, "Top Nobled Tribes Map (" + duration + "days)");
            string outputFile = configInfo?.outputDir + "/" + world + "/topLossTribes.png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }

        public static void DrawTopContinentTribes(string world)
        {
            Image img = new Image<Rgba32>(1000, 1030);
            var configInfo = Config.Instance.GetConfigInfo();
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

            List<UInt64> drawnTribeRanks = new List<UInt64>();

            var startContinentNumber = (byte)(Math.Ceiling((10.0f - worldLength) / 2.0f));
            var endContinentNumber = (byte)(10 - startContinentNumber);
            var colorIndex = 0;

            for (var yContinentNumber = startContinentNumber; yContinentNumber < endContinentNumber; yContinentNumber++)
            {
                for (var xContinentNumber = startContinentNumber; xContinentNumber < endContinentNumber; xContinentNumber++)
                {
                    UInt64 continent = (UInt64)(yContinentNumber * 10 + xContinentNumber);
                    var continentTopTribes = Tribes.Tribes.Instance.GetTopKTribes(continent);
                    if (continentTopTribes.Count <= 0)
                    {
                        continue;
                    }

                    if (!drawnTribeRanks.Contains(continentTopTribes[1].rank))
                    {
                        var configColor = configInfo?.colors[colorIndex];
                        Rgba32 color = new Rgba32(configColor[0], configColor[1], configColor[2]);
                        var outlineColor = zoom < 2.0f ? color : Common.charcoalColor;

                        foreach (var player in continentTopTribes[1].players)
                        {
                            Common.DrawPlayerVillages(img, player.villages, zoom, 1, outlineColor);
                        }
                        foreach (var player in continentTopTribes[1].players)
                        {
                            Common.DrawPlayerVillages(img, player.villages, zoom, 0, color);
                        }

                        colorIndex++;
                        drawnTribeRanks.Add(continentTopTribes[1].rank);
                    }
                }
            }

            Common.DrawContinentDetails(img, worldLength, kLength, partialK);

            // draw each continent's top two tribe percentage information after drawing villages
            // this avoids the possibility that a tribe's villages might overlap the details
            var firstFont = Fonts.Instance.GetFont("Arial Unicode MS", 10 + zoom, FontStyle.Regular);
            var secondFont = Fonts.Instance.GetFont("Arial Unicode MS", 8 + zoom, FontStyle.Regular);
            for (var yContinentNumber = startContinentNumber; yContinentNumber < endContinentNumber; yContinentNumber++)
            {
                for (var xContinentNumber = startContinentNumber; xContinentNumber < endContinentNumber; xContinentNumber++)
                {
                    UInt64 continent = (UInt64)(yContinentNumber * 10 + xContinentNumber);
                    var continentTopTribes = Tribes.Tribes.Instance.GetTopKTribes(continent);
                    var continentTotalPoints = Villages.Villages.Instance.GetContinentTotalPoints(continent);
                    if (continentTopTribes.Count <= 0)
                    {
                        continue;
                    }

                    var HalfOffscreenContinents = (10.0f - worldLength) / 2.0f;
                    var firstTribePercentage = (float)continentTopTribes[1].continentTotalPoints[continent] * 100.0f / (float)continentTotalPoints;
                    var firstTribeTextPoint = new PointF(
                            ((xContinentNumber - HalfOffscreenContinents + 0.5f) * kLength),
                            ((yContinentNumber - HalfOffscreenContinents + 0.125f) * kLength + 30)
                        );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopTribes[1].tag}\n{firstTribePercentage.ToString("0.00")}%",
                        firstFont,
                        firstTribeTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.blackColor,
                        Common.blackColor,
                        4.0f
                    );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopTribes[1].tag}\n{firstTribePercentage.ToString("0.00")}%",
                        firstFont,
                        firstTribeTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.whiteColor,
                        Common.whiteColor
                    );

                    // there may not be a second tribe in the continent, verify first
                    if (!continentTopTribes.ContainsKey(2))
                    {
                        continue;
                    }
                    var secondTribePercentage = (float)continentTopTribes[2].continentTotalPoints[continent] * 100.0f / (float)continentTotalPoints;
                    var secondTribeTextPoint = new PointF(
                            ((xContinentNumber - HalfOffscreenContinents + 0.5f) * kLength),
                            ((yContinentNumber - HalfOffscreenContinents + 0.125f) * kLength + (50 * zoom) + 30)
                        );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopTribes[2].tag}\n{secondTribePercentage.ToString("0.00")}%",
                        secondFont,
                        secondTribeTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.blackColor,
                        Common.blackColor,
                        4.0f
                    );
                    Common.DrawImageTextWithOutline(
                        img,
                        $"{continentTopTribes[2].tag}\n{secondTribePercentage.ToString("0.00")}%",
                        secondFont,
                        secondTribeTextPoint,
                        HorizontalAlignment.Center,
                        TextAlignment.Center,
                        Common.whiteColor,
                        Common.whiteColor
                    );
                }
            }

            Common.DrawNoSidebarImageHeader(img, world, "Continent Dominance Tribes Map");
            string outputFile = configInfo?.outputDir + "/" + world + "/topDominanceTribes.png";
            img.SaveAsPng(outputFile);
            img.Dispose();
        }
    }
}