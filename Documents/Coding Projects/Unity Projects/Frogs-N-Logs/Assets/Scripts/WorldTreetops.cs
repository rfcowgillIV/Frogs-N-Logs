using System.Collections.Generic;
using UnityEngine;

// WorldTreetops (added Dec 2026): Level 11, Treetops. Up out of the desert and into the jungle.
//
//   Leaves      leap from one to the next. The small yellow ones tip up if you hang about
//   Branches    long and steady: a good place to catch your breath
//   Gliding     press jump again in the air, and float further
//   Flytraps    eat your flies, and snap at you if you stand too close
//   Gusts       of wind now and then
//
// Miss, and it's a long way down: two flies lighter, back on the last leaf you stood on.
public class WorldTreetops : World
{
    protected override Vector2 Size { get { return new Vector2(33f, 27f); } }
    protected override Vector3 StartSpot { get { return new Vector3(-24f, 0f, -16f); } }
    public override float Ground(float x, float z) { return 0.12f; }
    public override float Grass(float x, float z) { return 0f; }
    protected override bool ShowsWater { get { return false; } }
    protected override bool ShowsGround { get { return false; } }
    protected override bool BuddyComes { get { return false; } } // no head for heights
    public override bool CanGlide { get { return true; } }
    protected override bool FallsAt(Vector3 at) { return true; }

    private readonly List<Leaf> leaves = new List<Leaf>();
    private class Trap { public Transform root, jawL, jawR; public float nextBite, snapAt = -10f, near; public StrikeZone zone; }
    private readonly List<Trap> traps = new List<Trap>();
    private float gustAt, gustEnds = -1f;
    private Vector3 gust;
    private ParticleSystem blowing;
    public int LeafCount { get { return leaves.Count; } }

    protected override void Build()
    {
        // Far below: the tops of the trees, sinking into green mist.
        string[] below = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "TwistedTree_1" };
        for (int i = 0; i < 90; i++)
        {
            float x = Range(-52f, 52f), z = Range(-44f, 48f);
            GameObject t = Plant(below[i % below.Length], x, z, Range(2.2f, 3.4f));
            if (t != null) t.transform.position = new Vector3(x, Storybook.BaseWater - Range(17f, 23f), z);
        }
        // Four great trunks come up through it all, with a platform round each.
        var trunks = new[] { new Vector2(-13f, 5f), new Vector2(12f, -7f), new Vector2(21f, 15f), new Vector2(-24f, -16f) };
        foreach (Vector2 t in trunks)
        {
            GameObject column = Prop("TreeColumn", t.x, t.y, Range(0f, 360f), 1.35f, t.x < -23f ? 0f : 0.95f, 0.05f, 0.25f);
            var ring = new GameObject("Tree fork").AddComponent<Platform>();
            ring.transform.SetParent(transform, false);
            ring.transform.position = new Vector3(t.x, Storybook.BaseWater + 0.12f, t.y);
            ring.Half = Vector2.one * 2.6f;
            ring.Top = 0.12f;
            if (column == null) Debug.Log("[Worlds] (no tree column)");
        }
        // Leaves on a jittered grid between them, with some left out; then keep only those you can get to.
        var spots = new List<Vector3>();       // x, z, radius
        foreach (Vector2 t in trunks) spots.Add(new Vector3(t.x, t.y, 2.6f));
        for (float z = -25f; z <= 25.5f; z += 4.2f)
            for (float x = -31f; x <= 31f; x += 4.5f)
            {
                float px = x + Range(-0.8f, 0.8f) + (Mathf.RoundToInt(z / 4.2f) % 2 == 0 ? 0f : 2.2f), pz = z + Range(-0.7f, 0.7f);
                if (px > 32f || Range(0f, 1f) < 0.24f) continue;
                bool clash = false;
                foreach (Vector2 t in trunks) if ((new Vector2(px, pz) - t).magnitude < 4.2f) clash = true;
                if (clash) continue;
                spots.Add(new Vector3(px, pz, Range(0f, 1f) < 0.24f ? 1.15f : Range(1.5f, 2.0f)));
            }
        foreach (int i in Reachable(spots, 3))
        {
            if (i < trunks.Length) continue;
            Vector3 s = spots[i];
            leaves.Add(Leaf.Create(transform, new Vector3(s.x, Storybook.BaseWater + 0.10f + Range(-0.04f, 0.10f), s.y), s.z, s.z < 1.3f, Range(0f, 360f)));
        }
        // Branches: long steady walks.
        foreach (Vector4 b in new[] { new Vector4(-6.5f, 6.5f, 8f, 3.4f), new Vector4(5.4f, -9f, 188f, 3.4f), new Vector4(15f, 18.4f, 28f, 3.4f), new Vector4(-17.6f, -13.2f, -24f, 3.4f) })
        {
            GameObject g = StoryModel.Build("Branch", transform, 0.05f);
            var p = new GameObject("Branch").AddComponent<Platform>();
            p.transform.SetParent(transform, false);
            p.transform.position = new Vector3(b.x, Storybook.BaseWater - 0.05f, b.y);
            p.transform.rotation = Quaternion.Euler(0f, b.z, 0f);
            p.Round = false;
            p.Half = new Vector2(b.w + 1f, 0.75f);
            p.Top = 0.34f;
            if (g != null) { g.transform.SetParent(p.transform, false); g.transform.localScale = Vector3.one * 1.25f; }
        }
        // Flytraps beside some of the leaves.
        for (int i = 6; i < leaves.Count && traps.Count < 7; i += Mathf.Max(5, leaves.Count / 8))
        {
            Leaf l = leaves[i];
            if (l.Tippy || FlatDistance(l.transform.position, StartSpot) < 9f) continue;
            GameObject g = StoryModel.Build("Flytrap", transform, 0.35f);
            if (g == null) break;
            Vector3 at = l.transform.position + Quaternion.Euler(0f, Range(0f, 360f), 0f) * Vector3.forward * (l.Half.x + 0.35f);
            g.transform.position = at + Vector3.down * 0.2f;
            g.transform.rotation = Quaternion.LookRotation(Flat(l.transform.position - at));
            g.transform.localScale = Vector3.one * 1.35f;
            traps.Add(new Trap { root = g.transform, jawL = g.transform.Find("Rig/JawTop"), jawR = g.transform.Find("Rig/JawBottom"), nextBite = Time.time + Range(4f, 9f) });
        }
        blowing = WorldBits.Stream(transform, "Leaves on the wind", new Color(0.66f, 0.86f, 0.36f, 0.95f), 0f, 2f, 11f, 0.22f, 0.05f, 5f, 160);
        var shape = blowing.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(24f, 3f, 1f);
        gustAt = Time.time + 14f;
    }

    // Everything you can get to from the start in single leaps (edges less than "gap" metres apart).
    private static List<int> Reachable(List<Vector3> spots, int start)
    {
        var found = new List<int> { start };
        var seen = new HashSet<int> { start };
        for (int k = 0; k < found.Count; k++)
        {
            Vector3 a = spots[found[k]];
            for (int i = 0; i < spots.Count; i++)
            {
                if (seen.Contains(i)) continue;
                Vector3 b = spots[i];
                if (new Vector2(a.x - b.x, a.y - b.y).magnitude - a.z - b.z > 2.1f) continue;
                seen.Add(i);
                found.Add(i);
            }
        }
        return found;
    }

    protected override Vector3 OpenPush(Vector3 at) { return Vector3.zero; }
    protected override string FallText { get { return "A long way down! -" + FallCost + " flies"; } }

    protected override Vector3 SafeSpot(Vector3 last)
    {
        // The nearest steady leaf to where he last stood.
        float best = 99f;
        Vector3 to = StartSpot;
        foreach (Platform p in Platform.All)
        {
            if (!p.Solid || (p is Leaf && ((Leaf)p).Tippy)) continue;
            float d = FlatDistance(p.transform.position, last);
            if (d < best) { best = d; to = p.transform.position; }
        }
        return to;
    }

    protected override void Tick(float dt)
    {
        bool blows = Time.time < gustEnds;
        if (Time.time > gustAt)
        {
            float a = Random.Range(0f, 360f);
            gust = Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.5f;
            gustEnds = Time.time + 2.6f;
            gustAt = Time.time + Random.Range(13f, 20f);
            FrogEffects.Say("A gust of wind! Sit tight!");
            AudioDirector.Play("Wind", 0.6f);
        }
        var emission = blowing.emission;
        emission.rateOverTime = blows ? 45f : 0f;
        if (gust != Vector3.zero)
        {
            blowing.transform.rotation = Quaternion.LookRotation(gust);
            blowing.transform.position = Frogs.Middle - gust.normalized * 11f + Vector3.up * 1.5f;
        }
        foreach (Trap t in traps) Mind(t, dt);
    }

    // On a friend's screen: leaves dip under whoever's on them, and tip when the host says so.
    protected override void Watch(float dt)
    {
        foreach (FrogState f in Frogs.All)
        {
            if (!f.CopyRiding || f.CopyUp) continue;
            Platform on = Platform.Under(f.Position);
            if (on != null) on.Stood(dt);
        }
    }

    public override void Hear(int what, Wire w)
    {
        int i = w.U8();
        if (what == 2 && i < leaves.Count) leaves[i].Tip();
    }

    protected override void TickFrog(float dt)
    {
        // He holds on tight when he's sitting still; it only carries him off while he's hopping about.
        if (Time.time < gustEnds) Shove(gust * (Frogs.Now.Body == null || Frogs.Now.Body.CurrentSpeed > 0.6f || FrogUp ? 1f : 0.06f), 0.1f);
    }

    private void Mind(Trap t, float dt)
    {
        // Open wide, wobbling a little; shut tight for a moment after a snap.
        float since = Time.time - t.snapAt, open = since < 0.1f ? 1f - since * 10f : since < 1.1f ? 0f : Mathf.Clamp01((since - 1.1f) * 1.6f);
        float wide = 34f * open + Mathf.Sin(Time.time * 2.2f + t.nextBite) * 3f * open;
        if (t.zone != null && !t.zone.Struck) wide += Mathf.Sin(Time.time * 40f) * 5f;
        if (t.jawL != null) t.jawL.localRotation = Quaternion.Euler(-wide, 0f, 0f);
        if (t.jawR != null) t.jawR.localRotation = Quaternion.Euler(wide * 0.6f, 0f, 0f);
        Vector3 mouth = t.root.position + t.root.forward * 0.5f;
        // Too close for too long.
        FrogState near = Frogs.Nearest(mouth) ?? Frogs.One;
        bool sitting;
        using (Frogs.TurnOf(near)) sitting = FlatDistance(mouth, near.Position) < 1.9f && !FrogUp;
        if (sitting && t.zone == null && since > 1.6f)
        {
            t.near += dt;
            if (t.near > 0.7f)
            {
                t.near = 0f;
                Vector3 at = mouth;
                at.y = Storybook.BaseWater + 0.36f;
                t.zone = StrikeZone.Create(at, 1.75f, WorldBits.Hard(1.4f, 1.1f, 0.85f), StrikeZone.Kind.Flytrap);
            }
        }
        else t.near = Mathf.Max(0f, t.near - dt);
        if (t.zone != null && t.zone.Struck) { t.snapAt = Time.time; t.zone = null; }
        // Helps itself to a passing fly.
        if (Time.time < t.nextBite) return;
        t.nextBite = Time.time + Random.Range(5f, 9f);
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null || FlatDistance(fly.transform.position, mouth) > 3f) continue;
            t.snapAt = Time.time;
            if (FlatDistance(mouth, near.Position) < 14f) AudioDirector.Play("Snap", 0.5f);
            FlySpawner.Recycle(fly);
            break;
        }
    }

    // Flies buzz about over the leaves.
    public override Vector3 FlySpot()
    {
        Vector2 o = Random.insideUnitCircle * 1.3f;
        Vector3 p = leaves.Count > 0 ? leaves[Random.Range(0, leaves.Count)].transform.position : Vector3.zero;
        return new Vector3(p.x + o.x, 0f, p.z + o.y);
    }

    public override Vector3 GoodieSpot()
    {
        for (int i = 0; i < 20 && leaves.Count > 0; i++)
        {
            Leaf l = leaves[Random.Range(0, leaves.Count)];
            if (!l.Tippy) return Flat(l.transform.position);
        }
        return StartSpot;
    }

    public override FlyKind.Type FlyRoll(float roll) { return roll < 0.08f ? FlyKind.Type.Bee : roll < 0.30f ? FlyKind.Type.Dragonfly : FlyKind.Type.Fly; }

    // ------------------------------------------------------------ leaves

    public class Leaf : Platform, IRunsItself
    {
        public bool Tippy { get; private set; }
        private Transform model;
        private float weight, dip, stood, tippedAt = -10f, phase, height;
        private Quaternion level;

        public static Leaf Create(Transform parent, Vector3 at, float radius, bool tippy, float turn)
        {
            var go = new GameObject(tippy ? "Tippy leaf" : "Leaf");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var l = go.AddComponent<Leaf>();
            l.Tippy = tippy;
            l.height = at.y;
            l.phase = turn;
            l.Half = Vector2.one * radius;
            l.Top = 0.07f;
            GameObject m = StoryModel.Build("BigLeaf", go.transform, 0.18f);
            if (m == null)
            {
                m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(go.transform, false);
                m.transform.localScale = new Vector3(radius * 2f, 0.05f, radius * 2f);
            }
            else m.transform.localScale = Vector3.one * radius;
            m.transform.localRotation = l.level = Quaternion.Euler(0f, turn, 0f);
            if (tippy) WorldBits.Paint(m, new Color(1f, 0.86f, 0.25f), 0.75f);
            l.model = m.transform;
            return l;
        }

        private float lastStood = -10f;
        private Vector3 lean;

        void Update()
        {
            bool on = Time.time - lastStood < 0.12f;
            weight = Mathf.Lerp(weight, on ? 1f : 0f, 1f - Mathf.Exp(-8f * Time.deltaTime));
            float since = Time.time - tippedAt;
            bool tipped = since < 2.6f;
            Solid = !(since < 2.2f);
            float over = tipped ? Mathf.Sin(Mathf.Clamp01(since / 2.6f) * Mathf.PI) * 78f : 0f;
            if (!on) stood = Mathf.Max(0f, stood - Time.deltaTime);
            float shake = Tippy && stood > 0.6f && !tipped ? Mathf.Sin(Time.time * 32f) * 4f : 0f;
            transform.position = new Vector3(transform.position.x, height - weight * 0.10f + Mathf.Sin(Time.time * 1.2f + phase) * 0.025f, transform.position.z);
            model.localRotation = Quaternion.Euler(shake + over, 0f, Mathf.Sin(Time.time * 0.9f + phase) * 1.5f) * level;
        }

        public override void Stood(float dt)
        {
            lastStood = Time.time;
            if (!Tippy) return;
            stood += dt;
            if (stood < 1.7f || Online.Guest) return;
            Tip();
            WorldTreetops w = Active as WorldTreetops;
            if (w != null) Online.Odd(2, o => o.U8(w.leaves.IndexOf(this)));
            AudioDirector.Play("Rustle", 0.8f);
        }

        public void Tip()
        {
            stood = 0f;
            tippedAt = Time.time;
            Solid = false;
        }
    }
}
