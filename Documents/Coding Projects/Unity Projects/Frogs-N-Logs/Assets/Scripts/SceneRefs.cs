using UnityEngine;

// SceneRefs (added Nov 2026): the frog, the bird and the fly spawner, looked up once and
// remembered. About 30 places used to search the whole level for them, many of them every
// frame; now they ask here, and the search only runs again if the level was reloaded (Unity
// reports a destroyed object as null, so the remembered one is dropped automatically) or the
// object was switched off (then, as before, a search finds nothing until it's back).
//
// Why look for the frog every frame when you know exactly where it sits? On its log.
public static class SceneRefs
{
    private static GameObject player;
    private static BirdMovement bird;
    private static FlySpawner flySpawner;

    // The frog (tagged "Player"), or null if there isn't one. When people are playing together,
    // the one whose turn it is (FrogState.cs).
    public static GameObject Player
    {
        get
        {
            GameObject now = Frogs.Now.Object;
            if (now != null) return now.activeInHierarchy ? now : null;
            if (player == null || !player.activeInHierarchy) player = GameObject.FindWithTag("Player");
            return player;
        }
    }

    public static BirdMovement Bird
    {
        get
        {
            if (bird == null || !bird.gameObject.activeInHierarchy) bird = Object.FindFirstObjectByType<BirdMovement>();
            return bird;
        }
    }

    public static FlySpawner FlySpawner
    {
        get
        {
            if (flySpawner == null || !flySpawner.gameObject.activeInHierarchy) flySpawner = Object.FindFirstObjectByType<FlySpawner>();
            return flySpawner;
        }
    }
}
