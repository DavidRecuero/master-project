using NUnit.Framework;
using UnityEngine;

public class LevelDifficultyTests
{
    [TestCase(null, LevelDifficulty.Normal)]
    [TestCase("", LevelDifficulty.Normal)]
    [TestCase("normal", LevelDifficulty.Normal)]
    [TestCase("hard", LevelDifficulty.Hard)]
    [TestCase(" Hard ", LevelDifficulty.Hard)]
    [TestCase("very_hard", LevelDifficulty.VeryHard)]
    [TestCase("Very Hard", LevelDifficulty.VeryHard)]
    [TestCase("very-hard", LevelDifficulty.VeryHard)]
    [TestCase("veryhard", LevelDifficulty.VeryHard)]
    [TestCase("insane", LevelDifficulty.Normal)]
    public void Parse_ReadsTheJsonValue(string value, LevelDifficulty expected)
    {
        Assert.AreEqual(expected, LevelDifficulties.Parse(value));
    }

    [Test]
    public void OnlyHardLevels_HaveALabel()
    {
        Assert.IsFalse(LevelDifficulties.HasLabel(LevelDifficulty.Normal));
        Assert.IsTrue(LevelDifficulties.HasLabel(LevelDifficulty.Hard));
        Assert.IsTrue(LevelDifficulties.HasLabel(LevelDifficulty.VeryHard));
    }

    [Test]
    public void LevelWithoutDifficulty_IsNormal()
    {
        // Every current level (local and CCD) has no "difficulty" field
        LevelData data = JsonUtility.FromJson<LevelData>("{\"levelNumber\": 7, \"width\": 5, \"height\": 5}");

        Assert.AreEqual(LevelDifficulty.Normal, data.Difficulty);
    }

    [Test]
    public void LevelWithDifficulty_ReadsIt()
    {
        LevelData data = JsonUtility.FromJson<LevelData>("{\"levelNumber\": 7, \"difficulty\": \"very_hard\"}");

        Assert.AreEqual(LevelDifficulty.VeryHard, data.Difficulty);
    }
}
