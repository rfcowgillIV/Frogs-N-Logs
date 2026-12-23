using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Storybook (added Dec 2026): version 2's look - a living picture-book diorama. This script
// looks after the parts that tie it together:
//   - a map of the ground's height, so the water knows how deep it is and the banks turn sandy
//   - who's bending the grass and rippling the water (the frog, his buddy, logs, the eagle...)
//   - each level's colours for grass, banks and leaf-shade
//   - slanting sunbeams, drifting pollen, and a soft-focus edge on powerful computers
// The rest: StoryModel.cs (characters), StoryGrass.cs, StoryEagle.cs, StoryArt.cs (menus).
public class Storybook : MonoBehaviour
{
    public static Storybook Instance { get; private set; }
    public static float BaseWater { get; private set; } = 0.98f;

    private static float[,] heights;
    private static Vector3 terrainAt, terrainSize;

    private Texture2D heightMap;
    private Transform beams;
    private Material beamMaterial;
    private Color beamColor;
    private ParticleSystem pollen;
    private DepthOfField focus;
    private readonly Vector4[] pushers = new Vector4[8];

    private struct World
    {
        public Color low, high, dry, shore, beam;
        public float height, wind, dapple, pollen;
    }

    private static Color C(int hex, float a = 1f)
    {
        return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);
    }

    private static World WorldFor(int level)
    {
        switch (level)
        {
            case 2: return new World { low = C(0x33501F), high = C(0x86A544), dry = C(0xA39A4E), shore = C(0x6A5432, 0.95f), beam = C(0xDDF2A0, 0.07f), height = 1.25f, wind = 0.6f, dapple = 0.75f, pollen = 6f };
            case 3: return new World { low = C(0x2F5A35), high = C(0x7DBB70), dry = C(0x9FB98A), shore = C(0x7D6C52, 0.9f), beam = C(0xA9C4FF, 0.07f), height = 1f, wind = 0.8f, dapple = 0.6f, pollen = 0f };
            case 5: return new World { low = C(0x8A5A1F), high = C(0xE3A341), dry = C(0xCF5B2C), shore = C(0x8A5F3A, 0.9f), beam = C(0xFFD9A0, 0.13f), height = 0.8f, wind = 1.3f, dapple = 0.9f, pollen = 8f };
            case 6: return new World { low = C(0xB4C8E0), high = C(0xF4F9FF), dry = C(0xDCE8F6), shore = C(0xCFD8E4, 0.35f), beam = C(0xE4EEFF, 0.05f), height = 0.5f, wind = 0.7f, dapple = 0.3f, pollen = 0f };
            default: return new World { low = C(0x4C7A22), high = C(0xA8CE4A), dry = C(0xD6CF66), shore = C(0xB8925C, 0.95f), beam = C(0xFFE9B8, 0.12f), height = 1f, wind = 1f, dapple = 0.85f, pollen = 10f };
        }
    }

    void Awake()
    {
        Instance = this;
        BakeHeights();
        SetWorld(1);
    }

    void Start()
    {
        gameObject.AddComponent<StoryGrass>();
        StoryEagle.Attach(SceneRefs.Bird);
        BuildBeams();
        BuildPollen();
        SetWorld(Biome.Current);
        ApplyTier(GraphicsManager.ActiveTier);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Shader.SetGlobalVector("_FrogsHeightArea", Vector4.zero);
        if (heightMap != null) Destroy(heightMap);
        if (shaped != null) Destroy(shaped);
        if (beamMaterial != null) Destroy(beamMaterial);
    }

    // ------------------------------------------------------------ the ground's shape

    private void BakeHeights()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null) return;
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Material mat = r.sharedMaterial;
            if (mat != null && mat.shader != null && mat.shader.name == "Frogs/ToonWater") { BaseWater = r.bounds.max.y; break; }
        }
        ShapePonds(t);
        TerrainData data = t.terrainData;
        int n = data.heightmapResolution;
        terrainAt = t.transform.position;
        terrainSize = data.size;
        int step = n > 1100 ? 2 : 1, m = (n - 1) / step + 1;
        heightMap = new Texture2D(m, m, TextureFormat.RHalf, false, true) { name = "Ground height", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        var px = new ushort[m * m];
        for (int y = 0; y < m; y++)
            for (int x = 0; x < m; x++) px[y * m + x] = Mathf.FloatToHalf(heights[y * step, x * step]);
        heightMap.SetPixelData(px, 0);
        heightMap.Apply(false, true);
        Shader.SetGlobalTexture("_FrogsHeight", heightMap);
        // (heights sit in the middle of the texture's pixels)
        float metres = terrainSize.x * m / (m - 1f), edge = 0.5f * terrainSize.x / (m - 1f);
        Shader.SetGlobalVector("_FrogsHeightArea", new Vector4(terrainAt.x - edge, terrainAt.z - edge, 1f / metres, 1f));
    }

    // The 2017 ground was almost flat, so the water showed through as dozens of ragged puddles.
    // This fills those in and scoops out a few proper ponds with sloping banks instead. Dry land
    // stays 5-8 cm above the water, so the Lake still floods all of it. Works on a copy of the
    // terrain (the level file is untouched), and it's the same every visit.
    private void ShapePonds(Terrain t)
    {
        TerrainData source = t.terrainData;
        int n = source.heightmapResolution;
        heights = source.GetHeights(0, 0, n, n);
        Vector3 size = source.size, at = t.transform.position;
        float top = 0f;
        foreach (float h in heights) top = Mathf.Max(top, h);
        float range = Mathf.Max(top * size.y * 1.05f, 2f); // a tighter range = much finer steps

        // x, z, radius
        var ponds = new[]
        {
            new Vector3(-9f, 9f, 5.5f), new Vector3(11f, 5f, 4f), new Vector3(3f, -11f, 4.6f), new Vector3(-17f, -8f, 4.6f),
            new Vector3(19f, -15f, 5f), new Vector3(16f, 20f, 4.6f), new Vector3(-20f, 21f, 4f),
            new Vector3(-33f, 4f, 4.6f), new Vector3(33f, 3f, 5f), new Vector3(3f, 33f, 4.6f), new Vector3(-6f, -34f, 5f),
            new Vector3(42f, -26f, 4f), new Vector3(-41f, -31f, 4.4f), new Vector3(-31f, 41f, 4.4f), new Vector3(33f, 41f, 4.4f),
        };
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                float x = at.x + size.x * i / (n - 1f), z = at.z + size.z * j / (n - 1f);
                float h = at.y + heights[j, i] * size.y;
                float dry = Mathf.Max(h, BaseWater + 0.05f + 0.03f * Mathf.PerlinNoise(x * 0.13f + 40f, z * 0.13f + 40f));
                // A wobbly blob for each pond; where two are close they run together.
                float wobble = (Mathf.PerlinNoise(x * 0.22f + 70f, z * 0.22f + 70f) - 0.5f) * 3.4f + (Mathf.PerlinNoise(x * 0.6f, z * 0.6f) - 0.5f) * 0.9f;
                float inside = -99f;
                foreach (Vector3 p in ponds)
                {
                    float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y));
                    inside = Mathf.Max(inside, p.z - d + wobble);
                }
                // Keep the frog's starting spot dry, and leave hills and slopes alone.
                inside -= Mathf.Clamp01(1f - Mathf.Sqrt(x * x + z * z) / 5f) * 6f;
                float dip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.6f, 2.2f, inside)) * Mathf.InverseLerp(BaseWater + 0.45f, BaseWater + 0.15f, h);
                heights[j, i] = Mathf.Clamp01((Mathf.Lerp(dry, BaseWater - 0.27f, dip) - at.y) / range);
            }
        }
        shaped = Instantiate(source);
        shaped.name = source.name + " (ponds)";
        shaped.hideFlags = HideFlags.DontSave;
        shaped.size = new Vector3(size.x, range, size.z);
        shaped.SetHeights(0, 0, heights);
        t.terrainData = shaped;
        var ground = t.GetComponent<TerrainCollider>();
        if (ground != null) ground.terrainData = shaped;
        Physics.SyncTransforms();
        Debug.Log("[Storybook] Ground " + size + " (" + n + " points a side), water at " + BaseWater.ToString("0.00") + ", tallest hill " + (top * size.y).ToString("0.0") + " m");
    }

    private TerrainData shaped;

    // Quick ground height (no physics, no terrain call), for planting the meadow.
    public static float HeightAt(float x, float z)
    {
        if (heights == null) return PowerUpSpawner.GroundHeight(new Vector3(x, 0f, z));
        int n = heights.GetLength(0);
        float u = Mathf.Clamp((x - terrainAt.x) / terrainSize.x * (n - 1), 0f, n - 1.001f);
        float v = Mathf.Clamp((z - terrainAt.z) / terrainSize.z * (n - 1), 0f, n - 1.001f);
        int i = (int)u, j = (int)v;
        float fu = u - i, fv = v - j;
        float h = Mathf.Lerp(Mathf.Lerp(heights[j, i], heights[j, i + 1], fu), Mathf.Lerp(heights[j + 1, i], heights[j + 1, i + 1], fu), fv);
        return terrainAt.y + h * terrainSize.y;
    }

    // ------------------------------------------------------------ each level's colours

    public static void SetWorld(int level)
    {
        World w = WorldFor(level);
        Shader.SetGlobalColor("_FrogsGrassLow", w.low);
        Shader.SetGlobalColor("_FrogsGrassHigh", w.high);
        Shader.SetGlobalColor("_FrogsGrassDry", w.dry);
        Shader.SetGlobalVector("_FrogsGrassShape", new Vector4(w.height, w.wind, 1.5f, 0f));
        Shader.SetGlobalColor("_FrogsShore", w.shore);
        Shader.SetGlobalVector("_FrogsDapple", new Vector4(w.dapple, 0.21f, 0.05f, 0f));
        if (Instance == null) return;
        Instance.beamColor = w.beam;
        if (Instance.pollen != null)
        {
            var emission = Instance.pollen.emission;
            emission.rateOverTime = w.pollen;
        }
    }

    public static void ApplyTier(GraphicsTier tier)
    {
        if (Instance == null) return;
        StoryGrass.ApplyTier(tier);
        // The meadow replaces the 2017 grass tufts.
        foreach (Terrain t in Terrain.activeTerrains) t.detailObjectDistance = 0f;
        bool pretty = tier != GraphicsTier.Low;
        if (Instance.beams != null) Instance.beams.gameObject.SetActive(pretty);
        if (Instance.pollen != null) Instance.pollen.gameObject.SetActive(pretty);
    }

    // ------------------------------------------------------------ sunbeams, pollen, soft focus

    private void BuildBeams()
    {
        Camera cam = Camera.main;
        Shader shader = Resources.Load<Shader>("FrogsStoryOverlay");
        if (cam == null || shader == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Sunbeams";
        Destroy(go.GetComponent<Collider>());
        beamMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
        beamMaterial.SetFloat("_Mode", 1f);
        beamMaterial.SetFloat("_Dst", (float)BlendMode.One);
        beamMaterial.SetFloat("_Test", (float)CompareFunction.Always);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = beamMaterial;
        r.shadowCastingMode = ShadowCastingMode.Off;
        beams = go.transform;
        beams.SetParent(cam.transform, false);
    }

    private void BuildPollen()
    {
        var go = new GameObject("Pollen");
        go.transform.SetParent(transform, false);
        pollen = go.AddComponent<ParticleSystem>();
        pollen.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = pollen.main;
        main.loop = true;
        main.startLifetime = 7f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new Color(1f, 0.95f, 0.65f, 0.75f);
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = pollen.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(30f, 3f, 24f);
        var noise = pollen.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 0.25f;
        var fade = pollen.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = SoftDot();
        r.shadowCastingMode = ShadowCastingMode.Off;
        pollen.Play();
    }

    private static Material softDot;

    // A soft round dot for particles (pollen, and dust behind the logs).
    public static Material SoftDot()
    {
        if (softDot != null) return softDot;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int i = 0; i < px.Length; i++)
        {
            float x = (i % n + 0.5f) / n * 2f - 1f, y = (i / n + 0.5f) / n * 2f - 1f;
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
            px[i] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(0f, 1f, a) * 255f));
        }
        tex.SetPixels32(px);
        tex.Apply();
        Material source = Resources.Load<Material>("Generated/ParticleURP");
        softDot = source != null ? new Material(source) : new Material(Shader.Find("Sprites/Default"));
        softDot.hideFlags = HideFlags.DontSave;
        if (softDot.HasProperty("_BaseMap")) softDot.SetTexture("_BaseMap", tex);
        if (softDot.HasProperty("_BaseColor")) softDot.SetColor("_BaseColor", Color.white);
        return softDot;
    }

    // Stylizer.BuildLook hands over the soft-focus effect: far-off ground melts away like the
    // edge of a miniature. Powerful computers only (High graphics in the desktop apps).
    public static bool SoftFocus = true; // (the play tests switch it off for pictures of the menus)
    public void UseFocus(DepthOfField dof) { focus = dof; }

    // ------------------------------------------------------------ every frame

    void LateUpdate()
    {
        Shader.SetGlobalVector("_FrogsHeightRange", new Vector4(terrainAt.y, terrainSize.y, Biome.WaterLevel, 0f));
        Push();

        Camera cam = Camera.main;
        if (cam == null) return;
        if (beams != null && beams.gameObject.activeSelf)
        {
            float d = cam.nearClipPlane + 0.35f, h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            beams.localPosition = new Vector3(0f, 0f, d);
            beams.localScale = new Vector3(h * cam.aspect * 1.02f, h * 1.02f, 1f);
            Color now = beamMaterial.GetColor("_BaseColor");
            beamMaterial.SetColor("_BaseColor", Color.Lerp(now, beamColor, Time.unscaledDeltaTime * 1.5f));
        }
        GameObject frog = SceneRefs.Player;
        if (frog == null) return;
        if (pollen != null) pollen.transform.position = frog.transform.position + Vector3.up * 1.8f;
        if (focus != null)
        {
            bool on = SoftFocus && GraphicsManager.ActiveTier == GraphicsTier.High && FollowCamera.ActiveView == CameraView.Classic
                      && !Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
            if (focus.active != on) focus.active = on;
            if (on)
            {
                float away = Vector3.Distance(cam.transform.position, frog.transform.position);
                focus.gaussianStart.Override(away * 1.25f);
                focus.gaussianEnd.Override(away * 2.3f);
            }
        }
    }

    private void Push()
    {
        int n = 0;
        GameObject frog = SceneRefs.Player;
        if (frog != null) Add(ref n, frog.transform.position, PlayerMovement.Airborne ? 0.6f : 1.15f);
        if (HelperBuddy.Current != null) Add(ref n, HelperBuddy.Current.transform.position, 0.95f);
        BirdMovement bird = SceneRefs.Bird;
        if (bird != null) Add(ref n, bird.transform.position, 2.6f * (1f - StoryEagle.Height / StoryEagle.GlideHeight));
        foreach (DriftingLog log in DriftingLog.All)
        {
            if (log == null || n >= pushers.Length - 1) break;
            // two spots along the log flatten the grass under it
            Add(ref n, log.transform.position + log.transform.right * 1.1f, 1.7f);
            Add(ref n, log.transform.position - log.transform.right * 1.1f, 1.7f);
        }
        while (n < pushers.Length) pushers[n++] = Vector4.zero;
        Shader.SetGlobalVectorArray("_FrogsPushers", pushers);
    }

    private void Add(ref int n, Vector3 p, float radius)
    {
        if (n >= pushers.Length || radius < 0.05f) return;
        pushers[n++] = new Vector4(p.x, p.y, p.z, radius);
    }
}
