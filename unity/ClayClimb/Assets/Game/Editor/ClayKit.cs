using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Clay look toolkit: rounded meshes, a hand-pressed clay normal map, clay materials,
    /// and the post-processing profile (warm grade, bloom, tilt-shift style depth of field).
    /// Everything is generated, so the look can be tuned from code and rebuilt in batch mode.
    /// </summary>
    public static class ClayKit
    {
        public const string Dir = "Assets/Game/Clay";
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
        static Texture2D clayNormal;

        public static void Begin()
        {
            Directory.CreateDirectory(Dir);
            Directory.CreateDirectory(Dir + "/Meshes");
            meshCache.Clear();
            clayNormal = ClayNormalMap();
        }

        // ---------------------------------------------------------------- materials
        public static Material Mat(string name, Color c, float smooth = 0.28f, float bump = 0.7f, Color? emission = null, float tiling = 1f)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 1f);
            if (bump > 0f && clayNormal != null)
            {
                m.SetTexture("_BumpMap", clayNormal);
                m.SetFloat("_BumpScale", bump);
                m.SetTextureScale("_BaseMap", Vector2.one * tiling);
                m.EnableKeyword("_NORMALMAP");
            }
            else m.DisableKeyword("_NORMALMAP");
            if (emission.HasValue)
            {
                m.SetColor("_EmissionColor", emission.Value);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Tileable "pressed by fingers" height field turned into a normal map.</summary>
        static Texture2D ClayNormalMap()
        {
            string path = Dir + "/ClayNormal.png";
            const int N = 512;
            var h = new float[N * N];
            var rnd = new System.Random(5);
            // soft lumpy noise (periodic value noise, 3 octaves)
            for (int o = 0; o < 3; o++)
            {
                int cells = 6 << o;
                float amp = 0.5f / (1 << o);
                var lat = new float[cells * cells];
                for (int i = 0; i < lat.Length; i++) lat[i] = (float)rnd.NextDouble();
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float fx = x * cells / (float)N, fy = y * cells / (float)N;
                        int x0 = (int)fx, y0 = (int)fy;
                        float tx = Smooth(fx - x0), ty = Smooth(fy - y0);
                        float a = lat[(y0 % cells) * cells + x0 % cells], b = lat[(y0 % cells) * cells + (x0 + 1) % cells];
                        float c = lat[((y0 + 1) % cells) * cells + x0 % cells], d = lat[((y0 + 1) % cells) * cells + (x0 + 1) % cells];
                        h[y * N + x] += amp * Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
                    }
            }
            // thumb presses: shallow oval dents with a soft rim, wrapped so the texture tiles
            for (int k = 0; k < 70; k++)
            {
                float cx = (float)rnd.NextDouble() * N, cy = (float)rnd.NextDouble() * N;
                float rx = 18 + (float)rnd.NextDouble() * 30, ry = rx * (0.55f + (float)rnd.NextDouble() * 0.4f);
                float ang = (float)rnd.NextDouble() * Mathf.PI;
                float depth = 0.12f + (float)rnd.NextDouble() * 0.12f;
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                int R = (int)rx + 4;
                for (int dy = -R; dy <= R; dy++)
                    for (int dx = -R; dx <= R; dx++)
                    {
                        float u = (dx * ca + dy * sa) / rx, v = (-dx * sa + dy * ca) / ry;
                        float r2 = u * u + v * v;
                        if (r2 > 1.6f) continue;
                        float dent = -depth * Mathf.Exp(-r2 * 2.5f) + depth * 0.25f * Mathf.Exp(-(r2 - 1f) * (r2 - 1f) * 12f);
                        int px = ((int)cx + dx + N * 4) % N, py = ((int)cy + dy + N * 4) % N;
                        h[py * N + px] += dent;
                    }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true);
            var px2 = new Color32[N * N];
            const float strength = 6f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float l = h[y * N + (x + N - 1) % N], r = h[y * N + (x + 1) % N];
                    float dn = h[((y + N - 1) % N) * N + x], up = h[((y + 1) % N) * N + x];
                    var n = new Vector3((l - r) * strength, (dn - up) * strength, 1f).normalized;
                    px2[y * N + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), (byte)((n.z * 0.5f + 0.5f) * 255), 255);
                }
            tex.SetPixels32(px2);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.NormalMap;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float Smooth(float t) => t * t * (3 - 2 * t);

        // ---------------------------------------------------------------- meshes
        /// <summary>Box with rounded edges (real size in meters), lumpy by "wobble" so it looks hand made.</summary>
        public static Mesh RoundedBox(Vector3 size, float radius, int seg = 6, float wobble = 0f, int seed = 0)
        {
            string key = $"rb_{size.x:0.###}_{size.y:0.###}_{size.z:0.###}_{radius:0.###}_{seg}_{wobble:0.###}_{seed}";
            if (meshCache.TryGetValue(key, out var cached)) return cached;
            radius = Mathf.Min(radius, size.x / 2, size.y / 2, size.z / 2);
            Vector3 inner = size / 2 - Vector3.one * radius;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            int res = seg * 2 + 2;
            var rnd = new System.Random(seed);
            float ph1 = (float)rnd.NextDouble() * 10, ph2 = (float)rnd.NextDouble() * 10;
            // 6 faces of a subdivided cube, each vertex pushed to the rounded surface
            Vector3[] fN = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var nrm in fN)
            {
                Vector3 a = new Vector3(nrm.y, nrm.z, nrm.x), b = Vector3.Cross(nrm, a);
                int start = verts.Count;
                bool flip = Vector3.Dot(Vector3.Cross(b, a), nrm) < 0;
                for (int j = 0; j <= res; j++)
                    for (int i = 0; i <= res; i++)
                    {
                        float u = i / (float)res * 2 - 1, v = j / (float)res * 2 - 1;
                        Vector3 p = Vector3.Scale(nrm + a * u + b * v, size / 2);
                        Vector3 cl = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 d = p - cl;
                        Vector3 n = d.sqrMagnitude > 1e-8f ? d.normalized : nrm;
                        Vector3 q = cl + n * radius;
                        if (wobble > 0f)
                            q += n * wobble * (Mathf.Sin(q.x * 2.1f + ph1) * Mathf.Sin(q.z * 1.7f + ph2) + 0.5f * Mathf.Sin(q.y * 3.3f + ph1));
                        verts.Add(q); norms.Add(n);
                        // box projection UV in meters so the clay texture keeps the same scale everywhere
                        Vector3 an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                        uvs.Add(an.x >= an.y && an.x >= an.z ? new Vector2(q.z, q.y) : an.y >= an.z ? new Vector2(q.x, q.z) : new Vector2(q.x, q.y));
                    }
                for (int j = 0; j < res; j++)
                    for (int i = 0; i < res; i++)
                    {
                        int i0 = start + j * (res + 1) + i;
                        if (!flip) { tris.Add(i0); tris.Add(i0 + res + 1); tris.Add(i0 + 1); tris.Add(i0 + 1); tris.Add(i0 + res + 1); tris.Add(i0 + res + 2); }
                        else { tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + res + 1); tris.Add(i0 + 1); tris.Add(i0 + res + 2); tris.Add(i0 + res + 1); }
                    }
            }
            var m = new Mesh { name = key };
            m.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            if (wobble > 0f) m.RecalculateNormals(); else m.SetNormals(norms);
            m.RecalculateTangents(); m.RecalculateBounds();
            return Save(key, m);
        }

        /// <summary>Lumpy ball (rocks, bushes, leaf clumps).</summary>
        public static Mesh Lump(float lumpiness, int seed)
        {
            string key = $"lump_{lumpiness:0.###}_{seed}";
            if (meshCache.TryGetValue(key, out var cached)) return cached;
            var src = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            var v = src.vertices; var rnd = new System.Random(seed);
            Vector3 o1 = new Vector3((float)rnd.NextDouble() * 9, (float)rnd.NextDouble() * 9, (float)rnd.NextDouble() * 9);
            // weld-safe displacement: depends only on direction
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i].normalized;
                float n = Mathf.Sin(d.x * 3.1f + o1.x) * Mathf.Sin(d.y * 2.7f + o1.y) * Mathf.Sin(d.z * 3.4f + o1.z)
                        + 0.4f * Mathf.Sin(d.x * 7f + o1.y) * Mathf.Sin(d.z * 6f + o1.x);
                v[i] = d * 0.5f * (1f + lumpiness * n);
            }
            var m = new Mesh { name = key, vertices = v, triangles = src.triangles, uv = src.uv };
            m.RecalculateNormals(); RecalcSeamNormals(m); m.RecalculateTangents(); m.RecalculateBounds();
            return Save(key, m);
        }

        /// <summary>Soft cone (pine tiers). Base at y=0, tip at y=1, radius 0.5.</summary>
        public static Mesh Cone(int sides = 20)
        {
            string key = $"cone_{sides}";
            if (meshCache.TryGetValue(key, out var cached)) return cached;
            var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
            const int rings = 6;
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                // slightly bulging profile with a rounded tip, like a squeezed clay cone
                float rad = 0.5f * (1 - t) * (1 + 0.25f * Mathf.Sin(t * Mathf.PI)) * (r == rings ? 0 : 1);
                float y = t;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
                    uvs.Add(new Vector2(s / (float)sides * 2, t));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int i0 = r * (sides + 1) + s, i1 = i0 + sides + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i0 + 1);
                    tris.Add(i0 + 1); tris.Add(i1); tris.Add(i1 + 1);
                }
            // bottom cap (rounded under-side)
            int c = verts.Count; verts.Add(new Vector3(0, -0.06f, 0)); uvs.Add(Vector2.zero);
            for (int s = 0; s < sides; s++) { tris.Add(c); tris.Add(s); tris.Add(s + 1); }
            var m = new Mesh { name = key };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            FixWinding(m);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return Save(key, m);
        }

        /// <summary>Make every triangle face away from the mesh centre (meshes here are all convex-ish).</summary>
        static void FixWinding(Mesh m)
        {
            var v = m.vertices; var t = m.triangles; var c = m.bounds.center;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, d - a);
                if (Vector3.Dot(n, (a + b + d) / 3 - c) < 0) { int tmp = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = tmp; }
            }
            m.triangles = t;
        }

        static void RecalcSeamNormals(Mesh m)
        {
            // average normals of vertices sharing a position (sphere UV seam)
            var v = m.vertices; var n = m.normals;
            var map = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < v.Length; i++) { map.TryGetValue(v[i], out var s); map[v[i]] = s + n[i]; }
            for (int i = 0; i < v.Length; i++) n[i] = map[v[i]].normalized;
            m.normals = n;
        }

        static Mesh Save(string key, Mesh m)
        {
            string path = $"{Dir}/Meshes/{key}.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(m, old); m = old; }
            else AssetDatabase.CreateAsset(m, path);
            meshCache[key] = m;
            return m;
        }

        // ---------------------------------------------------------------- objects
        public static GameObject Obj(string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Quaternion? rot = null, Transform parent = null)
        {
            var g = new GameObject(name);
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = rot ?? Quaternion.identity;
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        // ---------------------------------------------------------------- post processing
        public static VolumeProfile PostProfile()
        {
            string path = Dir + "/ClayPost.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p != null) AssetDatabase.DeleteAsset(path);
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);

            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var ca = p.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.15f); ca.contrast.Override(14f); ca.saturation.Override(8f);
            ca.colorFilter.Override(Color.white);
            var wb = p.Add<WhiteBalance>(true); wb.temperature.Override(4f);
            var bl = p.Add<Bloom>(true); bl.threshold.Override(0.95f); bl.intensity.Override(0.55f); bl.scatter.Override(0.65f); bl.tint.Override(new Color(1f, 0.85f, 0.6f));
            var vg = p.Add<Vignette>(true); vg.intensity.Override(0.28f); vg.smoothness.Override(0.5f); vg.color.Override(new Color(0.25f, 0.13f, 0.05f));
            var dof = p.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(13f);
            dof.focalLength.Override(150f);
            dof.aperture.Override(2.8f);
            dof.bladeCount.Override(6);
            var lgg = p.Add<ShadowsMidtonesHighlights>(true);
            lgg.shadows.Override(new Vector4(1.0f, 0.93f, 0.95f, 0f));
            lgg.highlights.Override(new Vector4(1.05f, 1.0f, 0.9f, 0f));
            foreach (var c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
