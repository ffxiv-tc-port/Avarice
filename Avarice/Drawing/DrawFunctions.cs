using Dalamud.Game.ClientState.Objects.Types;
using ECommons.MathHelpers;

namespace Avarice.Drawing;

internal static class DrawFunctions
{
    // Helper method to check if drawing is enabled
    private static bool ShouldDraw()
    {
        return Avarice.P?.currentProfile?.DrawingEnabled ?? false;
    }

    // ----------- actor-aware draw methods --------------
    internal static void ActorConeXZ(IGameObject actor, float radius, float startRads, float endRads, Brush brush, bool lines = true)
    {
        if (!ShouldDraw()) return;
        ConeXZ(actor.Position, radius, startRads + actor.Rotation, endRads + actor.Rotation, brush, lines);
    }

    internal static void ActorLineXZ(IGameObject actor, float radius, float rotation, Brush brush)
    {
        if (!ShouldDraw()) return;
        var shape = new ConvexShape(brush);
        shape.Point(actor.Position);
        shape.Point(MathHelper.RotateWorldPoint(actor.Position, rotation - actor.Rotation + Maths.Radians(90), actor.Position + new Vector3(radius, 0, 0)));
        shape.Done();
    }

    internal static void CircleXZ(Vector3 position, float radius, Brush brush)
    {
        if (!ShouldDraw()) return;
        CircleArcXZ(position, radius, 0f, Maths.TAU, brush);
    }

    // ----------- position-based draw methods --------------
    internal static void ConeXZ(Vector3 center, float radius, float startRads, float endRads, Brush brush, bool lines = true)
    {
        if (!ShouldDraw()) return;
        var shape = new ConvexShape(brush);
        if (lines) shape.Point(center);
        shape.Arc(center, radius, startRads, endRads);
        if (lines) shape.Point(center);
        shape.Done();
    }

    internal static void CircleArcXZ(Vector3 gamePos, float radius, float startRads, float endRads, Brush brush)
    {
        if (!ShouldDraw()) return;
        var shape = new ConvexShape(brush);
        shape.Arc(gamePos, radius, startRads, endRads);
        shape.Done();
    }
}