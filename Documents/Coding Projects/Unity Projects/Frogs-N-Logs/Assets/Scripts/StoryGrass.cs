using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// StoryGrass (added Dec 2026): a real meadow. Tufts of grass grow everywhere that isn't pond,
// sway in the wind and bend out of the way (FrogsGrass.shader does the moving).
//
// The meadow is cut into 8 m tiles so only the ones on screen are drawn. Each tile's tufts are
// shuffled, so a lower graphics setting simply draws the first part of each tile:
// High all of it, Medium about 70%, Low about 40%.
public class StoryGrass : MonoBehaviour
{
    public static StoryGrass Instance { get; private set; }
    public static int BladeCount { get; private set; }

    private const float Tile = 8f;
    private const int BladesPerTuft = 5;

    private class Patch { public Mesh mesh; public int indices; public MeshRenderer renderer; }
    private readonly List<Patch> patches = new List<Patch>();
    private Material material;
    private bool finished;
    public bool Ready { get { return finished; } }

    void Awake() { Instance = this; }

    // Dec 2026: Chapter 2 grows its own. "field" says how much grass a spot has: 0 none, 1 the
    // usual meadow, 2 up to your ears. (null = no grass at all here)
    private System.Func<float, float, float> field;
    private bool underwater;
    private Coroutine growing;

    public void Regrow(System.Func<float, float, float> newField, bool growsUnderwater, bool meadow = false) // (meadow: the pond's own)
    {
        if (growing != null) StopCoroutine(growing);
        foreach (Patch p in patches)
        {
            if (p.renderer != null) Destroy(p.renderer.gameObject);
            if (p.mesh != null) Destroy(p.mesh);
        }
        patches.Clear();
        BladeCount = 0;
        field = newField;
        underwater = growsUnderwater;
        finished = (field == null && !meadow) || material == null;
        if (!finished) growing = StartCoroutine(GrowAll(16));
    }

    IEnumerator Start()
    {
        Shader shader = Resources.Load<Shader>("FrogsGrass");
        if (shader == null || !shader.isSupported) yield break;
        material = new Material(shader) { hideFlags = HideFlags.DontSave };
        yield return null; // (after the scenery and the height map)
        growing = StartCoroutine(GrowAll(10));
    }

    private IEnumerator GrowAll(int aFrame)
    {
        finished = false;

        bool lightDevice = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;
        float perMetre = lightDevice ? 5f : 9.5f;
        float half = PlayArea.StageHalfSize[PlayArea.StageHalfSize.Length - 1] + 1f;
        int tiles = Mathf.CeilToInt(half * 2f / Tile);
        var random = new System.Random(20261223);
        BladeCount = 0;
        int made = 0;
        for (int tz = 0; tz < tiles; tz++)
        {
            for (int tx = 0; tx < tiles; tx++)
            {
                Grow(new Vector2(-half + tx * Tile, -half + tz * Tile), Mathf.RoundToInt(perMetre * Tile * Tile), random);
                if (++made % aFrame == 0) yield return null; // a few tiles a frame, so nothing stutters
            }
        }
        finished = true;
        ApplyTier(GraphicsManager.ActiveTier);
        Debug.Log("[Storybook] The meadow has " + BladeCount + " blades of grass");
    }

    void OnDestroy()
    {
        foreach (Patch p in patches) if (p.mesh != null) Destroy(p.mesh);
        if (material != null) Destroy(material);
        if (Instance == this) Instance = null;
    }

    private void Grow(Vector2 corner, int tufts, System.Random random)
    {
        var pos = new List<Vector3>(tufts * BladesPerTuft * 3);
        var col = new List<Color32>(pos.Capacity);
        for (int t = 0; t < tufts; t++)
        {
            float x = corner.x + (float)random.NextDouble() * Tile, z = corner.y + (float)random.NextDouble() * Tile;
            // Clumps and clearings, so it looks grown rather than mown.
            float thick = Mathf.PerlinNoise(x * 0.23f + 50f, z * 0.23f + 50f);
            if (random.NextDouble() > 0.45 + thick * 0.8) continue;
            float much = field != null ? field(x, z) : 1f;
            if (much <= 0f || (much < 1f && random.NextDouble() > much)) continue;
            float ground = Storybook.HeightAt(x, z);
            float above = ground - Storybook.BaseWater;
            if (above < 0.022f && !underwater) continue; // the bank is sandy
            float shore = underwater ? 1f : Mathf.InverseLerp(0.022f, 0.05f, above);
            float tall = Mathf.Lerp(0.14f, 0.34f, thick) * Mathf.Lerp(0.6f, 1f, shore) * (0.8f + 0.5f * (float)random.NextDouble());
            if (much > 1f) tall = Mathf.Min(tall * much, 0.95f);
            byte dry = (byte)(Mathf.Clamp01(Mathf.PerlinNoise(x * 0.09f + 9f, z * 0.09f + 9f) * 1.5f - 0.55f + (float)random.NextDouble() * 0.25f) * 255f);
            for (int b = 0; b < BladesPerTuft; b++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2f, out_ = (float)random.NextDouble() * 0.11f;
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                float bh = tall * (0.65f + 0.5f * (float)random.NextDouble());
                float w = 0.022f + 0.016f * (float)random.NextDouble();
                var root = new Vector3(x + cx * out_, ground - 0.02f, z + cz * out_);
                var side = new Vector3(-cz * w, 0f, cx * w);
                byte tint = (byte)random.Next(256), height = (byte)Mathf.Clamp(bh * 255f, 0f, 255f);
                pos.Add(root - side); col.Add(new Color32(0, tint, dry, height));
                pos.Add(root + side); col.Add(new Color32(0, tint, dry, height));
                // the tip leans outwards from the tuft
                pos.Add(root + new Vector3(cx * bh * 0.42f, bh, cz * bh * 0.42f)); col.Add(new Color32(255, tint, dry, height));
            }
        }
        if (pos.Count == 0) return;
        var indices = new ushort[pos.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = (ushort)i;
        var mesh = new Mesh { name = "Meadow tile", hideFlags = HideFlags.DontSave };
        mesh.SetVertices(pos);
        mesh.SetColors(col);
        mesh.SetIndices(indices, MeshTopology.Triangles, 0);
        Bounds bounds = mesh.bounds;
        bounds.Expand(0.8f);
        mesh.bounds = bounds;

        var go = new GameObject("Grass");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        patches.Add(new Patch { mesh = mesh, indices = indices.Length, renderer = r });
        BladeCount += indices.Length / 3;
    }

    public static void ApplyTier(GraphicsTier tier)
    {
        if (Instance == null) return;
        float share = tier == GraphicsTier.Low ? 0.4f : tier == GraphicsTier.Medium ? 0.7f : 1f;
        int step = BladesPerTuft * 3;
        foreach (Patch p in Instance.patches)
        {
            int count = Mathf.CeilToInt(p.indices * share / step) * step;
            Bounds bounds = p.mesh.bounds;
            p.mesh.SetSubMesh(0, new SubMeshDescriptor(0, Mathf.Min(count, p.indices)) { bounds = bounds, vertexCount = p.mesh.vertexCount }, MeshUpdateFlags.DontRecalculateBounds);
        }
    }
}
