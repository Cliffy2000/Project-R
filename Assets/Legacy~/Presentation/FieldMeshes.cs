// Procedural meshes for the field: flat shapes in a camera-facing plane.
// Colors are sRGB vertex colors (see FieldUnlit.shader).

using System.Collections.Generic;
using UnityEngine;

namespace AdvDeck.Presentation
{
    public sealed class MeshBuilder
    {
        public readonly List<Vector3> Verts = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Tris = new List<int>();

        public void Clear() { Verts.Clear(); Colors.Clear(); Tris.Clear(); }

        public int V(Vector3 p, Color c) { Verts.Add(p); Colors.Add(c); return Verts.Count - 1; }

        public void Tri(int a, int b, int c) { Tris.Add(a); Tris.Add(b); Tris.Add(c); }

        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        // Rounded rectangle centered on (cx, cy): top corners radius rt, bottom corners rb.
        public void RoundedRect(float cx, float cy, float w, float h, float rt, float rb, Color c, float z = 0f, int seg = 10)
        {
            rt = Mathf.Min(rt, w * 0.5f, h * 0.5f);
            rb = Mathf.Min(rb, w * 0.5f, h * 0.5f);
            int center = V(new Vector3(cx, cy, z), c);
            var ring = new List<int>();
            float l = cx - w / 2, r = cx + w / 2, b = cy - h / 2, t = cy + h / 2;
            Corner(ring, r - rt, t - rt, rt, 0f, 90f, c, z, seg);     // top right
            Corner(ring, l + rt, t - rt, rt, 90f, 180f, c, z, seg);   // top left
            Corner(ring, l + rb, b + rb, rb, 180f, 270f, c, z, seg);  // bottom left
            Corner(ring, r - rb, b + rb, rb, 270f, 360f, c, z, seg);  // bottom right
            for (int i = 0; i < ring.Count; i++) Tri(center, ring[i], ring[(i + 1) % ring.Count]);
        }

        void Corner(List<int> ring, float ox, float oy, float rad, float a0, float a1, Color c, float z, int seg)
        {
            int n = rad <= 1e-5f ? 0 : seg;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, n == 0 ? 0f : (float)i / n);
                ring.Add(V(new Vector3(ox + Mathf.Cos(a) * rad, oy + Mathf.Sin(a) * rad, z), c));
            }
        }

        // Filled ellipse; center and rim colors interpolate radially (radial-gradient closest-side).
        public void Ellipse(float cx, float cy, float rx, float ry, Color center, Color rim, float z = 0f, int seg = 28)
        {
            int c0 = V(new Vector3(cx, cy, z), center);
            int first = Verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = Mathf.PI * 2f * i / seg;
                V(new Vector3(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry, z), rim);
            }
            for (int i = 0; i < seg; i++) Tri(c0, first + i, first + (i + 1) % seg);
        }

        // A stroked line segment with round caps.
        public void Line(Vector2 a, Vector2 b, float width, Color c, float z = 0f)
        {
            Vector2 d = (b - a);
            float len = d.magnitude;
            if (len < 1e-6f) return;
            Vector2 n = new Vector2(-d.y, d.x) / len * (width / 2);
            int i0 = V(new Vector3(a.x + n.x, a.y + n.y, z), c);
            int i1 = V(new Vector3(b.x + n.x, b.y + n.y, z), c);
            int i2 = V(new Vector3(b.x - n.x, b.y - n.y, z), c);
            int i3 = V(new Vector3(a.x - n.x, a.y - n.y, z), c);
            Quad(i0, i1, i2, i3);
            Ellipse(a.x, a.y, width / 2, width / 2, c, c, z, 8);
            Ellipse(b.x, b.y, width / 2, width / 2, c, c, z, 8);
        }

        public void ApplyTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = Verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(Verts);
            mesh.SetColors(Colors);
            mesh.SetTriangles(Tris, 0, true);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f); // never culled
        }
    }
}
