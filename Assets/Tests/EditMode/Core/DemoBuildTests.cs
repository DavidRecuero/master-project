using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

/// <summary>
/// The demo build (PIPEMESS_DEMO): odd levels play the simple board and even levels the advanced one,
/// and each board has what its demo of the defence video needs.
/// </summary>
public class DemoBuildTests
{
    private const string RemoteLevelsGroup = "Levels Remote";

    private LevelLoader _levelLoader;

    [SetUp]
    public void SetUp()
    {
        LevelLibrary.Reset();
        _levelLoader = new LevelLoader();
    }

    [TearDown]
    public void TearDown() => LevelLibrary.Reset();

#if !PIPEMESS_DEMO
    [Test]
    public void Enabled_NormalBuild_IsFalse()
    {
        // The define only lives in the "Android Demo" build profile: every other build plays the real levels
        Assert.IsFalse(DemoBuild.Enabled);
    }
#endif

    [TestCase(1)]
    [TestCase(61)]
    [TestCase(63)]
    [TestCase(65)]
    [TestCase(101)]
    public void BoardFor_OddLevel_ReturnsSimpleBoard(int playerLevel)
    {
        Assert.AreEqual(DemoBuild.SimpleBoard, DemoBuild.BoardFor(playerLevel));
    }

    [TestCase(2)]
    [TestCase(62)]
    [TestCase(64)]
    [TestCase(66)]
    [TestCase(100)]
    public void BoardFor_EvenLevel_ReturnsAdvancedBoard(int playerLevel)
    {
        Assert.AreEqual(DemoBuild.AdvancedBoard, DemoBuild.BoardFor(playerLevel));
    }

    [Test]
    public void BoardFor_ConsecutiveLevels_Alternate()
    {
        for (int level = 60; level < 80; level++)
        {
            Assert.AreNotEqual(DemoBuild.BoardFor(level), DemoBuild.BoardFor(level + 1), $"Levels {level} and {level + 1}");
        }
    }

    [Test]
    public void Boards_AreDesignedLevels()
    {
        int count = _levelLoader.CountLevels();

        Assert.That(DemoBuild.SimpleBoard, Is.InRange(1, count));
        Assert.That(DemoBuild.AdvancedBoard, Is.InRange(1, count));
    }

    [Test]
    public void SimpleBoard_HasSeveralPipes_AndNoObstacles()
    {
        LevelData board = _levelLoader.LoadLevel(DemoBuild.SimpleBoard);

        Assert.IsNotNull(board);
        Assert.Greater(board.pipes.Count, 1, "Demo 1 shows several pipes");
        Assert.IsTrue(board.fog == null || board.fog.Count == 0, "Demo 1 has no fog");
        Assert.IsTrue(Items(board).All(item => item.type == ItemType.Normal), "Demo 1 has only normal elements");
        Assert.AreEqual(LevelDifficulty.Normal, board.Difficulty);
    }

    [Test]
    public void AdvancedBoard_HasFog_HiddenElements_AndBoxes()
    {
        LevelData board = _levelLoader.LoadLevel(DemoBuild.AdvancedBoard);

        Assert.IsNotNull(board);
        Assert.IsTrue(board.fog != null && board.fog.Count > 0, "Demo 2 shows the fog");
        Assert.IsTrue(Items(board).Any(item => item.type == ItemType.Hidden), "Demo 2 shows a hidden element");
        Assert.IsTrue(Items(board).Any(item => item.type == ItemType.Barrel), "Demo 2 shows a box");
        Assert.AreEqual(LevelDifficulty.Normal, board.Difficulty, "No 'hard' label on the level path");
    }

    [Test]
    public void AdvancedBoard_IsDownloadedFromCcd()
    {
        // Demo 2 ends with a level downloaded from the server: the board has to be in the remote group
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        Assert.IsNotNull(settings, "No Addressables settings in the project");

        string path = AssetDatabase.FindAssets("t:TextAsset", new[] { LevelLibrary.Folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => LevelCatalog.TryParseNumber(p, out int number) && number == DemoBuild.AdvancedBoard);
        Assert.IsNotNull(path, $"No file for level {DemoBuild.AdvancedBoard}");

        AddressableAssetEntry entry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path));
        Assert.IsNotNull(entry, $"Level {DemoBuild.AdvancedBoard} is not in Addressables");
        Assert.AreEqual(RemoteLevelsGroup, entry.parentGroup.Name);
    }

    private static IEnumerable<ItemSpawnData> Items(LevelData board) =>
        board.pipes.SelectMany(pipe => pipe.BuildSpawnQueue());
}
