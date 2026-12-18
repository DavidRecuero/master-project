using NUnit.Framework;

public class HapticSequenceTests
{
    [Test]
    public void InOrder_SortsByDelayWithoutTouchingTheOriginal()
    {
        HapticStep[] steps =
        {
            new HapticStep(HapticType.Success, 0.45f),
            new HapticStep(HapticType.HeavyImpact, 0f),
            new HapticStep(HapticType.HeavyImpact, 0.12f)
        };

        HapticStep[] ordered = HapticSequence.InOrder(steps);

        Assert.AreEqual(0f, ordered[0].delay);
        Assert.AreEqual(0.12f, ordered[1].delay);
        Assert.AreEqual(HapticType.Success, ordered[2].type);
        Assert.AreEqual(HapticType.Success, steps[0].type);
    }

    [Test]
    public void InOrder_Null_IsEmpty()
    {
        Assert.AreEqual(0, HapticSequence.InOrder(null).Length);
    }

    [Test]
    public void Play_OutsidePlayMode_DoesNothing()
    {
        Assert.DoesNotThrow(() => HapticSequence.Play(new[] { new HapticStep(HapticType.HeavyImpact, 0f) }));
    }
}
