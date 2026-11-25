using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Client.Field
{
    // Collects boxes, cylinders, roofs and the like into one vertex-coloured mesh, so a whole
    // zone of props is a single draw. Everything is added in the current Frame (set it to place
    // a prop, then add its parts around the origin). Faces are flat-shaded unless noted.
    public sealed class FieldMeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<int> triangles = new List<int>();

        public Matrix4x4 Frame = Matrix4x4.identity;

        public int TriangleCount => triangles.Count / 3;
        public bool IsEmpty => triangles.Count == 0;

        public void Place(float x, float y, float z, float yaw = 0f, float scale = 1f)
            => Frame = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);

        private int Vertex(Vector3 position, Vector3 normal, Color32 color)
        {
            vertices.Add(Frame.MultiplyPoint3x4(position));
            normals.Add(Frame.MultiplyVector(normal).normalized);
            colors.Add(color);
            return vertices.Count - 1;
        }

        // Corners clockwise seen from the front.
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Color32 col = color;
            int i = Vertex(a, n, col);
            Vertex(b, n, col);
            Vertex(c, n, col);
            Vertex(d, n, col);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        // Corners clockwise seen from the front.
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Color32 col = color;
            int i = Vertex(a, n, col);
            Vertex(b, n, col);
            Vertex(c, n, col);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        }

        public void Box(Vector3 center, Vector3 size, Color color) => Box(center, size, Quaternion.identity, color);

        public void Box(Vector3 center, Vector3 size, float yaw, Color color) => Box(center, size, Quaternion.Euler(0f, yaw, 0f), color);

        public void Box(Vector3 center, Vector3 size, Quaternion rotation, Color color)
        {
            Vector3 h = size * 0.5f;
            Face(center, rotation, Vector3.up, Vector3.forward, h.y, h.z, h.x, color);
            Face(center, rotation, Vector3.down, Vector3.forward, h.y, h.z, h.x, color);
            Face(center, rotation, Vector3.right, Vector3.up, h.x, h.y, h.z, color);
            Face(center, rotation, Vector3.left, Vector3.up, h.x, h.y, h.z, color);
            Face(center, rotation, Vector3.forward, Vector3.up, h.z, h.y, h.x, color);
            Face(center, rotation, Vector3.back, Vector3.up, h.z, h.y, h.x, color);
        }

        // One face of a box: out along n by distance, spanning halfV along v and halfU along n x v.
        private void Face(Vector3 center, Quaternion rotation, Vector3 n, Vector3 v, float distance, float halfV, float halfU, Color color)
        {
            Vector3 u = Vector3.Cross(n, v);
            Vector3 c = center + rotation * (n * distance);
            Vector3 du = rotation * (u * halfU), dv = rotation * (v * halfV);
            Quad(c - du - dv, c - du + dv, c + du + dv, c + du - dv, color);
        }

        // An upright cylinder (or a cone / tapered post with topRadius) standing on baseCenter,
        // smooth around its side.
        public void Cylinder(Vector3 baseCenter, float radius, float height, int sides, Color color, float topRadius = -1f, bool cap = true)
        {
            if (topRadius < 0f)
                topRadius = radius;
            Color32 col = color;
            float slope = (radius - topRadius) / Mathf.Max(height, 1e-4f);
            int first = vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vector3 n = new Vector3(dir.x, slope, dir.z).normalized;
                Vertex(baseCenter + dir * radius, n, col);
                Vertex(baseCenter + dir * topRadius + Vector3.up * height, n, col);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = first + i * 2;
                triangles.Add(a); triangles.Add(a + 3); triangles.Add(a + 1);
                triangles.Add(a); triangles.Add(a + 2); triangles.Add(a + 3);
            }
            if (cap && topRadius > 1e-4f)
                Disc(baseCenter + Vector3.up * height, topRadius, sides, color);
        }

        // An open tube standing on baseCenter whose colour runs from the bottom to the top (a beam
        // of light fading upward). Seen from both sides by shaders that do not cull.
        public void Tube(Vector3 baseCenter, float radius, float topRadius, float height, int sides, Color bottom, Color top)
        {
            int first = vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vertex(baseCenter + dir * radius, dir, bottom);
                Vertex(baseCenter + dir * topRadius + Vector3.up * height, dir, top);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = first + i * 2;
                triangles.Add(a); triangles.Add(a + 3); triangles.Add(a + 1);
                triangles.Add(a); triangles.Add(a + 2); triangles.Add(a + 3);
            }
        }

        // A flat disc facing up (or down).
        public void Disc(Vector3 center, float radius, int sides, Color color, bool down = false)
        {
            Color32 col = color;
            Vector3 n = down ? Vector3.down : Vector3.up;
            int c = Vertex(center, n, col);
            for (int i = 0; i <= sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                Vertex(center + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius, n, col);
            }
            for (int i = 0; i < sides; i++)
            {
                triangles.Add(c);
                triangles.Add(down ? c + 2 + i : c + 1 + i);
                triangles.Add(down ? c + 1 + i : c + 2 + i);
            }
        }

        // A round bar from one point to another (a log, a pole, a rail), capped at both ends.
        public void Rod(Vector3 from, Vector3 to, float radius, int sides, Color color, Color capColor)
        {
            Vector3 axis = to - from;
            float length = axis.magnitude;
            if (length < 1e-4f)
                return;
            Matrix4x4 outer = Frame;
            Frame = outer * Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, axis / length), Vector3.one);
            Cylinder(Vector3.zero, radius, length, sides, color, -1f, false);
            Disc(new Vector3(0f, length, 0f), radius, sides, capColor);
            Disc(Vector3.zero, radius, sides, capColor, true);
            Frame = outer;
        }

        // A quad whose colour runs from the edge a-b to the edge c-d (mist, a mountain's foot).
        public void GradientQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ab, Color cd)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = Vertex(a, n, ab);
            Vertex(b, n, ab);
            Vertex(c, n, cd);
            Vertex(d, n, cd);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        // Seen from both sides (cloth, a boat's planks).
        public void QuadTwoSided(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Quad(a, b, c, d, color);
            Quad(d, c, b, a, color);
        }

        // Moves into a frame placed inside the current one; returns the frame to put back after.
        public Matrix4x4 Enter(Vector3 position, Quaternion rotation)
        {
            Matrix4x4 outer = Frame;
            Frame = outer * Matrix4x4.TRS(position, rotation, Vector3.one);
            return outer;
        }

        // A flat ring facing up; the outer edge can take another colour (alpha 0 for a soft edge).
        public void Ring(Vector3 center, float inner, float outer, int sides, Color innerColor, Color outerColor)
        {
            int first = vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vertex(center + dir * inner, Vector3.up, innerColor);
                Vertex(center + dir * outer, Vector3.up, outerColor);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = first + i * 2;
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 3);
                triangles.Add(a); triangles.Add(a + 3); triangles.Add(a + 2);
            }
        }

        // A gabled roof on baseCenter: ridge along x, width (x) and depth (z) over all.
        public void Gable(Vector3 baseCenter, float width, float depth, float height, Color color, Color endColor)
        {
            float hx = width * 0.5f, hz = depth * 0.5f;
            Vector3 c = baseCenter;
            Vector3 sw = c + new Vector3(-hx, 0f, -hz), se = c + new Vector3(hx, 0f, -hz);
            Vector3 nw = c + new Vector3(-hx, 0f, hz), ne = c + new Vector3(hx, 0f, hz);
            Vector3 rw = c + new Vector3(-hx, height, 0f), re = c + new Vector3(hx, height, 0f);
            Quad(sw, rw, re, se, color);
            Quad(ne, re, rw, nw, color);
            Triangle(nw, rw, sw, endColor);
            Triangle(se, re, ne, endColor);
        }

        // A lumpy ball for foliage and rocks: a squashed double pyramid with a twisted waist.
        public void Blob(Vector3 center, Vector3 radii, int sides, Color color, int seed, bool smooth = true)
        {
            Color32 col = color;
            float twist = Hash(seed, 3) * Mathf.PI;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides + twist;
                float wobble = 0.82f + 0.36f * Hash(seed, 10 + i);
                ring[i] = center + new Vector3(Mathf.Sin(a) * radii.x * wobble, (Hash(seed, 40 + i) - 0.5f) * radii.y * 0.5f, Mathf.Cos(a) * radii.z * wobble);
            }
            Vector3 top = center + Vector3.up * radii.y, bottom = center - Vector3.up * radii.y * 0.7f;
            if (!smooth)
            {
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = ring[i], b = ring[(i + 1) % sides];
                    Triangle(a, b, top, color);
                    Triangle(b, a, bottom, color);
                }
                return;
            }

            int t = Vertex(top, Vector3.up, col);
            int bIndex = Vertex(bottom, Vector3.down, col);
            int first = vertices.Count;
            for (int i = 0; i < sides; i++)
                Vertex(ring[i], (ring[i] - center).normalized, col);
            for (int i = 0; i < sides; i++)
            {
                int a = first + i, b = first + (i + 1) % sides;
                triangles.Add(a); triangles.Add(b); triangles.Add(t);
                triangles.Add(b); triangles.Add(a); triangles.Add(bIndex);
            }
        }

        // A repeatable pseudo-random number in 0..1.
        public static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        // The colour made a little lighter or darker, repeatably.
        public static Color Vary(Color color, int seed, float amount = 0.08f)
        {
            float k = 1f + (Hash(seed, 77) - 0.5f) * 2f * amount;
            return new Color(color.r * k, color.g * k, color.b * k, color.a);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Clear()
        {
            vertices.Clear();
            normals.Clear();
            colors.Clear();
            triangles.Clear();
            Frame = Matrix4x4.identity;
        }
    }
}
