using NUnit.Framework;
using UnityEngine;

public class PipeFlashTests
{
    private static readonly Color Flash = new Color(1f, 0.8f, 0.4f, 1f);

    [Test]
    public void Amount_IsFullAtTheStart_AndZeroAtTheEnd()
    {
        Assert.AreEqual(1f, PipeFlashFx.Amount(0f, 1f), 1e-5f);
        Assert.AreEqual(0f, PipeFlashFx.Amount(1f, 1f), 1e-5f);
    }

    [Test]
    public void Amount_FadesFastFirst()
    {
        Assert.AreEqual(0.25f, PipeFlashFx.Amount(0.5f, 1f), 1e-5f);
    }

    [Test]
    public void Amount_ScalesWithTheStrength()
    {
        Assert.AreEqual(0.5f, PipeFlashFx.Amount(0f, 0.5f), 1e-5f);
        Assert.AreEqual(0f, PipeFlashFx.Amount(0f, 0f), 1e-5f);
    }

    [Test]
    public void ColorAt_WithoutFlash_IsTheBaseTint()
    {
        var tint = new Color(0.9f, 0.9f, 0.9f, 1f);

        Assert.AreEqual(tint, PipeFlashFx.ColorAt(tint, Flash, 0f));
    }

    [Test]
    public void ColorAt_FullFlash_KeepsTheDepthTintAndAlpha()
    {
        var tint = new Color(0.9f, 0.9f, 0.9f, 0.5f);

        Color c = PipeFlashFx.ColorAt(tint, Flash, 1f);

        Assert.AreEqual(0.9f, c.r, 1e-5f);
        Assert.AreEqual(0.72f, c.g, 1e-5f);
        Assert.AreEqual(0.36f, c.b, 1e-5f);
        Assert.AreEqual(0.5f, c.a, 1e-5f);
    }

    [Test]
    public void Fx_PlayFlashesEveryPiece_AndStopPutsThemBack()
    {
        var go = new GameObject("Pipe");
        try
        {
            var a = new GameObject("A").AddComponent<SpriteRenderer>();
            var b = new GameObject("B").AddComponent<SpriteRenderer>();
            a.transform.SetParent(go.transform);
            b.transform.SetParent(go.transform);
            a.color = Color.white;
            b.color = new Color(0.9f, 0.9f, 0.9f, 1f);

            var fx = go.AddComponent<PipeFlashFx>();
            fx.Initialize(new[] { a, b }, Flash, 0.4f);
            Assert.IsFalse(fx.IsPlaying);
            Assert.IsFalse(fx.enabled, "Idle: no Update");

            fx.Play();
            Assert.IsTrue(fx.IsPlaying);
            Assert.AreEqual(Flash, a.color);
            Assert.AreEqual(0.72f, b.color.g, 1e-5f);

            fx.Stop();
            Assert.IsFalse(fx.IsPlaying);
            Assert.AreEqual(Color.white, a.color);
            Assert.AreEqual(new Color(0.9f, 0.9f, 0.9f, 1f), b.color);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void Fx_WithoutPieces_PlayDoesNothing()
    {
        var go = new GameObject("Pipe");
        try
        {
            var fx = go.AddComponent<PipeFlashFx>();
            fx.Initialize(new SpriteRenderer[0], Flash, 0.4f);

            fx.Play();

            Assert.IsFalse(fx.IsPlaying);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
