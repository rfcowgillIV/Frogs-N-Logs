using UnityEngine;

// PlatformAchievements (added Dec 2026): the game's achievements as platform trophies.
//
// Each achievement has an id ready for every store that has trophies:
//
//   Game Center (iPhone, iPad, Apple TV, Mac)   com.rfcowgilliv.frogsnlogs.<id>
//   Google Play Games (Android)                 filled in from the Play Console once the
//                                               game is set up there (ids look like CgkI...)
//   Steam (if the game goes on Steam)           ACH_<ID>
//   PlayStation / Xbox                          console versions only (they need Unity Pro
//                                               and a developer account with Sony / Microsoft)
//
// Nothing is sent anywhere yet: each platform switches on once its account is set up (Apple's
// developer setup is on hold). Until then achievements still unlock in the game, with their
// rewards (Rewards.cs). When a platform does switch on, SyncAll() sends every achievement
// already earned, so nobody loses progress.
//
// To switch Game Center on later: create the achievements in App Store Connect with the ids
// below, then add FROGS_GAMECENTER to Player Settings > Scripting Define Symbols for the
// Apple builds.
public static class PlatformAchievements
{
    public const string AppleIdPrefix = "com.rfcowgilliv.frogsnlogs.";

    // Google Play Games ids come from the Play Console; fill these in when it's set up.
    private static readonly string[][] GooglePlayIds =
    {
        // new[] { "first", "CgkI..." },
    };

    public static string AppleId(string id) { return AppleIdPrefix + id; }
    public static string SteamId(string id) { return "ACH_" + id.ToUpperInvariant(); }

    public static string GooglePlayId(string id)
    {
        foreach (string[] pair in GooglePlayIds) if (pair[0] == id) return pair[1];
        return null;
    }

    // True when this build sends trophies to a platform.
    public static bool Enabled
    {
        get
        {
#if FROGS_GAMECENTER && (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    private static bool signedIn;

    // Called when an achievement unlocks in the game.
    public static void Report(string id)
    {
        if (!Enabled) return;
#if FROGS_GAMECENTER && (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
        if (!signedIn) { SignIn(); return; } // SyncAll after sign-in covers this one
        Social.ReportProgress(AppleId(id), 100.0, ok => { if (!ok) Debug.Log("[Trophies] Couldn't report " + id); });
#endif
    }

    // Sign in to the platform (Game Center shows its own banner) and send everything earned.
    public static void SignIn()
    {
        if (!Enabled) return;
#if FROGS_GAMECENTER && (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
        Social.localUser.Authenticate(ok =>
        {
            signedIn = ok;
            if (ok) SyncAll();
        });
#endif
    }

    public static void SyncAll()
    {
        if (!Enabled) return;
        foreach (string[] a in Achievements.All)
        {
            if (Achievements.Has(a[0])) Report(a[0]);
        }
    }
}
