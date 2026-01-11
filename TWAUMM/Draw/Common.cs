using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Globalization;
using TWAUMM.Utility;
using TWAUMM.Villages;

namespace TWAUMM.Draw
{
    public class Common
    {
        public static Rgba32 backgroundColor = new Rgba32(40, 100, 40);
        public static Rgba32 whiteColor = new Rgba32(255, 255, 255);
        public static Rgba32 blackColor = new Rgba32(0, 0, 0);
        public static Rgba32 charcoalColor = new Rgba32(51, 51, 51);
        public static Rgba32 greyColor = new Rgba32(150, 150, 150);
        public static Rgba32 alphaCharcoalColor = new Rgba32(51, 51, 51, 80);
        public static Rgba32 alphaBlackColor = new Rgba32(255, 255, 255, 50);
        public static float noAlpha = 1.0f;
        public static float alpha = 80.0f / 255.0f;

        public static void DrawVillage(Image img, (UInt64, UInt64) coords, float zoom, UInt64 offset, Rgba32 color)
        {
            var x = coords.Item1;
            var y = coords.Item2;

            if (x < 500) { x = (UInt64)Math.Floor(500.0f - ((float)(500 - x) * zoom)); }
            else { x = (UInt64)Math.Floor(500.0f + ((float)(x - 500) * zoom)); }

            if (y < 500) { y = (UInt64)Math.Floor(500.0f - ((float)(500 - y) * zoom)); }
            else { y = (UInt64)Math.Floor(500.0f + ((float)(y - 500) * zoom)); }

            var rect = new Rectangle(
                (int)(x - offset),
                (int)(y - offset + 30),
                (int)(Math.Floor(zoom) + (offset * 2)),
                (int)(Math.Floor(zoom) + (offset * 2))
            );

            img.Mutate(x => x.Fill(color, rect));
        }

        public static void DrawPlayerVillages(Image img, List<Village> villages, float zoom, UInt64 offset, Rgba32 color)
        {
            foreach (var village in villages)
            {
                DrawVillage(img, village.coords, zoom, offset, color);
            }
        }

        private static void DrawImageText(Image img, string text, Font font, PointF origin, HorizontalAlignment alignment, Rgba32 color)
        {
            img.Mutate(x =>
                x.DrawText(
                    text,
                    font,
                    color,
                    origin
                )
            );
        }

        public static void DrawImageTextWithOutline(Image img, string text, Font font, PointF origin, HorizontalAlignment hAlignment, TextAlignment textAlignment, Rgba32 color, Rgba32 outline, float outlineThickness = 1.0f)
        {
            // Draw outline first (draw multiple times with slight offsets to create outline effect)
            var offsets = new[] { 
                new PointF(-outlineThickness, -outlineThickness), 
                new PointF(-outlineThickness, 0), 
                new PointF(-outlineThickness, outlineThickness),
                new PointF(0, -outlineThickness), 
                new PointF(0, outlineThickness),
                new PointF(outlineThickness, -outlineThickness), 
                new PointF(outlineThickness, 0), 
                new PointF(outlineThickness, outlineThickness)
            };
            
            foreach (var offset in offsets)
            {
                img.Mutate(x =>
                    x.DrawText(
                        text,
                        font,
                        outline,
                        new PointF(origin.X + offset.X, origin.Y + offset.Y)
                    )
                );
            }
            
            // Draw main text on top
            img.Mutate(x =>
                x.DrawText(
                    text,
                    font,
                    color,
                    origin
                )
            );
        }

        public static void DrawTopImageHeader(Image img, string world, string mapname)
        {
            var font = Fonts.Instance.GetFont("Arial Unicode MS", 14.0f);

            var dateTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "GMT Standard Time").ToString("dddd, dd MMMM yyyy HH:mm", CultureInfo.InvariantCulture);

            DrawImageText(img, world, font, new PointF(15, 5), HorizontalAlignment.Left, whiteColor);
            DrawImageText(img, mapname, font, new PointF(200, 5), HorizontalAlignment.Left, whiteColor);
            DrawImageText(img, "by Superdog", font, new PointF(780, 5), HorizontalAlignment.Left, whiteColor);
            DrawImageText(img, dateTime, font, new PointF(1000, 5), HorizontalAlignment.Left, whiteColor);
        }

        public static void DrawNoSidebarImageHeader(Image img, string world, string mapname)
        {
            var font = Fonts.Instance.GetFont("Arial Unicode MS", 14.0f);

            var dateTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "GMT Standard Time").ToString("dddd, dd MMMM yyyy HH:mm", CultureInfo.InvariantCulture);

            DrawImageText(img, world, font, new PointF(15, 5), HorizontalAlignment.Left, whiteColor);
            DrawImageText(img, mapname, font, new PointF(200, 5), HorizontalAlignment.Left, whiteColor);
            DrawImageText(img, "by Superdog", font, new PointF(530, 5), HorizontalAlignment.Left, whiteColor);
            DrawImageText(img, dateTime, font, new PointF(750, 5), HorizontalAlignment.Left, whiteColor);
        }

        public static void DrawImageTopInformation<T>(Image img, string name, T obj, Func<T, string> topTextFunc, Func<T, string> bottomTextFunc, UInt64 index, Rgba32 color)
        {
            var font = Fonts.Instance.GetFont("Arial Unicode MS", 12.0f);

            var colorBorderRect = new Rectangle(
                1014,
                (int)(54 + (index * 66)),
                62,
                36
            );

            var colorRect = new Rectangle(
                1015,
                (int)(55 + (index * 66)),
                60,
                34
            );

            img.Mutate(x => x.Fill(charcoalColor, colorBorderRect));
            img.Mutate(x => x.Fill(color, colorRect));

            DrawImageText(img, name, font, new PointF(1090, 47 + (index * 66)), HorizontalAlignment.Left, blackColor);
            DrawImageText(img, topTextFunc(obj), font, new PointF(1090, 47 + 18 + (index * 66)), HorizontalAlignment.Left, blackColor);
            DrawImageText(img, bottomTextFunc(obj), font, new PointF(1090, 47 + 36 + (index * 66)), HorizontalAlignment.Left, blackColor);
        }

        public static void DrawContinentDetails(Image img, float worldLength, UInt64 kLength, float partialK)
        {
            // Validate inputs to prevent NaN/Infinity issues
            if (float.IsNaN(worldLength) || float.IsInfinity(worldLength) || worldLength <= 0f)
            {
                return; // Skip drawing if invalid
            }
            if (float.IsNaN(partialK) || float.IsInfinity(partialK))
            {
                partialK = 0f; // Default to 0 if invalid
            }
            if (kLength == 0)
            {
                return; // Skip drawing if invalid
            }

            var font = Fonts.Instance.GetFont("Arial Unicode MS", 10.0f);

            for (UInt64 index = 0; (float)index < (float)kLength * worldLength; index += kLength)
            {
                float xCoord = (float)kLength * partialK + (float)index;
                float yCoord = (float)kLength * partialK + (float)index + 30f;
                
                // Validate coordinates before drawing
                if (float.IsNaN(xCoord) || float.IsInfinity(xCoord) || 
                    float.IsNaN(yCoord) || float.IsInfinity(yCoord))
                {
                    continue; // Skip invalid coordinates
                }

                // Draw vertical line (using DrawPolygon with 2 points to draw a line)
                img.Mutate(x =>
                    x.DrawPolygon(
                        Pens.Solid(alphaBlackColor, 1),
                        new PointF[] {
                            new PointF(x: (int)xCoord, y: 30),
                            new PointF(x: (int)xCoord, y: 1030)
                        }
                    )
                );
                // Draw horizontal line (using DrawPolygon with 2 points to draw a line)
                img.Mutate(x =>
                    x.DrawPolygon(
                        Pens.Solid(alphaBlackColor, 1),
                        new PointF[] {
                            new PointF(x: 0, y: (int)yCoord),
                            new PointF(x: 1000, y: (int)yCoord)
                        }
                    )
                );
            }

            var startContinentNumber = (byte)Math.Max((Math.Ceiling((10.0f - worldLength) / 2.0f) - 1.0f), 0);
            var endContinentNumber = (byte)(10 - Math.Ceiling((10.0f - worldLength) / 2.0f));
            var HalfWholeOffscreenContinents = (byte)Math.Floor((10.0f - worldLength) / 2.0f);

            for (byte yContinentNumber = startContinentNumber; yContinentNumber < endContinentNumber; yContinentNumber++)
            {
                for (byte xContinentNumber = startContinentNumber; xContinentNumber < endContinentNumber; xContinentNumber++)
                {
                    string kNumber = yContinentNumber.ToString() + xContinentNumber.ToString();
                    float xPosFloat = 87f + ((float)(xContinentNumber - HalfWholeOffscreenContinents) * (float)kLength);
                    float yPosFloat = 115f + ((float)(yContinentNumber - HalfWholeOffscreenContinents) * (float)kLength);
                    
                    // Validate positions before drawing text
                    if (float.IsNaN(xPosFloat) || float.IsInfinity(xPosFloat) || 
                        float.IsNaN(yPosFloat) || float.IsInfinity(yPosFloat))
                    {
                        continue; // Skip invalid positions
                    }
                    
                    DrawImageText(img, kNumber, font, new PointF(xPosFloat, yPosFloat), HorizontalAlignment.Left, alphaBlackColor);
                }
            }
        }
    }
}