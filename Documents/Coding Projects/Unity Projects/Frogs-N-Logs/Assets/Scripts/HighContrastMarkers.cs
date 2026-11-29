using System.Collections.Generic;
using UnityEngine;

// HighContrastMarkers (added Nov 2026): with Settings > Graphics > High contrast on, bright
// rings make the important things easy to spot: a gold ring around every fly, and a red ring
// on the ground under the bird, snakes and anything else that can catch the frog (the bird's
// ring also shows where it will land when it swoops).
//
// Lord of the rings, pond edition.
public class HighContrastMarkers : MonoBehaviour
{
    public static readonly Color FlyColor = new Color(1f, 0.85f, 0.2f, 0.95f);
    public static readonly Color DangerColor = new Color(1f, 0.25f, 0.2f, 0.95f);
    public const float FlyRingSize = 1.1f;
    public const float DangerRingSize = 2.6f;

    private static HighContrastMarkers instance;
    private static Material flyMaterial, dangerMaterial;
    private readonly List<LineRenderer> flyPool = new List<LineRenderer>();
    private readonly List<LineRenderer> dangerPool = new List<LineRenderer>();
    private GameObject[] dangers = new GameObject[0];
    private float dangerScanAt;

    // How many rings are showing (for the play tests).
    public static int FliesMarked { get; private set; }
    public static int DangersMarked { get; private set; }

    public static void Ensure()
    {
        if (instance != null) return;
        instance = new GameObject("High Contrast Markers").AddComponent<HighContrastMarkers>();
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void LateUpdate()
    {
        int flies = 0, danger = 0;
        GameState game = GameState.Current;
        bool show = GameSettings.HighContrast && game != null && game.IsPlaying && !ClockMode.Active;
        if (show)
        {
            Camera cam = Camera.main;
            GameObject player = SceneRefs.Player;
            float groundY = player != null ? player.transform.position.y + 0.08f : 0.08f;

            foreach (GameObject fly in FlySpawner.ActiveFlies)
            {
                if (fly == null || !fly.activeInHierarchy) continue;
                LineRenderer r = Ring(flyPool, flies++, true);
                r.transform.position = fly.transform.position;
                // Flies are in the air: their rings face the camera.
                if (cam != null) r.transform.rotation = cam.transform.rotation;
            }

            if (Time.time >= dangerScanAt)
            {
                dangerScanAt = Time.time + 0.25f;
                dangers = GameObject.FindGameObjectsWithTag("Enemy");
            }
            foreach (GameObject d in dangers)
            {
                if (d == null || !d.activeInHierarchy) continue;
                LineRenderer r = Ring(dangerPool, danger++, false);
                Vector3 p = d.transform.position;
                r.transform.position = new Vector3(p.x, groundY, p.z); // flat on the ground below it
            }
        }
        Hide(flyPool, flies);
        Hide(dangerPool, danger);
        FliesMarked = flies;
        DangersMarked = danger;
    }

    private static void Hide(List<LineRenderer> pool, int from)
    {
        for (int i = from; i < pool.Count; i++)
        {
            if (pool[i].enabled) pool[i].enabled = false;
        }
    }

    // A loop of line (the same glowing line as the pike's warning ring): around a fly it
    // stands up facing the camera, under a danger it lies on the ground.
    private LineRenderer Ring(List<LineRenderer> pool, int index, bool fly)
    {
        while (pool.Count <= index)
        {
            var go = new GameObject(fly ? "Fly Ring" : "Danger Ring");
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<LineRenderer>();
            r.loop = true;
            r.useWorldSpace = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            const int points = 32;
            r.positionCount = points;
            float radius = (fly ? FlyRingSize : DangerRingSize) * 0.5f;
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                r.SetPosition(i, fly ? new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f)
                                     : new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            r.widthMultiplier = fly ? 0.07f : 0.16f;
            if (flyMaterial == null) flyMaterial = PowerUpSpawner.Glow(FlyColor, 2f);
            if (dangerMaterial == null) dangerMaterial = PowerUpSpawner.Glow(DangerColor, 2f);
            r.sharedMaterial = fly ? flyMaterial : dangerMaterial;
            pool.Add(r);
        }
        LineRenderer ring = pool[index];
        ring.enabled = true;
        return ring;
    }
}
