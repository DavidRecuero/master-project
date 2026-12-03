using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The ads service shared by the whole game, set up by the Boot. Until then (or with ads off) it is a service
/// that shows nothing and reserves no space, so AdsServices.Current is always safe to call.
/// </summary>
public static class AdsServices
{
    /// <summary>The gameplay scene: the only one with a banner.</summary>
    public const string GameplaySceneName = "Level";

    private static readonly IAdsService None = new AdsService(AdsRules.Disabled, null, null);
    private static IAdsService _current;
    private static bool _watchingScenes;

    public static IAdsService Current => _current ?? None;

    /// <summary>
    /// The real service. No ads SDK for now (AppLovin MAX removed, AdMob comes next): it shows nothing and
    /// reserves no space, whatever Remote Config says.
    /// </summary>
    public static IAdsService CreateDefault(AdsRules rules) =>
        new AdsService(rules, null, new SystemClock());

    /// <summary>Replaces the shared service (Boot, tests). Null goes back to the one that does nothing.</summary>
    public static void Set(IAdsService service)
    {
        if (_current != null && !ReferenceEquals(_current, service)) (_current as System.IDisposable)?.Dispose();
        _current = service;
    }

    /// <summary>From now on the banner follows the scene: on in gameplay, off anywhere else.</summary>
    public static void WatchScenes()
    {
        if (!_watchingScenes)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            _watchingScenes = true;
        }

        Current.SetGameplayScene(IsGameplay(SceneManager.GetActiveScene()));
    }

    // Before the Start of the scene objects: the camera frames the board with the banner space already known
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Current.SetGameplayScene(IsGameplay(scene));
    }

    private static bool IsGameplay(Scene scene) => scene.IsValid() && scene.name == GameplaySceneName;

    // With "Enter Play Mode Options" (no domain reload) statics survive between Play sessions
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        if (_watchingScenes) SceneManager.sceneLoaded -= OnSceneLoaded;
        _watchingScenes = false;
        Set(null);
    }
}
