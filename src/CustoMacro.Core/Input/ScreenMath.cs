namespace CustoMacro.Core.Input;

public static class ScreenMath
{
    /// <summary>Converts a virtual-desktop pixel coordinate to the 0–65535 range used by absolute mouse input.</summary>
    public static int ToAbsolute(int pixel, int origin, int size)
    {
        if (size <= 1) return 0;
        var clamped = Math.Clamp(pixel - origin, 0, size - 1);
        return (int)Math.Round(clamped * 65535.0 / (size - 1));
    }
}
