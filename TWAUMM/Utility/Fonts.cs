using SixLabors.Fonts;

namespace TWAUMM.Utility
{
    public class Fonts
    {
        private readonly FontCollection _fonts = new FontCollection();
        private static readonly Fonts _singleton = new Fonts();

        private Fonts()
        {
            var fontDirectory = Path.Combine(AppContext.BaseDirectory, "fonts");
            _fonts.Add(Path.Combine(fontDirectory, "NotoSans-Regular.ttf"));
            _fonts.Add(Path.Combine(fontDirectory, "NotoSans-Bold.ttf"));
        }

        public static Fonts Instance { get { return _singleton; } }

        public Font GetFont(float size = 12.0f, FontStyle style = FontStyle.Bold)
        {
            return _fonts.Get("Noto Sans").CreateFont(size, style);
        }
    }
}
