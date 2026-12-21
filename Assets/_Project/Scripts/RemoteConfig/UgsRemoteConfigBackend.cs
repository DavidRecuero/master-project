using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.RemoteConfig;
using UnityEngine;
// Our own RemoteConfigService (global namespace) hides Unity's: this alias names Unity's one
using UgsRemoteConfig = Unity.Services.RemoteConfig.RemoteConfigService;

/// <summary>
/// IRemoteConfigBackend on top of Unity Remote Config. Needs the services started and the player signed in
/// (CloudSession does it in the Boot): the request goes with the player's token, so the server answers for the
/// environment of the sign-in ("development" in the Editor and development builds, "production" in release).
///
/// Remote Config doesn't take the environment name, only its ID. Without an ID it uses the one of the sign-in;
/// with one (BootManager inspector) it asks that environment for sure. The log shows the environment that answered.
///
/// The player ID goes as the custom user ID, so Game Overrides can target one player:
/// user.customUserId == '&lt;player ID&gt;' (testers, the tribunal's accounts). Unity already has this ID: nothing new
/// leaves the device.
/// </summary>
public class UgsRemoteConfigBackend : IRemoteConfigBackend
{
    // "app" attributes of the JEXL conditions (app.appVersion). The "user" ones are PlayerAttributes
    private struct AppAttributes
    {
        public string appVersion;
    }

    private readonly string _environmentId;

    /// <param name="environmentId">Remote Config environment ID (a UUID). Null or empty: the environment of the sign-in.</param>
    public UgsRemoteConfigBackend(string environmentId = null)
    {
        _environmentId = environmentId;
    }

    public async Task<RemoteValues> FetchAsync(PlayerAttributes attributes)
    {
        if (!string.IsNullOrWhiteSpace(_environmentId))
            UgsRemoteConfig.Instance.SetEnvironmentID(_environmentId.Trim());

        // user.customUserId in the JEXL conditions
        string playerId = AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : null;
        if (!string.IsNullOrEmpty(playerId)) UgsRemoteConfig.Instance.SetCustomUserId(playerId);

        var app = new AppAttributes { appVersion = Application.version };
        RuntimeConfig config = await UgsRemoteConfig.Instance.FetchConfigsAsync(attributes, app);

        // Cached / Default mean the server didn't answer: the device copy is RemoteConfigService's job
        if (config == null || config.origin != ConfigOrigin.Remote)
            throw new InvalidOperationException($"No answer from Remote Config (origin: {(config != null ? config.origin.ToString() : "none")}).");

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string key in config.GetKeys())
        {
            string value = Read(config, key);
            if (value != null) values[key] = value;
        }

        Debug.Log($"[RemoteConfig] Downloaded {values.Count} keys for {attributes} (environment: {config.environmentId}, assignment: {config.assignmentId}).");
        return new RemoteValues(values);
    }

    // Numbers and booleans come as text ("4", "True"); a JSON value as its JSON text
    private static string Read(RuntimeConfig config, string key)
    {
        try
        {
            return config.GetString(key, null);
        }
        catch (Exception)
        {
            return config.GetJson(key, null);
        }
    }
}
