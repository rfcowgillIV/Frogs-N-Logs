using UnityEngine;

// SpecialCoat (added Dec 2026): skins that do something. The Rainbow frog slowly goes through
// every colour, the Comet frog leaves stardust behind him, and the Galaxy frog twinkles now and
// then. (GameDirector puts this on.)
public class SpecialCoat : MonoBehaviour
{
    public static void On(FrogState f, string skin)
    {
        if (f.Object == null) return;
        SpecialCoat coat = f.Object.GetComponent<SpecialCoat>();
        bool wanted = (skin == "skin.rainbow" || skin == "skin.comet" || skin == "skin.galaxy") && Heroes.Of(f.Hero).model == null;
        if (!wanted) { if (coat != null) { coat.enabled = false; Destroy(coat); } return; }
        if (coat == null) coat = f.Object.AddComponent<SpecialCoat>();
        coat.frog = f;
        coat.rainbow = skin == "skin.rainbow";
        coat.galaxy = skin == "skin.galaxy";
        coat.skins = null;
    }

    private FrogState frog;
    private bool rainbow, galaxy;
    private Renderer[] skins;
    private MaterialPropertyBlock block;
    private Vector3 last;
    private float dustAt;

    void LateUpdate()
    {
        if (frog == null) return;
        if (rainbow) Colours();
        else if (galaxy) Stars();
        else Dust();
    }

    private void Colours()
    {
        if (skins == null) skins = GetComponentsInChildren<Renderer>(true);
        if (block == null) block = new MaterialPropertyBlock();
        Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.11f, 1f), 0.62f, 1f) * 1.25f;
        c.a = 1f;
        foreach (Renderer r in skins)
        {
            if (r == null || r is LineRenderer || r is ParticleSystemRenderer) continue;
            if (frog.Hat != null && r.transform.IsChildOf(frog.Hat.transform)) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_Color", c);
            block.SetColor("_Recolor", c);
            r.SetPropertyBlock(block);
        }
    }

    private void Stars()
    {
        if (Time.time < dustAt) return;
        dustAt = Time.time + 0.55f;
        using (Online.Hush()) StoryPuffs.Twinkle(transform.position + Vector3.up * 0.6f, 1);
    }

    private void Dust()
    {
        float moved = (transform.position - last).magnitude;
        last = transform.position;
        if (moved < 0.01f || Time.time < dustAt) return;
        dustAt = Time.time + 0.09f;
        StoryPuffs.Twinkle(transform.position + Vector3.up * 0.4f, 2);
    }
}

// The propeller on the propeller cap. It goes faster when he does.
public class Propeller : MonoBehaviour
{
    private Vector3 last;
    private float speed = 200f;

    void Update()
    {
        float going = Time.deltaTime > 0f ? (transform.position - last).magnitude / Time.deltaTime : 0f;
        last = transform.position;
        speed = Mathf.Lerp(speed, 160f + Mathf.Min(going, 12f) * 150f, 1f - Mathf.Exp(-4f * Time.deltaTime));
        transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
    }
}
