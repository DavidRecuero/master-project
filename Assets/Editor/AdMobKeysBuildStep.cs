using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Keeps the AdMob IDs out of the (public) repo, like GameAnalyticsKeysBuildStep. Versioned EMPTY:
///   - GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset (Assets > Google Mobile Ads > Settings): app ID.
///   - Resources/Ads/AdUnitIds.asset: the banner and interstitial ad unit IDs and the test devices.
/// They are written only while an Android build runs, and emptied again when it ends.
///
/// Where the keys come from, in this order:
///   1. Environment variables ADMOB_ANDROID_APP_ID, ADMOB_ANDROID_BANNER_ID and ADMOB_ANDROID_INTERSTITIAL_ID
///      (CI, e.g. UGS Build Automation).
///   2. UserSettings/AdMobKeys.json on this computer (UserSettings/ is in .gitignore).
///      Tools > Ads > Open Local Keys File creates it.
/// The build STOPS without the app ID (an app with the AdMob SDK but no app ID crashes on start) and, in release
/// builds, without the ad unit IDs (development builds use Google's demo units).
///
/// If a build fails half-way, the keys could stay in the assets: the next editor reload empties them. Never
/// commit those two assets with keys in them (Tools > Ads > Check Keys).
/// </summary>
public class AdMobKeysBuildStep : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public const string AppIdVariable = "ADMOB_ANDROID_APP_ID";
    public const string BannerVariable = "ADMOB_ANDROID_BANNER_ID";
    public const string InterstitialVariable = "ADMOB_ANDROID_INTERSTITIAL_ID";
    public const string AdUnitIdsAssetPath = "Assets/Resources/Ads/AdUnitIds.asset";
    public const string MobileAdsSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
    private const string AppIdField = "adMobAndroidAppId";
    private const string InjectedFlag = "PipeMess.AdMobKeysInjected";

    // Before the other build steps (and before the Google Mobile Ads plugin writes the manifest)
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;

        bool release = (report.summary.options & BuildOptions.Development) == 0;
        if (!TryGetKeys(out AdUnitIds.LocalKeys keys, out string source))
            throw new BuildFailedException($"[Ads] No AdMob app ID found (environment variable {AppIdVariable} or " +
                                           $"{AdUnitIds.LocalKeysPath}). Tools > Ads > Open Local Keys File.");

        if (release && !HasAdUnits(keys))
            throw new BuildFailedException($"[Ads] Release build without AdMob ad unit IDs ({BannerVariable}, {InterstitialVariable} " +
                                           $"or {AdUnitIds.LocalKeysPath}).");

        if (!WriteAppId(keys.admobAndroidAppId.Trim()))
            throw new BuildFailedException($"[Ads] {MobileAdsSettingsPath} not found: open Assets > Google Mobile Ads > Settings once.");

        WriteAdUnits(keys);
        SessionState.SetBool(InjectedFlag, true);
        Debug.Log($"[Ads] AdMob keys added to the build (from {source}){(release ? "" : ", demo ad units in this development build")}.");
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
            Debug.Log($"[Ads] Created {AdUnitIds.LocalKeysPath}. Paste the AdMob app ID, the two ad unit IDs and the test devices there.");
        }

        EditorUtility.RevealInFinder(Path.GetFullPath(AdUnitIds.LocalKeysPath));
    }

    [MenuItem("Tools/Ads/Check Keys")]
    private static void CheckKeys()
    {
        bool found = TryGetKeys(out AdUnitIds.LocalKeys keys, out string source);
        AdUnitIds ids = AssetDatabase.LoadAssetAtPath<AdUnitIds>(AdUnitIdsAssetPath);
        bool inAssets = !string.IsNullOrEmpty(ReadAppId())
                        || (ids != null && (!string.IsNullOrEmpty(ids.androidBanner) || !string.IsNullOrEmpty(ids.androidInterstitial)
                                            || ids.TestDevices.Length > 0));

        Debug.Log($"[Ads] App ID for the build: {(found ? "found in " + source : "NOT FOUND")} | " +
                  $"ad units for release builds: {(found && HasAdUnits(keys) ? "yes" : "NO")} | " +
                  $"keys inside the assets: {(inAssets ? "YES (empty them before committing)" : "no (good)")}");
    }

    private static bool TryGetKeys(out AdUnitIds.LocalKeys keys, out string source)
    {
        keys = new AdUnitIds.LocalKeys
        {
            admobAndroidAppId = Environment.GetEnvironmentVariable(AppIdVariable),
            androidBannerAdUnitId = Environment.GetEnvironmentVariable(BannerVariable),
            androidInterstitialAdUnitId = Environment.GetEnvironmentVariable(InterstitialVariable),
        };
        source = "environment variables";
        if (IsSet(keys.admobAndroidAppId)) return true;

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

        return keys != null && IsSet(keys.admobAndroidAppId);
    }

    private static bool HasAdUnits(AdUnitIds.LocalKeys keys) =>
        keys != null && (IsSet(keys.androidBannerAdUnitId) || IsSet(keys.androidInterstitialAdUnitId));

    private static bool IsSet(string value) => !string.IsNullOrWhiteSpace(value);

    // The plugin's settings class is internal: its field is written through SerializedObject
    private static bool WriteAppId(string appId)
    {
        var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MobileAdsSettingsPath);
        if (settings == null) return false;

        var so = new SerializedObject(settings);
        SerializedProperty property = so.FindProperty(AppIdField);
        if (property == null) return false;

        property.stringValue = appId;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
        return true;
    }

    private static string ReadAppId()
    {
        var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MobileAdsSettingsPath);
        return settings != null ? new SerializedObject(settings).FindProperty(AppIdField)?.stringValue : null;
    }

    private static void WriteAdUnits(AdUnitIds.LocalKeys keys)
    {
        AdUnitIds ids = LoadOrCreateAdUnitIds();
        ids.androidBanner = keys.androidBannerAdUnitId?.Trim() ?? "";
        ids.androidInterstitial = keys.androidInterstitialAdUnitId?.Trim() ?? "";
        ids.testDeviceHashedIds = keys.testDeviceHashedIds ?? new string[0];
        EditorUtility.SetDirty(ids);
        AssetDatabase.SaveAssetIfDirty(ids);
    }

    private static void Clear()
    {
        SessionState.EraseBool(InjectedFlag);

        if (!string.IsNullOrEmpty(ReadAppId())) WriteAppId(string.Empty);

        AdUnitIds ids = AssetDatabase.LoadAssetAtPath<AdUnitIds>(AdUnitIdsAssetPath);
        if (ids != null && (!string.IsNullOrEmpty(ids.androidBanner) || !string.IsNullOrEmpty(ids.androidInterstitial)
                            || ids.TestDevices.Length > 0))
        {
            ids.androidBanner = string.Empty;
            ids.androidInterstitial = string.Empty;
            ids.testDeviceHashedIds = new string[0];
            EditorUtility.SetDirty(ids);
            AssetDatabase.SaveAssetIfDirty(ids);
        }

        Debug.Log("[Ads] AdMob keys removed from the assets after the build.");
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
