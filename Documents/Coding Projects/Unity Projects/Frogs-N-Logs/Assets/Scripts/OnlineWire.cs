using System;
using System.Text;
using UnityEngine;

// Dec 2026: playing online. This is the envelope everything travels in: numbers, places and words
// packed small, and unpacked again at the other end in the same order. (Who sends what: Online.cs.)
//
// Reading past the end, or anything else that doesn't add up, sets Bad and gives back zeros. What
// comes down the line is from another computer, so it's never trusted to be the right length.
public class Wire
{
    public byte[] Data = new byte[64];      // (it grows)
    public int Length;                      // how much there is
    public int At;                          // how far we've read
    public bool Bad { get; private set; }

    public Wire Start()
    {
        Length = At = 0;
        Bad = false;
        return this;
    }

    // Somebody else's bytes, to read.
    public Wire Take(byte[] from, int start, int length)
    {
        Start();
        Need(length);
        Buffer.BlockCopy(from, start, Data, 0, length);
        Length = length;
        return this;
    }

    public byte[] Copy()
    {
        var b = new byte[Length];
        Buffer.BlockCopy(Data, 0, b, 0, Length);
        return b;
    }

    public bool More { get { return !Bad && At < Length; } }

    private void Need(int n)
    {
        if (n < 0 || Length + n <= Data.Length) return;
        Array.Resize(ref Data, Mathf.NextPowerOfTwo(Length + n));
    }

    private bool Has(int n)
    {
        if (!Bad && At + n <= Length) return true;
        Bad = true;
        return false;
    }

    // ------------------------------------------------------------ whole numbers

    public Wire U8(int v) { Need(1); Data[Length++] = (byte)Mathf.Clamp(v, 0, 255); return this; }
    public int U8() { return Has(1) ? Data[At++] : 0; }
    public Wire Flag(bool v) { return U8(v ? 1 : 0); }
    public bool Flag() { return U8() != 0; }

    public Wire U16(int v)
    {
        Need(2);
        v = Mathf.Clamp(v, 0, 65535);
        Data[Length++] = (byte)v;
        Data[Length++] = (byte)(v >> 8);
        return this;
    }
    public int U16()
    {
        if (!Has(2)) return 0;
        int v = Data[At] | Data[At + 1] << 8;
        At += 2;
        return v;
    }

    public Wire I16(int v) { return U16(Mathf.Clamp(v, -32768, 32767) + 32768); }
    public int I16() { return Bad ? 0 : U16() - (Bad ? 0 : 32768); }

    public Wire U32(uint v)
    {
        Need(4);
        for (int i = 0; i < 4; i++) Data[Length++] = (byte)(v >> (8 * i));
        return this;
    }
    public uint U32()
    {
        if (!Has(4)) return 0;
        uint v = 0;
        for (int i = 0; i < 4; i++) v |= (uint)Data[At++] << (8 * i);
        return v;
    }

    // Over the top of something already written (a count that wasn't known yet).
    public void Patch(int where, int v) { Data[where] = (byte)Mathf.Clamp(v, 0, 255); }

    // ------------------------------------------------------------ fractions

    public Wire Half(float v) { return U16(Mathf.FloatToHalf(v)); }
    public float Half()
    {
        float v = Mathf.HalfToFloat((ushort)U16());
        return float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;
    }

    // 0 to 1, in one byte.
    public Wire Part(float v) { return U8(Mathf.RoundToInt(Mathf.Clamp01(v) * 255f)); }
    public float Part() { return U8() / 255f; }

    // Seconds, to the thousandth (good for 49 days).
    public Wire Clock(double v) { return U32((uint)(Math.Max(0.0, v) * 1000.0)); }
    public double Clock() { return U32() / 1000.0; }

    // ------------------------------------------------------------ places and turns

    // A place in the world, to the centimetre (up to 327 m away).
    public Wire Place(Vector3 v) { return I16(Mathf.RoundToInt(v.x * 100f)).I16(Mathf.RoundToInt(v.y * 100f)).I16(Mathf.RoundToInt(v.z * 100f)); }
    public Vector3 Place() { float x = I16(), y = I16(), z = I16(); return new Vector3(x, y, z) * 0.01f; }

    // Something close by (within 8 m), to a quarter of a millimetre.
    public Wire Near(Vector3 v) { return I16(Mathf.RoundToInt(v.x * 4000f)).I16(Mathf.RoundToInt(v.y * 4000f)).I16(Mathf.RoundToInt(v.z * 4000f)); }
    public Vector3 Near() { float x = I16(), y = I16(), z = I16(); return new Vector3(x, y, z) / 4000f; }
    public static bool IsNear(Vector3 v) { return Mathf.Abs(v.x) < 8f && Mathf.Abs(v.y) < 8f && Mathf.Abs(v.z) < 8f; }

    public Wire Size(Vector3 v) { return Half(v.x).Half(v.y).Half(v.z); }
    public Vector3 Size() { float x = Half(), y = Half(), z = Half(); return new Vector3(x, y, z); }

    // Which way it's turned: the three smallest of a quaternion's four numbers (the biggest can be worked out).
    public Wire Turn(Quaternion q)
    {
        float[] v = turning;
        v[0] = q.x; v[1] = q.y; v[2] = q.z; v[3] = q.w;
        int big = 0;
        for (int i = 1; i < 4; i++) if (Mathf.Abs(v[i]) > Mathf.Abs(v[big])) big = i;
        float sign = v[big] < 0f ? -1f : 1f;
        uint bits = (uint)big;
        for (int i = 0, shift = 2; i < 4; i++)
        {
            if (i == big) continue;
            bits |= (uint)Mathf.Clamp(Mathf.RoundToInt((v[i] * sign / 0.70711f + 1f) * 511.5f), 0, 1023) << shift;
            shift += 10;
        }
        return U32(bits);
    }
    private static readonly float[] turning = new float[4];

    public Quaternion Turn()
    {
        uint bits = U32();
        if (Bad) return Quaternion.identity;
        int big = (int)(bits & 3);
        float sum = 0f;
        for (int i = 0, shift = 2; i < 4; i++)
        {
            if (i == big) continue;
            float f = ((bits >> shift & 1023) / 511.5f - 1f) * 0.70711f;
            turning[i] = f;
            sum += f * f;
            shift += 10;
        }
        turning[big] = Mathf.Sqrt(Mathf.Max(0f, 1f - sum));
        return new Quaternion(turning[0], turning[1], turning[2], turning[3]);
    }

    // A compass direction, in degrees.
    public Wire Yaw(float degrees) { return U8(Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / 360f * 256f) % 256); }
    public float Yaw() { return U8() / 256f * 360f; }

    // ------------------------------------------------------------ colours and words

    // (Some of the glows are brighter than white.)
    public Wire Hue(Color c) { return Half(c.r).Half(c.g).Half(c.b).Half(c.a); }
    public Color Hue() { float r = Half(), g = Half(), b = Half(), a = Half(); return new Color(r, g, b, a); }

    public Wire Text(string s)
    {
        s = s ?? "";
        byte[] b = Encoding.UTF8.GetBytes(s);
        int n = Mathf.Min(b.Length, 1000);
        U16(n);
        Need(n);
        Buffer.BlockCopy(b, 0, Data, Length, n);
        Length += n;
        return this;
    }

    public string Text()
    {
        int n = U16();
        if (n > 1000 || !Has(n)) { Bad = true; return ""; }
        string s = Encoding.UTF8.GetString(Data, At, n);
        At += n;
        return s;
    }

    // Another envelope inside this one...
    public Wire Inside(Wire other) { return U16(other.Length).Append(other); }

    // ...or just its contents, added on the end.
    public Wire Append(Wire other)
    {
        Need(other.Length);
        Buffer.BlockCopy(other.Data, 0, Data, Length, other.Length);
        Length += other.Length;
        return this;
    }

    public Wire Inside(Wire into, bool read)
    {
        int n = U16();
        if (!Has(n)) return into.Start();
        into.Take(Data, At, n);
        At += n;
        return into;
    }
}
