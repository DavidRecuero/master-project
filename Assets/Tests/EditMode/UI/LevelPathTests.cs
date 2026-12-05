using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelPathTests
{
    // ---------- Layout ----------

    [Test]
    public void Levels_StartAtTheCurrentOne()
    {
        CollectionAssert.AreEqual(new[] { 12, 13, 14 }, LevelPathLayout.Levels(12, 3));
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, LevelPathLayout.Levels(0, 3), "Never below level 1");
    }

    [Test]
    public void Spacing_TallArea_UsesThePreferredGap()
    {
        Assert.AreEqual(450f, LevelPathLayout.Spacing(1500f, 230f, 200f, 3, 450f, 330f), 1e-4f);
    }

    [Test]
    public void Spacing_ShortArea_BringsTheNodesCloser()
    {
        // (1100 - 200 - 230) / 2 = 335
        Assert.AreEqual(335f, LevelPathLayout.Spacing(1100f, 230f, 200f, 3, 450f, 330f), 1e-4f);
    }

    [Test]
    public void Spacing_VeryShortArea_NeverGoesBelowTheMinimum()
    {
        Assert.AreEqual(330f, LevelPathLayout.Spacing(700f, 230f, 200f, 3, 450f, 330f), 1e-4f);
    }

    [Test]
    public void NodeY_GoesUpFromTheCurrentLevel()
    {
        Assert.AreEqual(230f, LevelPathLayout.NodeY(0, 230f, 450f), 1e-4f);
        Assert.AreEqual(1130f, LevelPathLayout.NodeY(2, 230f, 450f), 1e-4f);
    }

    [Test]
    public void Pulse_StartsAtRest_AndPeaksHalfway()
    {
        Assert.AreEqual(0f, LevelPathLayout.Pulse(0f, 1.6f), 1e-4f);
        Assert.AreEqual(1f, LevelPathLayout.Pulse(0.8f, 1.6f), 1e-4f);
        Assert.AreEqual(0f, LevelPathLayout.Pulse(1.6f, 1.6f), 1e-4f);
        Assert.AreEqual(0f, LevelPathLayout.Pulse(5f, 0f), 1e-4f, "No period, no breathing");
    }

    // ---------- Difficulty lookup ----------

    private class FakeLevelLoader : ILevelLoader
    {
        public readonly Dictionary<int, string> Difficulties = new Dictionary<int, string>();
        public int Count = 3;

        public LevelData LoadLevel(int levelIndex)
        {
            if (levelIndex < 1 || levelIndex > Count) return null;
            Difficulties.TryGetValue(levelIndex, out string d);
            return new LevelData { levelNumber = levelIndex, difficulty = d };
        }

        public int CountLevels() => Count;
    }

    [Test]
    public void Lookup_DesignedLevel_ReadsItsFile()
    {
        var loader = new FakeLevelLoader();
        loader.Difficulties[2] = "hard";
        var lookup = new LevelDifficultyLookup(loader);

        Assert.AreEqual(LevelDifficulty.Normal, lookup.DifficultyOf(1));
        Assert.AreEqual(LevelDifficulty.Hard, lookup.DifficultyOf(2));
    }

    [Test]
    public void Lookup_LoopLevel_UsesTheBoardTheGamePlays()
    {
        var loader = new FakeLevelLoader();
        loader.Difficulties[1] = "hard";
        loader.Difficulties[2] = "hard";
        loader.Difficulties[3] = "hard";
        var lookup = new LevelDifficultyLookup(loader);

        // Level 10 is a loop board, whichever it is, all three are hard
        Assert.AreEqual(LevelDifficulty.Hard, lookup.DifficultyOf(10));
    }

    [Test]
    public void Lookup_WithoutLevels_IsNormal()
    {
        var lookup = new LevelDifficultyLookup(new FakeLevelLoader { Count = 0 });

        Assert.AreEqual(LevelDifficulty.Normal, lookup.DifficultyOf(5));
    }

    // ---------- View ----------

    private GameObject _root;
    private LevelPathView _view;
    private readonly List<(LevelPathNodeView node, TextMeshProUGUI number, GameObject label, Image face)> _nodes =
        new List<(LevelPathNodeView, TextMeshProUGUI, GameObject, Image)>();

    [SetUp]
    public void SetUp()
    {
        _nodes.Clear();
        _root = new GameObject("LevelPath", typeof(RectTransform));
        ((RectTransform)_root.transform).sizeDelta = new Vector2(1170f, 1400f);

        var views = new LevelPathNodeView[3];
        for (int i = 0; i < 3; i++)
        {
            var nodeGo = new GameObject("Node" + i, typeof(RectTransform));
            nodeGo.transform.SetParent(_root.transform, false);
            var number = new GameObject("Number", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            number.transform.SetParent(nodeGo.transform, false);
            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(nodeGo.transform, false);
            var face = new GameObject("Face", typeof(RectTransform)).AddComponent<Image>();
            face.transform.SetParent(label.transform, false);

            var node = nodeGo.AddComponent<LevelPathNodeView>();
            Set(node, "numberText", number);
            Set(node, "labelRoot", label);
            Set(node, "tagFace", face);
            views[i] = node;
            _nodes.Add((node, number, label, face));
        }

        _view = _root.AddComponent<LevelPathView>();
        Set(_view, "nodes", views);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    private static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }

    [Test]
    public void Show_NumbersTheCurrentLevelAndTheNextOnes()
    {
        _view.Show(12, null);

        Assert.AreEqual(12, _view.CurrentLevel);
        Assert.AreEqual("12", _nodes[0].number.text);
        Assert.AreEqual("13", _nodes[1].number.text);
        Assert.AreEqual("14", _nodes[2].number.text);
    }

    [Test]
    public void Show_NormalLevels_HaveNoLabel()
    {
        _view.Show(12, level => LevelDifficulty.Normal);

        foreach (var n in _nodes) Assert.IsFalse(n.label.activeSelf);
    }

    [Test]
    public void Show_HardLevels_GetTheirLabelAndColour()
    {
        _view.Show(12, level => level == 13 ? LevelDifficulty.Hard : level == 14 ? LevelDifficulty.VeryHard : LevelDifficulty.Normal);

        Assert.IsFalse(_nodes[0].label.activeSelf);
        Assert.IsTrue(_nodes[1].label.activeSelf);
        Assert.IsTrue(_nodes[2].label.activeSelf);
        Assert.AreEqual(_view.hardColor, _nodes[1].face.color);
        Assert.AreEqual(_view.veryHardColor, _nodes[2].face.color);
        Assert.AreEqual(LevelDifficulty.VeryHard, _nodes[2].node.Difficulty);
    }

    [Test]
    public void Show_PlacesTheNodesUpFromTheBottom()
    {
        _view.Show(1, null);

        float y0 = _nodes[0].node.Rect.anchoredPosition.y;
        float y1 = _nodes[1].node.Rect.anchoredPosition.y;
        float y2 = _nodes[2].node.Rect.anchoredPosition.y;
        Assert.AreEqual(_view.firstNodeY, y0, 1e-3f);
        Assert.Greater(y1, y0);
        Assert.AreEqual(y1 - y0, y2 - y1, 1e-3f);
    }

    [Test]
    public void Show_PutsTheTitleOneSlotAboveTheLastLevel()
    {
        var title = new GameObject("Title", typeof(RectTransform)).GetComponent<RectTransform>();
        title.SetParent(_root.transform, false);
        Set(_view, "title", title);

        _view.Show(1, null);

        float y1 = _nodes[1].node.Rect.anchoredPosition.y;
        float y2 = _nodes[2].node.Rect.anchoredPosition.y;
        Assert.AreEqual(y2 + (y2 - y1), title.anchoredPosition.y, 1e-3f);
    }

    [Test]
    public void TitleWave_SwaysBothWays_AndTheSecondWordFollowsHalfABeatLater()
    {
        Assert.AreEqual(0f, GameTitleFx.Wave(0f, 2.4f, 0f), 1e-4f);
        Assert.AreEqual(1f, GameTitleFx.Wave(0.6f, 2.4f, 0f), 1e-4f);
        Assert.AreEqual(-1f, GameTitleFx.Wave(1.8f, 2.4f, 0f), 1e-4f);
        Assert.AreEqual(-GameTitleFx.Wave(0.6f, 2.4f, 0f), GameTitleFx.Wave(0.6f, 2.4f, 0.5f), 1e-4f);
        Assert.AreEqual(0f, GameTitleFx.Wave(1f, 0f, 0f), 1e-4f, "No period, no sway");
    }
}
