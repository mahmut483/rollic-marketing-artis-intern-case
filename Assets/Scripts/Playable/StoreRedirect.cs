using UnityEngine;

/// <summary>
/// Sends the player to the store. Exported with Luna Playable (add the LUNA_PLAYABLE scripting define),
/// it calls Luna's install API, which opens the right store on each ad network; anywhere else it opens the URL.
/// </summary>
internal static class StoreRedirect
{
    internal static void Open(PlayableConfig config)
    {
#if LUNA_PLAYABLE
        Luna.Unity.Playable.InstallFullGame();
#else
        string url = Application.platform == RuntimePlatform.IPhonePlayer ? config.iosStoreUrl : config.androidStoreUrl;
        if (Application.isEditor && !config.openStoreInEditor)
        {
            Debug.Log($"[Playable] Store redirect: {url}");
            return;
        }
        Application.OpenURL(url);
#endif
    }

    /// <summary>Tells the ad network the playable is over (the end card is up).</summary>
    internal static void GameEnded()
    {
#if LUNA_PLAYABLE
        Luna.Unity.LifeCycle.GameEnded();
#endif
    }
}
