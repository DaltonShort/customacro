using CustoMacro.Core.Input;

namespace CustoMacro.Core.Tests;

public class ScreenMathTests
{
    [Theory]
    [InlineData(0, 0, 1920, 0)]
    [InlineData(1919, 0, 1920, 65535)]
    [InlineData(960, 0, 1920, 32785)]
    [InlineData(-1920, -1920, 3840, 0)]
    [InlineData(1919, -1920, 3840, 65535)]
    [InlineData(5000, 0, 1920, 65535)]
    [InlineData(-5, 0, 1920, 0)]
    public void ToAbsolute_MapsVirtualDesktopPixelsTo0To65535(int pixel, int origin, int size, int expected)
    {
        Assert.Equal(expected, ScreenMath.ToAbsolute(pixel, origin, size));
    }

    [Theory]
    [InlineData(Key.Right, true)]
    [InlineData(Key.Delete, true)]
    [InlineData(Key.RightCtrl, true)]
    [InlineData(Key.RightAlt, true)]
    [InlineData(Key.Divide, true)]
    [InlineData(Key.LeftWin, true)]
    [InlineData(Key.A, false)]
    [InlineData(Key.LeftCtrl, false)]
    [InlineData(Key.NumPad5, false)]
    public void IsExtended(Key key, bool expected) => Assert.Equal(expected, KeyInfo.IsExtended(key));
}
