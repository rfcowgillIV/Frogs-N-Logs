using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// StoryModel (added Dec 2026): the Storybook look's own models - the frog, his acorn cap,
// Biscuit the dog, the mossy log, the snake's head and the flies.
//
// They were sculpted for this game (tools/storybook/sculpt.py blends soft shapes together,
// like clay, and paints the colours straight onto the model), so nothing here needs a credit.
// Each file in Resources/Storybook is a list of parts with a pivot, so legs, ears and wings
// can move on their own (StorybookFrog.cs, StorybookDog.cs, StoryFly.cs).
public static class StoryModel
{
    private class Part
    {
        public string name;
        public Vector3 pivot;
        public Mesh mesh;
    }

    private static readonly Dictionary<string, List<Part>> loaded = new Dictionary<string, List<Part>>();
    private static readonly Dictionary<string, Material> inked = new Dictionary<string, Material>();
    private static Shader inkShader;

    public static bool Exists(string name) { return Load(name) != null; }

    // The same model with different paint on it (Dec 2026: the frog's patterned coats, made by
    // tools/storybook/coats.py). A coat is just a colour for every point, in order; null is his own.
    public static void Repaint(GameObject model, string name, string coat)
    {
        List<Part> parts = Load(name, coat);
        Transform rig = model != null ? model.transform.Find("Rig") : null;
        if (parts == null || rig == null) return;
        foreach (Part part in parts)
        {
            Transform t = rig.Find(part.name);
            MeshFilter f = t != null ? t.GetComponent<MeshFilter>() : null;
            if (f != null && f.sharedMesh != part.mesh) f.sharedMesh = part.mesh;
        }
    }

    private static List<Part> Load(string name, string coat = null)
    {
        List<Part> parts;
        string key = coat == null ? name : name + "|" + coat;
        TextAsset paint = null;
        if (loaded.TryGetValue(key, out parts) && (parts == null || parts.Count == 0 || parts[0].mesh != null)) return parts;
        parts = null;
        var file = Resources.Load<TextAsset>("Storybook/" + name);
        if (coat != null) paint = Resources.Load<TextAsset>("Storybook/Coats/" + coat);
        if (file == null || (coat != null && paint == null)) Debug.LogWarning("[Storybook] Missing model " + key);
        else
        {
            parts = new List<Part>();
            byte[] data = file.bytes, colours = paint != null ? paint.bytes : null;
            int point = 0;
            using (var r = new System.IO.BinaryReader(new System.IO.MemoryStream(data)))
            {
                r.ReadBytes(4); // "FNL1"
                int count = r.ReadInt32();
                for (int p = 0; p < count; p++)
                {
                    var part = new Part { name = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())) };
                    part.pivot = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    int verts = r.ReadInt32(), indices = r.ReadInt32();
                    var pos = new Vector3[verts];
                    var normal = new Vector3[verts];
                    var color = new Color32[verts];
                    var tris = new ushort[indices];
                    for (int i = 0; i < verts; i++) pos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int i = 0; i < verts; i++) normal[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int i = 0; i < verts; i++) color[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    if (colours != null)
                        for (int i = 0; i < verts && point + 3 < colours.Length; i++, point += 4)
                            color[i] = new Color32(colours[point], colours[point + 1], colours[point + 2], colours[point + 3]);
                    for (int i = 0; i < indices; i++) tris[i] = r.ReadUInt16();
                    var mesh = new Mesh { name = name + " " + part.name, hideFlags = HideFlags.DontSave };
                    mesh.SetVertices(pos);
                    mesh.SetNormals(normal);
                    mesh.SetColors(color);
                    mesh.SetTriangles(tris, 0);
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true); // the graphics card keeps it; free the copy
                    part.mesh = mesh;
                    parts.Add(part);
                }
            }
            Resources.UnloadAsset(file);
            if (paint != null) Resources.UnloadAsset(paint);
        }
        loaded[key] = parts;
        return parts;
    }

    // Build a model: a root, a "Rig" to bounce about, and one child per part.
    public static GameObject Build(string name, Transform parent, float shine = 0.25f, float recolorGain = 4.2f)
    {
        return Build(name, parent, Painted(shine, recolorGain));
    }

    public static GameObject Build(string name, Transform parent, Material material)
    {
        List<Part> parts = Load(name);
        if (parts == null) return null;
        var root = new GameObject(name);
        if (parent != null) root.transform.SetParent(parent, false);
        var rig = new GameObject("Rig").transform;
        rig.SetParent(root.transform, false);
        foreach (Part part in parts)
        {
            var go = new GameObject(part.name);
            go.transform.SetParent(rig, false);
            go.transform.localPosition = part.pivot;
            go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        return root;
    }

    // ------------------------------------------------------------ inked materials

    private static Material NewInk()
    {
        if (inkShader == null) inkShader = Resources.Load<Shader>("FrogsToonInk");
        return new Material(inkShader) { hideFlags = HideFlags.DontSave, enableInstancing = false };
    }

    // For models with their colours painted on.
    public static Material Painted(float shine, float recolorGain)
    {
        string key = "painted|" + shine + "|" + recolorGain;
        Material m;
        if (inked.TryGetValue(key, out m) && m != null) return m;
        m = NewInk();
        m.name = "Storybook painted";
        m.SetFloat("_VertexTint", 1f);
        m.SetFloat("_Shine", shine);
        m.SetFloat("_RecolorGain", recolorGain);
        inked[key] = m;
        return m;
    }

    // Trees, plants and rocks: painted the same way but without the outline, so the characters
    // stand out (and hundreds of plants stay cheap). One shared material for each kind, so
    // Autumn and Winter can repaint all the leaves, or put snow on all the rocks (Biome.cs).
    public static Material Scenery(string kind)
    {
        string key = "scenery|" + kind;
        Material m;
        if (inked.TryGetValue(key, out m) && m != null) return m;
        m = new Material(Resources.Load<Shader>("FrogsToon")) { hideFlags = HideFlags.DontSave, name = "Storybook " + kind };
        m.SetFloat("_VertexTint", 1f);
        m.SetFloat("_Shine", 0.03f);
        m.SetFloat("_RimStrength", 0.14f);
        m.SetFloat("_RecolorGain", kind == "rocks" ? 4.5f : 2.7f);
        inked[key] = m;
        OutlineScenery(sceneryOutlined);
        return m;
    }

    // On High the scenery gets a fine ink line as well (a second pass for every tree and rock,
    // but not the reeds: thin stalks turn into a dark tangle).
    private static bool sceneryOutlined;

    public static void OutlineScenery(bool on)
    {
        sceneryOutlined = on;
        if (inkShader == null) inkShader = Resources.Load<Shader>("FrogsToonInk");
        Shader wanted = on ? inkShader : Resources.Load<Shader>("FrogsToon");
        foreach (KeyValuePair<string, Material> pair in inked)
        {
            if (pair.Value == null || !pair.Key.StartsWith("scenery|") || pair.Key == "scenery|plants" || pair.Value.shader == wanted) continue;
            pair.Value.shader = wanted;
            pair.Value.SetFloat("_InkWidth", 0.8f);
        }
    }

    // One flat colour with an ink outline.
    public static Material Inked(Color color, float shine = 0.3f)
    {
        string key = "flat|" + color + "|" + shine;
        Material m;
        if (inked.TryGetValue(key, out m) && m != null) return m;
        m = NewInk();
        m.name = "Storybook flat";
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Shine", shine);
        inked[key] = m;
        return m;
    }

    // Give a cartoon-shaded model (the eagle, cat, wolf and fox) an ink outline too.
    public static void AddInk(Renderer r)
    {
        if (r == null) return;
        Material[] mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            Material source = mats[i];
            if (source == null || source.shader == null || source.shader.name != "Frogs/Toon") continue;
            string key = "from|" + source.GetInstanceID();
            Material m;
            if (!inked.TryGetValue(key, out m) || m == null)
            {
                m = NewInk();
                m.name = source.name + " (ink)";
                foreach (string f in new[] { "_Cutoff", "_Shine", "_RimStrength", "_ShadeLevel", "_Cull", "_RecolorGain" }) m.SetFloat(f, source.GetFloat(f));
                m.SetColor("_BaseColor", source.GetColor("_BaseColor"));
                m.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                inked[key] = m;
            }
            mats[i] = m;
        }
        r.sharedMaterials = mats;
    }
}
