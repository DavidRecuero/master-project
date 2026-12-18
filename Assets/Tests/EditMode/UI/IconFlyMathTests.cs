using NUnit.Framework;
using UnityEngine;

public class IconFlyMathTests
{
    [TestCase(200, 8)]
    [TestCase(600, 12)]
    [TestCase(1000, 15)]
    [TestCase(9000, 15)]
    public void IconCount_OnePerFiftyBetweenEightAndFifteen(int coins, int expected)
    {
        Assert.AreEqual(expected, IconFlyMath.IconCount(coins, 50, 8, 15));
    }

    [Test]
    public void IconCount_NeverMoreIconsThanTheAmount()
    {
        Assert.AreEqual(3, IconFlyMath.IconCount(3, 50, 8, 15));
    }

    [TestCase(0)]
    [TestCase(-5)]
    public void IconCount_NothingToGive_NoIcons(int amount)
    {
        Assert.AreEqual(0, IconFlyMath.IconCount(amount, 50, 8, 15));
    }

    [TestCase(1000, 15)]
    [TestCase(200, 8)]
    [TestCase(9000, 15)]
    [TestCase(7, 7)]
    [TestCase(10, 3)]
    public void Share_AddsUpToTheTotal(int total, int parts)
    {
        int sum = 0;
        for (int i = 0; i < parts; i++)
        {
            int share = IconFlyMath.Share(total, parts, i);
            Assert.GreaterOrEqual(share, 0);
            sum += share;
        }

        Assert.AreEqual(total, sum);
    }

    [Test]
    public void Share_IsEvenlySpread()
    {
        for (int i = 0; i < 15; i++)
        {
            int share = IconFlyMath.Share(1000, 15, i);
            Assert.That(share, Is.InRange(66, 67));
        }
    }

    [Test]
    public void Share_OutOfRange_IsZero()
    {
        Assert.AreEqual(0, IconFlyMath.Share(100, 10, 10));
        Assert.AreEqual(0, IconFlyMath.Share(100, 10, -1));
        Assert.AreEqual(0, IconFlyMath.Share(100, 0, 0));
    }

    [Test]
    public void Arc_StartsAndEndsAtItsEnds()
    {
        var a = new Vector2(-100f, 50f);
        var b = new Vector2(300f, 900f);
        var control = IconFlyMath.ArcControl(a, b, 120f, 80f);

        Assert.AreEqual(a, IconFlyMath.Arc(a, control, b, 0f));
        Assert.AreEqual(b, IconFlyMath.Arc(a, control, b, 1f));
    }

    [Test]
    public void ArcControl_NoBendNoLift_IsTheMiddle()
    {
        Assert.AreEqual(new Vector2(50f, 100f), IconFlyMath.ArcControl(Vector2.zero, new Vector2(100f, 200f), 0f, 0f));
    }

    [Test]
    public void Eases_GoFromZeroToOne()
    {
        Assert.AreEqual(0f, IconFlyMath.EaseIn(0f));
        Assert.AreEqual(1f, IconFlyMath.EaseIn(1f));
        Assert.AreEqual(0f, IconFlyMath.EaseOut(0f));
        Assert.AreEqual(1f, IconFlyMath.EaseOut(1f));
        Assert.Less(IconFlyMath.EaseIn(0.5f), 0.5f);
        Assert.Greater(IconFlyMath.EaseOut(0.5f), 0.5f);
    }
}
