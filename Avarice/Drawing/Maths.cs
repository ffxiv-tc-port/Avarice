namespace Avarice.Drawing;

internal static class Maths
{
    internal const float PI = MathF.PI;
    internal const float TAU = PI * 2f;
    private const int CIRCLE_SEGMENTS = 180;

    static internal float Radians(float degrees)
    {
        return PI * degrees / 180.0f;
    }

    // how many segments to split an arc up into when rendering
    static internal int ArcSegments(float startRads, float endRads)
    {
        return (int)(MathF.Abs(endRads - startRads) * (CIRCLE_SEGMENTS / TAU)) + 1;
    }
}
