using System.Collections.Generic;
using UnityEngine;

// Platform (added Dec 2026): something the frog can stand on in Chapter 2 - a floating log, a
// slab of ice, a big leaf, a spinning teacup. The frog's own body stays on the ground (as it
// always has); his picture is lifted on to the platform, and he moves along with it (World.cs).
public class Platform : MonoBehaviour
{
    public static readonly List<Platform> All = new List<Platform>();

    public bool Round = true;
    public Vector2 Half = Vector2.one;      // half length (x) and half width (z); round ones use x
    public float Top = 0.1f;                // how high the standing surface is above this object
    public Vector3 Velocity;                // metres a second; the frog rides along
    public float Spin;                      // degrees a second (teacups)
    public bool Solid = true;               // false while it's sunk, melted or tipped over

    protected virtual void OnEnable() { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    public float Height { get { return transform.position.y + Top; } }

    public bool Holds(Vector3 p, float spare = 0.22f)
    {
        if (!Solid) return false;
        Vector3 d = p - transform.position;
        d.y = 0f;
        if (Round) return d.sqrMagnitude <= (Half.x + spare) * (Half.x + spare);
        float along = Vector3.Dot(d, transform.right), across = Vector3.Dot(d, transform.forward);
        return Mathf.Abs(along) <= Half.x + spare && Mathf.Abs(across) <= Half.y + spare;
    }

    // The highest platform under a spot (null if there's nothing but ground, water or air).
    public static Platform Under(Vector3 p)
    {
        Platform best = null;
        foreach (Platform f in All)
        {
            if (f == null || !f.Holds(p)) continue;
            if (best == null || f.Height > best.Height) best = f;
        }
        return best;
    }

    // How fast this spot on the platform is moving.
    public virtual Vector3 VelocityAt(Vector3 p)
    {
        if (Spin == 0f) return Velocity;
        Vector3 d = p - transform.position;
        return Velocity + new Vector3(d.z, 0f, -d.x) * Spin * Mathf.Deg2Rad;
    }

    // Called every physics step while the frog is standing on it.
    public virtual void Stood(float dt) { }
}
