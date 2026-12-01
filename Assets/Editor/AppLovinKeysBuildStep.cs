using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Keeps the AppLovin MAX keys out of the (public) repo, like GameAnalyticsKeysBuildStep. Versioned EMPTY:
///   - MaxSdk/Resources/AppLovinSettings.asset (Integration Manager): SDK key and AdMob Android app ID.
///   - Resources/Ads/AdUnitIds.asset: the banner and interstitial ad unit IDs.
/// They are written only while an Android build runs, and emptied again when it ends.
///
/// Where the keys come from, in this order:
///   1. Environment variables APPLOVIN_SDK_KEY, ADMOB_ANDROID_APP_ID, MAX_ANDROID_BANNER_ID and
///      MAX_ANDROID_INTERSTITIAL_ID (CI, e.g. UGS Build Automation).
///   2. UserSettings/AppLovinKeys.json on this computer (UserSettings/ is in .gitignore).
///      Tools > Ads > Open Local Keys File creates it.
/// Without keys the build STOPS: with the AdMob adapter installed, an app without the AdMob app ID crashes on start.
///
/// If a build fails half-way, the keys could stay in the assets: the next editor reload empties them. Never
/// commit AppLovinSettings.asset or AdUnitIds.asset with keys in them (Tools > Ads > Check Keys).
/// </summary>
public class AppLovinKeysBuildStep : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public const string SdkKeyVariable = "APPLOVIN_SDK_KEY";
    public const string AdMobAppIdVariable = "ADMOB_ANDROID_APP_ID";
    public const string BannerVariable = "MAX_ANDROID_BANNER_ID";
    public const string InterstitialVariable = "MAX_ANDROID_INTERSTITIAL_ID";
    public const string AdUnitIdsAssetPath = "Assets/Resources/Ads/AdUnitIds.asset";
    private const string InjectedFlag = "PipeMess.AppLovinKeysInjected";

    // Before the other build steps (and before MAX writes the manifest), so the keys are there when they are read
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;

        // Stops the build instead of warning: with the AdMob adapter in the project, an app without the AdMob app ID
        // in its manifest crashes as soon as it opens (even with ads off in Remote Config)
        if (!TryGetKeys(out AdUnitIds.LocalKeys keys, out string source))
            throw new BuildFailedException($"[Ads] No AppLovin keys found (environment variables {SdkKeyVariable}, {AdMobAppIdVariable}... " +
                                           $"or {AdUnitIds.LocalKeysPath}). Tools > Ads > Open Local Keys File.");

        Write(keys);
        SessionState.SetBool(InjectedFlag, true);
        Debug.Log($"[Ads] AppLovin keys added to the build (from {source}).");
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;
        Clear();
    }

    /// <summary>Empties the keys if a build left them in the assets (failed build). Runs on every editor reload.</summary>
    [InitializeOnLoadMethod]
    private static void ClearLeftovers()
    {
        if (!SessionState.GetBool(InjectedFlag, false)) return;
        EditorApplication.delayCall += () =>
        {
            if (!BuildPipeline.isBuildingPlayer) Clear();
        };
    }

    [MenuItem("Tools/Ads/Open Local Keys File")]
    private static void OpenLocalKeysFile()
    {
        if (!File.Exists(AdUnitIds.LocalKeysPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AdUnitIds.LocalKeysPath));
            File.WriteAllText(AdUnitIds.LocalKeysPath, JsonUtility.ToJson(new AdUnitIds.LocalKeys(), true));
            Debug.Log($"[Ads] Created {AdUnitIds.LocalKeysPath}. Paste the SDK key, the AdMob app ID and the two ad unit IDs there.");
        }

        EditorUtility.RevealInFinder(Path.GetFullPath(AdUnitIds.LocalKeysPath));
    }

    [MenuItem("Tools/Ads/Check Keys")]
    private static void CheckKeys()
    {
        bool found = TryGetKeys(out _, out string source);
        AdUnitIds ids = LoadOrCreateAdUnitIds();
        bool inAssets = !string.IsNullOrEmpty(AppLovinSettings.Instance.SdkKey)
                        || !string.IsNullOrEmpty(AppLovinSettings.Instance.AdMobAndroidAppId)
                        || ids.HasBanner || ids.HasInterstitial;

        Debug.Log($"[Ads] Keys for the build: {(found ? "found in " + source : "NOT FOUND")} | " +
                  $"keys inside the assets: {(inAssets ? "YES (empty them before committing)" : "no (good)")}");
    }

    private static bool TryGetKeys(out AdUnitIds.LocalKeys keys, out string source)
    {
        keys = new AdUnitIds.LocalKeys
        {
            sdkKey = Environment.GetEnvironmentVariable(SdkKeyVariable),
            admobAndroidAppId = Environment.GetEnvironmentVariable(AdMobAppIdVariable),
            androidBannerAdUnitId = Environment.GetEnvironmentVariable(BannerVariable),
            androidInterstitialAdUnitId = Environment.GetEnvironmentVariable(InterstitialVariable),
        };
        source = "environment variables";
        if (IsComplete(keys)) return true;

        source = AdUnitIds.LocalKeysPath;
        if (!File.Exists(AdUnitIds.LocalKeysPath)) return false;

        try
        {
            keys = JsonUtility.FromJson<AdUnitIds.LocalKeys>(File.ReadAllText(AdUnitIds.LocalKeysPath));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Ads] Could not read {AdUnitIds.LocalKeysPath}: {e.Message}");
            return false;
        }

        return IsComplete(keys);
    }

    // The SDK key and the AdMob app ID are a must (without the app ID the AdMob SDK crashes the app on start)
    private static bool IsComplete(AdUnitIds.LocalKeys keys) =>
        keys != null && IsSet(keys.sdkKey) && IsSet(keys.admobAndroidAppId)
        && (IsSet(keys.androidBannerAdUnitId) || IsSet(keys.androidInterstitialAdUnitId));

    private static bool IsSet(string value) => !string.IsNullOrWhiteSpace(value);

    private static void Write(AdUnitIds.LocalKeys keys)
    {
        AppLovinSettings settings = AppLovinSettings.Instance;
        settings.SdkKey = keys.sdkKey.Trim();
        settings.AdMobAndroidAppId = keys.admobAndroidAppId.Trim();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);

        AdUnitIds ids = LoadOrCreateAdUnitIds();
        ids.androidBanner = keys.androidBannerAdUnitId?.Trim() ?? "";
        ids.androidInterstitial = keys.androidInterstitialAdUnitId?.Trim() ?? "";
        EditorUtility.SetDirty(ids);
        AssetDatabase.SaveAssetIfDirty(ids);
    }

    private static void Clear()
    {
        SessionState.EraseBool(InjectedFlag);

        AppLovinSettings settings = AppLovinSettings.Instance;
        if (!string.IsNullOrEmpty(settings.SdkKey) || !string.IsNullOrEmpty(settings.AdMobAndroidAppId))
        {
            settings.SdkKey = string.Empty;
            settings.AdMobAndroidAppId = string.Empty;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        AdUnitIds ids = AssetDatabase.LoadAssetAtPath<AdUnitIds>(AdUnitIdsAssetPath);
        if (ids != null && (ids.HasBanner || ids.HasInterstitial))
        {
            ids.androidBanner = string.Empty;
            ids.androidInterstitial = string.Empty;
            EditorUtility.SetDirty(ids);
            AssetDatabase.SaveAssetIfDirty(ids);
        }

        Debug.Log("[Ads] AppLovin keys removed from the assets after the build.");
    }

    private static AdUnitIds LoadOrCreateAdUnitIds()
    {
        AdUnitIds ids = AssetDatabase.LoadAssetAtPath<AdUnitIds>(AdUnitIdsAssetPath);
        if (ids != null) return ids;

        Directory.CreateDirectory(Path.GetDirectoryName(AdUnitIdsAssetPath));
        ids = ScriptableObject.CreateInstance<AdUnitIds>();
        AssetDatabase.CreateAsset(ids, AdUnitIdsAssetPath);
        return ids;
    }
}
