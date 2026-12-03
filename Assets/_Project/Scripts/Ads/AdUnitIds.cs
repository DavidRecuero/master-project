using UnityEngine;

/// <summary>
/// The AdMob ad unit IDs of the game (AdMob > Apps > Pipe Mess > Ad units) and the test devices.
///
/// Resources/Ads/AdUnitIds.asset is versioned EMPTY: the real IDs are written into it only while an Android build
/// runs (AdMobKeysBuildStep) and emptied again after, like the GameAnalytics keys.
///
/// The editor and development builds always use Google's demo ad units: they only ever serve test ads, so nobody
/// can generate invalid traffic on the real account while developing. Only release builds use the real IDs.
/// </summary>
[CreateAssetMenu(fileName = "AdUnitIds", menuName = "Pipe Mess/Ads/Ad Unit IDs")]
public class AdUnitIds : ScriptableObject
{
    public const string ResourcePath = "Ads/AdUnitIds";

    /// <summary>Same file the build step reads (UserSettings/ is in .gitignore).</summary>
    public const string LocalKeysPath = "UserSettings/AdMobKeys.json";

    /// <summary>Google's demo ad units for Android (developers.google.com/admob/android/test-ads).</summary>
    public const string DemoBanner = "ca-app-pub-3940256099942544/9214589741";
    public const string DemoInterstitial = "ca-app-pub-3940256099942544/1033173712";

    public string androidBanner = "";
    public string androidInterstitial = "";
    [Tooltip("Hashed IDs of our phones (they appear in logcat the first time ads load). They always get test ads, " +
             "and in development builds the consent form treats them as in the EEA.")]
    public string[] testDeviceHashedIds = new string[0];

    /// <summary>Real IDs only in release builds; the demo ones in the editor and development builds.</summary>
    public static bool UseDemoUnits => Debug.isDebugBuild;

    public string Banner => UseDemoUnits ? DemoBanner : androidBanner?.Trim() ?? "";
    public string Interstitial => UseDemoUnits ? DemoInterstitial : androidInterstitial?.Trim() ?? "";

    public bool HasBanner => !string.IsNullOrEmpty(Banner);
    public bool HasInterstitial => !string.IsNullOrEmpty(Interstitial);

    public string[] TestDevices => testDeviceHashedIds ?? new string[0];

    /// <summary>The IDs of this build. Never null (an empty set if the asset is missing).</summary>
    public static AdUnitIds Load()
    {
        AdUnitIds ids = Resources.Load<AdUnitIds>(ResourcePath);
        return ids != null ? ids : CreateInstance<AdUnitIds>();
    }

    /// <summary>Contents of UserSettings/AdMobKeys.json (read by the build step).</summary>
    [System.Serializable]
    public class LocalKeys
    {
        public string admobAndroidAppId = "";
        public string androidBannerAdUnitId = "";
        public string androidInterstitialAdUnitId = "";
        public string[] testDeviceHashedIds = new string[0];
    }
}
