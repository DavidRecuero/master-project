using System;
using UnityEngine;

/// <summary>
/// The MAX ad unit IDs of the game (MAX dashboard > Mediation > Ad Units). Resources/Ads/AdUnitIds.asset is
/// versioned EMPTY: the IDs are written into it only while an Android build runs (AppLovinKeysBuildStep) and
/// emptied again after, like the GameAnalytics keys. In the editor they are read from the local keys file, so
/// MAX's placeholder ads also work when playing in the editor.
/// </summary>
[CreateAssetMenu(fileName = "AdUnitIds", menuName = "Pipe Mess/Ads/Ad Unit IDs")]
public class AdUnitIds : ScriptableObject
{
    public const string ResourcePath = "Ads/AdUnitIds";

    /// <summary>Same file the build step reads (UserSettings/ is in .gitignore).</summary>
    public const string LocalKeysPath = "UserSettings/AppLovinKeys.json";

    public string androidBanner = "";
    public string androidInterstitial = "";

    public string Banner => androidBanner?.Trim() ?? "";
    public string Interstitial => androidInterstitial?.Trim() ?? "";

    public bool HasBanner => !string.IsNullOrEmpty(Banner);
    public bool HasInterstitial => !string.IsNullOrEmpty(Interstitial);

    /// <summary>The IDs of this build. Never null (an empty set if the asset is missing).</summary>
    public static AdUnitIds Load()
    {
        AdUnitIds ids = Resources.Load<AdUnitIds>(ResourcePath);
        if (ids == null) ids = CreateInstance<AdUnitIds>();

#if UNITY_EDITOR
        if (!ids.HasBanner && !ids.HasInterstitial && System.IO.File.Exists(LocalKeysPath))
        {
            try
            {
                LocalKeys keys = JsonUtility.FromJson<LocalKeys>(System.IO.File.ReadAllText(LocalKeysPath));
                AdUnitIds local = CreateInstance<AdUnitIds>();
                local.androidBanner = keys?.androidBannerAdUnitId ?? "";
                local.androidInterstitial = keys?.androidInterstitialAdUnitId ?? "";
                return local;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Ads] Could not read {LocalKeysPath}: {e.Message}");
            }
        }
#endif
        return ids;
    }

    /// <summary>Contents of UserSettings/AppLovinKeys.json (also read by the build step).</summary>
    [Serializable]
    public class LocalKeys
    {
        public string sdkKey = "";
        public string admobAndroidAppId = "";
        public string androidBannerAdUnitId = "";
        public string androidInterstitialAdUnitId = "";
    }
}
