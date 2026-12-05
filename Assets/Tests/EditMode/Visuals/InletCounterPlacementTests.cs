using NUnit.Framework;
using UnityEngine;

public class InletCounterPlacementTests
{
    // Panel face of a 7-wide board on a portrait screen: only 0.15 between the cells and the panel edge
    private static readonly Rect Face = Rect.MinMaxRect(-3.65f, -4f, 3.65f, 4.35f);
    private static readonly Vector2 Plate = new Vector2(0.78f, 0.4f);
    private const float Margin = 0.05f;

    [Test]
    public void KeepInside_LeavesAPlateThatFits_Untouched()
    {
        var top = new Vector3(-2f, 4.0f, 0f); // Above a top inlet: there is room for it

        Assert.AreEqual(top, PipeView.KeepInside(top, Plate, Face, Margin));
    }

    [Test]
    public void KeepInside_PushesALeftSidePlate_BackInside()
    {
        var left = new Vector3(-3.5f - 0.48f, 1f, 0f); // Left inlet pointing out of the board

        Vector3 moved = PipeView.KeepInside(left, Plate, Face, Margin);

        Assert.AreEqual(Face.xMin + Margin + Plate.x / 2f, moved.x, 1e-4f);
        Assert.AreEqual(left.y, moved.y, 1e-4f);
    }

    [Test]
    public void KeepInside_PushesARightSidePlate_BackInside()
    {
        var right = new Vector3(3.5f + 0.48f, -1f, 0f);

        Vector3 moved = PipeView.KeepInside(right, Plate, Face, Margin);

        Assert.AreEqual(Face.xMax - Margin - Plate.x / 2f, moved.x, 1e-4f);
        Assert.LessOrEqual(moved.x + Plate.x / 2f, Face.xMax);
    }

    [Test]
    public void KeepInside_KeepsTheZ()
    {
        var left = new Vector3(-4f, 0f, -0.3f);

        Assert.AreEqual(-0.3f, PipeView.KeepInside(left, Plate, Face, Margin).z, 1e-6f);
    }

    [Test]
    public void KeepInside_CentresAPlateWiderThanTheBounds()
    {
        var tiny = Rect.MinMaxRect(0f, 0f, 0.5f, 2f);

        Vector3 moved = PipeView.KeepInside(new Vector3(3f, 1f, 0f), Plate, tiny, 0f);

        Assert.AreEqual(0.25f, moved.x, 1e-4f);
    }

    [Test]
    public void PostDistance_WhenThePlateDidNotMove_IsTheDefault()
    {
        Assert.AreEqual(0.19f, PipeView.PostDistance(0.48f, 0.48f, 0.19f), 1e-4f);
    }

    [Test]
    public void PostDistance_SlidesBackWithThePlate()
    {
        Assert.AreEqual(0.09f, PipeView.PostDistance(0.38f, 0.48f, 0.19f), 1e-4f);
    }

    [Test]
    public void PostDistance_IsNegative_WhenThePlateWasPushedOverTheTube()
    {
        Assert.Less(PipeView.PostDistance(-0.2f, 0.48f, 0.19f), 0f);
    }
}
