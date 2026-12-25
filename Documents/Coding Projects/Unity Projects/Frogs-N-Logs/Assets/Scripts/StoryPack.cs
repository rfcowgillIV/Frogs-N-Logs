using System.Text;
using UnityEngine;

// StoryPack (added Dec 2026): reads the Storybook models (Resources/Storybook/*.bytes).
//
// Two kinds. "FNL1" is what the sculpting tools write: everything in full. "FNL2" is what ships
// (tools/storybook/pack.py): the same points in the same order, but kept as small steps from one to
// the next, with the low and high halves side by side, because that squeezes much better. The
// models take less than half as long to download that way. Points are at most 1/16000 of the model's
// size out, and shading 1/5 of a degree, which is a lot less than anybody can see.
public static class StoryPack
{
    public class Part
    {
        public string name;
        public Vector3 pivot;
        public Vector3[] points, normals;
        public Color32[] colours;
        public ushort[] corners;
    }

    public static Part[] Read(byte[] data)
    {
        bool packed = data[3] == (byte)'2';
        int at = 4;
        var parts = new Part[Int(data, ref at)];
        for (int p = 0; p < parts.Length; p++)
        {
            var part = parts[p] = new Part();
            int letters = data[at++];
            part.name = Encoding.ASCII.GetString(data, at, letters);
            at += letters;
            part.pivot = Vector(data, ref at);
            int count = Int(data, ref at), corners = Int(data, ref at);
            part.points = new Vector3[count];
            part.normals = new Vector3[count];
            part.colours = new Color32[count];
            part.corners = new ushort[corners];
            if (packed) Unpack(data, ref at, part);
            else Plain(data, ref at, part);
        }
        return parts;
    }

    private static void Plain(byte[] data, ref int at, Part part)
    {
        for (int i = 0; i < part.points.Length; i++) part.points[i] = Vector(data, ref at);
        for (int i = 0; i < part.normals.Length; i++) part.normals[i] = Vector(data, ref at);
        Colours(data, ref at, part);
        for (int i = 0; i < part.corners.Length; i++, at += 2) part.corners[i] = (ushort)(data[at] | data[at + 1] << 8);
    }

    private static void Unpack(byte[] data, ref int at, Part part)
    {
        int count = part.points.Length;
        Vector3 low = Vector(data, ref at);
        float step = Single(data, ref at) / 16383f;

        int x = at, y = x + count * 2, z = y + count * 2, u = z + count * 2, v = u + count * 2;
        at = v + count * 2;
        int px = 0, py = 0, pz = 0, pu = 0, pv = 0;
        for (int i = 0; i < count; i++)
        {
            px += Step(data, x + i, count);
            py += Step(data, y + i, count);
            pz += Step(data, z + i, count);
            part.points[i] = new Vector3(low.x + px * step, low.y + py * step, low.z + pz * step);

            // The way it faces, folded flat onto a square.
            pu += Step(data, u + i, count);
            pv += Step(data, v + i, count);
            float nx = pu * (2f / 1023f) - 1f, ny = pv * (2f / 1023f) - 1f;
            float ax = nx < 0f ? -nx : nx, ay = ny < 0f ? -ny : ny, nz = 1f - ax - ay;
            if (nz < 0f)
            {
                nx = nx >= 0f ? 1f - ay : ay - 1f;
                ny = ny >= 0f ? 1f - ax : ax - 1f;
            }
            float length = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
            part.normals[i] = new Vector3(nx / length, ny / length, nz / length);
        }
        Colours(data, ref at, part);

        // Corners count back from the first point that hasn't been used yet.
        int corners = part.corners.Length, next = 0;
        for (int i = 0; i < corners; i++)
        {
            int corner = (next - Step(data, at + i, corners)) & 0xFFFF;
            part.corners[i] = (ushort)corner;
            if (corner >= next) next = corner + 1;
        }
        at += corners * 2;
    }

    private static void Colours(byte[] data, ref int at, Part part)
    {
        for (int i = 0; i < part.colours.Length; i++, at += 4) part.colours[i] = new Color32(data[at], data[at + 1], data[at + 2], data[at + 3]);
    }

    // One step, up or down: low halves first, then all the high halves.
    private static int Step(byte[] data, int at, int count)
    {
        int s = data[at] | data[at + count] << 8;
        return (s >> 1) ^ -(s & 1);
    }

    private static int Int(byte[] data, ref int at)
    {
        int n = data[at] | data[at + 1] << 8 | data[at + 2] << 16 | data[at + 3] << 24;
        at += 4;
        return n;
    }

    private static float Single(byte[] data, ref int at)
    {
        float f = System.BitConverter.ToSingle(data, at);
        at += 4;
        return f;
    }

    private static Vector3 Vector(byte[] data, ref int at)
    {
        float x = Single(data, ref at), y = Single(data, ref at), z = Single(data, ref at);
        return new Vector3(x, y, z);
    }
}
