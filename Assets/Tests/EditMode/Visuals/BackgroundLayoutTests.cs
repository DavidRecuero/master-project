using NUnit.Framework;
using UnityEngine;

/// <summary>Background tile cover and booster band sizing (pure maths, no screen needed).</summary>
public class BackgroundLayoutTests
{
    [Test]
    public void CoverSize_CoversTheViewPlusOverscan()
    {
        Vector2 size = BackgroundView.CoverSize(5f, 0.5f, 1f);

        Assert.AreEqual(7f, size.x, 1e-4f);    // 10 * 0.5 + 2
        Assert.AreEqual(12f, size.y, 1e-4f);   // 10 + 2
    }

    [Test]
    public void ScrollOffset_Still_IsZero()
    {
        Assert.AreEqual(Vector2.zero, BackgroundView.ScrollOffset(Vector2.zero, 37f, new Vector2(2f, 3f)));
    }

    [Test]
    public void ScrollOffset_MovesInTilesPerSecond()
    {
        Vector2 offset = BackgroundView.ScrollOffset(new Vector2(0.1f, 0.2f), 2f, new Vector2(2f, 3f));

        Assert.AreEqual(0.4f, offset.x, 1e-4f);   // 0.2 tiles of 2 units
        Assert.AreEqual(1.2f, offset.y, 1e-4f);   // 0.4 tiles of 3 units
    }

    [Test]
    public void ScrollOffset_WrapsEveryTile_AlsoMovingBackwards()
    {
        Vector2 tile = new Vector2(2f, 2f);

        Vector2 offset = BackgroundView.ScrollOffset(new Vector2(0.25f, -0.25f), 5f, tile);   // 1.25 and -1.25 tiles

        Assert.AreEqual(0.5f, offset.x, 1e-4f);   // 0.25 of a tile
        Assert.AreEqual(1.5f, offset.y, 1e-4f);   // -0.25 wraps to 0.75 of a tile
        Assert.That(offset.x, Is.InRange(0f, tile.x));
        Assert.That(offset.y, Is.InRange(0f, tile.y));
    }

    [Test]
    public void BandHeight_iPhone13_MatchesTheMockup()
    {
        // 1170 x 2532 = 3 px per pt; 101 pt band + 34 pt home indicator = 135 pt
        float px = BottomBand.HeightPixels(1170f, 2532f, 102f, 101f, 390f, 844f);

        Assert.AreEqual(135f * 3f, px, 1e-3f);
    }

    [Test]
    public void BandHeight_WideScreen_DoesNotGrowWithTheWidth()
    {
        // Tablet 1536 x 2048: the height limits the scale (2048 / 844), not the width (1536 / 390)
        float ppp = BottomBand.PixelsPerPoint(1536f, 2048f, 390f, 844f);

        Assert.AreEqual(2048f / 844f, ppp, 1e-4f);
    }

    [Test]
    public void BottomInset_NoSafeArea_UsesTheMinimum()
    {
        // Android phone with gesture navigation: safe area bottom = 0 -> 24 pt at 3 px/pt
        Assert.AreEqual(72f, BottomBand.BottomInsetPixels(0f, 24f, 3f), 1e-4f);
    }

    [Test]
    public void BottomInset_BiggerSafeArea_KeepsTheSafeArea()
    {
        // iPhone 13: 34 pt home indicator (102 px) beats the 24 pt minimum
        Assert.AreEqual(102f, BottomBand.BottomInsetPixels(102f, 24f, 3f), 1e-4f);
    }

    [Test]
    public void TraySitsOverTheBand_WithItsGapAndShadow()
    {
        var go = new GameObject("Tray");
        TrayManager tray = go.AddComponent<TrayManager>();

        float y = tray.CenterYAboveBand(-5f);

        Assert.AreEqual(-5f + 0.2f + 0.111f + (0.870f + 0.296f) / 2f, y, 1e-3f);
        Object.DestroyImmediate(go);
    }
}
