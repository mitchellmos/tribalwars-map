using SixLabors.Fonts;
using TWAUMM.Utility;
using Xunit;

namespace TWAUMM.Tests;

public class FontsTests
{
    [Theory]
    [InlineData(FontStyle.Regular)]
    [InlineData(FontStyle.Bold)]
    public void GetFontLoadsBundledNotoSansFace(FontStyle style)
    {
        var font = Fonts.Instance.GetFont(12, style);

        Assert.Equal("Noto Sans", font.Family.Name);
        Assert.Equal(12, font.Size);
    }
}
