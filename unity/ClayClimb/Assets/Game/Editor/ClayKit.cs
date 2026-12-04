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
        static Texture2D clayNormal, clayMottle;
        /// <summary>How strong the thin glossy varnish over the matte clay is (0 = none).</summary>
        public static float Coat = 0.42f;

        public static void Begin()
        {
            Directory.CreateDirectory(Dir);
            Directory.CreateDirectory(Dir + "/Meshes");
            meshCache.Clear();
            clayNormal = ClayNormalMap();
            clayMottle = ClayMottleMap();
        }

        /// <summary>Tileable light/dark blotches, multiplied over the clay colour so no surface is one flat colour.</summary>
        static Texture2D ClayMottleMap()
        {
            string path = Dir + "/ClayMottle.png";
            const int N = 256;
            var h = new float[N * N];
            var rnd = new System.Random(9);
            float total = 0f;
            for (int o = 0; o < 4; o++)
            {
                int cells = 3 << o;
                float amp = 1f / (1 << o); total += amp;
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
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++)
            {
                float v = Mathf.Clamp01((h[i] / total - 0.5f) * 2.2f + 0.5f);   // 0..1 blotches
                // dark blotches lean warm and saturated, light ones lean pale: like kneaded clay
                var c = Color.Lerp(new Color(0.74f, 0.70f, 0.66f), new Color(1f, 1f, 0.98f), v);
                px[i] = c;
            }
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------------------------------------------------------- materials
        public static Material Mat(string name, Color c, float smooth = 0.28f, float bump = 0.7f, Color? emission = null, float tiling = 1f)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Complex Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            var complex = Shader.Find("Universal Render Pipeline/Complex Lit");
            if (complex != null && m.shader != complex) m.shader = complex;
            // clay look: matte (0.2 - 0.35) unless the material glows
            if (!emission.HasValue) smooth = Mathf.Clamp(smooth, 0.2f, 0.35f);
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
            // without an emission colour: a faint warm glow of the clay's own colour, so shadows stay soft and warm
            // (stands in for light scattering inside the clay)
            var glow = emission ?? new Color(c.r * 0.04f, c.g * 0.028f, c.b * 0.02f);
            // kneaded-clay blotches over the colour, and a thin clear varnish on top: matte body, glossy skin
            if (clayMottle != null) m.SetTexture("_BaseMap", clayMottle);
            bool coat = !emission.HasValue && Coat > 0f;
            m.SetFloat("_ClearCoat", coat ? 1f : 0f);
            m.SetFloat("_ClearCoatMask", Coat);
            m.SetFloat("_ClearCoatSmoothness", 0.82f);
            if (coat) m.EnableKeyword("_CLEARCOAT"); else m.DisableKeyword("_CLEARCOAT");
            m.SetColor("_EmissionColor", glow);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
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

        // helper: add a triangle so its front faces "dir"
        static void Tri(List<Vector3> v, List<int> t, int a, int b, int c, Vector3 dir)
        {
            var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, dir) >= 0) { t.Add(a); t.Add(b); t.Add(c); } else { t.Add(a); t.Add(c); t.Add(b); }
        }

        static Mesh Finish(string key, List<Vector3> v, List<int> t, List<Vector2> uv)
        {
            var m = new Mesh { name = key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); RecalcSeamNormals(m); m.RecalculateTangents(); m.RecalculateBounds();
            return Save(key, m);
        }

        /// <summary>
        /// One tier of a clay maple: an umbrella whose rim is a ring of rounded, drooping petal lobes
        /// with pressed grooves between them (like the reference trees). Radius 0.5, top at y=0.5, rim near y=0.
        /// </summary>
        public static Mesh MapleTier(int lobes, int seed)
        {
            string key = $"mapletier_{lobes}_{seed}";
            if (meshCache.TryGetValue(key, out var cached)) return cached;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            int sides = lobes * 6, rings = 7;
            var rnd = new System.Random(seed);
            float ph = (float)rnd.NextDouble() * 6.28f;
            System.Func<float, float> lobe = a => Mathf.Pow(Mathf.Abs(Mathf.Cos(a * lobes * 0.5f + ph)), 0.45f); // 1 at petal centre, 0 at groove
            System.Func<float, float> wob = a => 1f + 0.05f * Mathf.Sin(a * 3 + ph) + 0.03f * Mathf.Sin(a * 7 + ph * 2);
            // top surface
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2, tt = r / (float)rings, L = lobe(a);
                    float rad = 0.5f * tt * (0.66f + 0.34f * L) * wob(a);
                    float y = 0.5f * (1f - tt * tt) * 0.9f + 0.05f - 0.10f * tt * tt * tt * L - 0.08f * Mathf.SmoothStep(0f, 1f, (tt - 0.72f) / 0.28f) * (1 - L);
                    v.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad)); uv.Add(new Vector2(s / (float)sides * 3, tt));
                }
            int bot = v.Count;
            // under side: shallow hollow, meets the rim
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2, tt = r / (float)rings, L = lobe(a);
                    float rad = 0.5f * tt * (0.66f + 0.34f * L) * wob(a) * 0.97f;
                    float yTop = 0.5f * (1f - tt * tt) * 0.9f + 0.05f - 0.10f * tt * tt * tt * L - 0.08f * Mathf.SmoothStep(0f, 1f, (tt - 0.72f) / 0.28f) * (1 - L);
                    float y = Mathf.Lerp(0.25f, yTop - 0.09f, tt);
                    v.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad)); uv.Add(new Vector2(s / (float)sides * 3, tt));
                }
            int W = sides + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int i0 = r * W + s, i1 = i0 + W;
                    Tri(v, t, i0, i1, i0 + 1, Vector3.up); Tri(v, t, i0 + 1, i1, i1 + 1, Vector3.up);
                    Tri(v, t, bot + i0, bot + i1, bot + i0 + 1, Vector3.down); Tri(v, t, bot + i0 + 1, bot + i1, bot + i1 + 1, Vector3.down);
                }
            // rounded rim joining top and bottom
            for (int s = 0; s < sides; s++)
            {
                int a0 = rings * W + s, b0 = bot + rings * W + s;
                var outDir = new Vector3(v[a0].x, 0, v[a0].z);
                Tri(v, t, a0, b0, a0 + 1, outDir); Tri(v, t, a0 + 1, b0, b0 + 1, outDir);
            }
            return Finish(key, v, t, uv);
        }

        /// <summary>
        /// Thick moss cap that drapes over a rock like icing, with a wavy rounded edge.
        /// Same unit size as Lump (radius 0.5), so it fits a rock built with the same transform.
        /// </summary>
        public static Mesh MossCap(int seed)
        {
            string key = $"mosscap_{seed}";
            if (meshCache.TryGetValue(key, out var cached)) return cached;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            var rnd = new System.Random(seed);
            float p1 = (float)rnd.NextDouble() * 6.28f, p2 = (float)rnd.NextDouble() * 6.28f;
            int sides = 48, rings = 14;
            System.Func<float, float> edge = a => 0.95f + 0.16f * Mathf.Sin(a * 3 + p1) + 0.08f * Mathf.Sin(a * 5 + p2) + 0.05f * Mathf.Sin(a * 9 + p1);
            System.Func<Vector3, float> bump = d => 1f + 0.03f * Mathf.Sin(d.x * 6 + p1) * Mathf.Sin(d.z * 5 + p2);
            foreach (float R in new[] { 0.55f, 0.47f })
                for (int r = 0; r <= rings; r++)
                    for (int s = 0; s <= sides; s++)
                    {
                        float a = s / (float)sides * Mathf.PI * 2, th = edge(a) * r / rings;
                        var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(a), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(a));
                        float rr = R * (R > 0.5f ? bump(d) : 1f);
                        // a little sag at the edge, like soft clay hanging down
                        if (R > 0.5f) rr -= 0.02f * Mathf.Pow(r / (float)rings, 4);
                        v.Add(d * rr); uv.Add(new Vector2(s / (float)sides * 2, r / (float)rings));
                    }
            int W = sides + 1, inner = (rings + 1) * W;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int i0 = r * W + s, i1 = i0 + W;
                    Tri(v, t, i0, i1, i0 + 1, v[i1]); Tri(v, t, i0 + 1, i1, i1 + 1, v[i1]);
                    Tri(v, t, inner + i0, inner + i1, inner + i0 + 1, -v[inner + i1]); Tri(v, t, inner + i0 + 1, inner + i1, inner + i1 + 1, -v[inner + i1]);
                }
            for (int s = 0; s < sides; s++)
            {
                int a0 = rings * W + s, b0 = inner + rings * W + s;
                var dir = (v[a0] - v[b0]) * 0.2f + new Vector3(v[a0].x, Mathf.Min(0, v[a0].y), v[a0].z) - Vector3.up * 0.3f;
                Tri(v, t, a0, b0, a0 + 1, dir); Tri(v, t, a0 + 1, b0, b0 + 1, dir);
            }
            return Finish(key, v, t, uv);
        }

        /// <summary>
        /// Clay slab from a convex outline (XZ), y0..y1, with a soft bevelled top edge and slightly lumpy sides.
        /// Used for the diorama ground pieces so they can follow the diagonal stream.
        /// </summary>
        public static Mesh Prism(string key, List<Vector2> poly, float y0, float y1, float bevel, float lump, int seed)
        {
            key = "prism_" + key;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            Vector2 cen = Vector2.zero; foreach (var q in poly) cen += q; cen /= poly.Count;
            var ring = new List<Vector2>();
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.4f));
                for (int k = 0; k < n; k++) ring.Add(Vector2.Lerp(a, b, k / (float)n));
            }
            int N = ring.Count; var rnd = new System.Random(seed); float ph = (float)rnd.NextDouble() * 6f;
            float[] ys = { y0, Mathf.Lerp(y0, y1, 0.5f), y1 - bevel, y1 - bevel * 0.3f, y1 };
            float[] inset = { 0f, 0f, 0f, bevel * 0.35f, bevel };
            for (int r = 0; r < ys.Length; r++)
                for (int i = 0; i < N; i++)
                {
                    Vector2 o = (ring[i] - cen).normalized;
                    float nz = Mathf.Sin(i * 0.9f + ph + r * 1.3f) * 0.6f + Mathf.Sin(i * 0.37f + ph * 2 + r) * 0.4f;
                    Vector2 q = ring[i] - o * inset[r] + o * lump * nz * (r == 0 || r == 4 ? 0.3f : 1f);
                    v.Add(new Vector3(q.x, ys[r], q.y)); uv.Add(r >= 3 ? new Vector2(q.x, q.y) * 0.3f : new Vector2(i * 0.12f, ys[r] * 0.3f));
                }
            for (int r = 0; r < ys.Length - 1; r++)
                for (int i = 0; i < N; i++)
                {
                    int i0 = r * N + i, i1 = r * N + (i + 1) % N, j0 = i0 + N, j1 = i1 + N;
                    Vector2 o2 = (ring[i] - cen).normalized; var dir = new Vector3(o2.x, r >= 2 ? 0.6f : 0f, o2.y);
                    Tri(v, t, i0, j0, i1, dir); Tri(v, t, i1, j0, j1, dir);
                }
            int c = v.Count; v.Add(new Vector3(cen.x, y1, cen.y)); uv.Add(cen * 0.3f);
            int top = (ys.Length - 1) * N;
            for (int i = 0; i < N; i++) Tri(v, t, c, top + i, top + (i + 1) % N, Vector3.up);
            var m = new Mesh { name = key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            AssetDatabase.DeleteAsset($"{Dir}/Meshes/{key}.asset"); // outline can change between builds: always write a fresh asset
            return Save(key, m);
        }

        /// <summary>Keep the part of a convex outline where dot(p, n) &lt;= c.</summary>
        public static List<Vector2> Clip(List<Vector2> poly, Vector2 n, float c)
        {
            var res = new List<Vector2>();
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                float da = Vector2.Dot(a, n) - c, db = Vector2.Dot(b, n) - c;
                if (da <= 0) res.Add(a);
                if ((da < 0 && db > 0) || (da > 0 && db < 0)) res.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            return res;
        }

        /// <summary>Red clay heart icon for the HUD.</summary>
        public static Sprite HeartSprite()
        {
            Directory.CreateDirectory("Assets/Game/UI");
            string path = "Assets/Game/UI/heart.png";
            const int N = 128; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false); var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = (x - N / 2f) / (N * 0.40f), fy = (y - N * 0.46f) / (N * 0.40f);
                    float f = Mathf.Pow(fx * fx + fy * fy - 1f, 3) - fx * fx * fy * fy * fy;
                    Color col = new Color(0, 0, 0, 0);
                    if (f < 0)
                    {
                        float edge = Mathf.Clamp01(-f * 6f);
                        col = Color.Lerp(new Color(0.55f, 0.06f, 0.08f), new Color(0.90f, 0.14f, 0.16f), edge);
                        float hl = Mathf.Exp(-((fx + 0.45f) * (fx + 0.45f) + (fy - 0.45f) * (fy - 0.45f)) * 9f);
                        col = Color.Lerp(col, new Color(1f, 0.75f, 0.72f), hl * 0.8f); col.a = 1;
                    }
                    px[y * N + x] = col;
                }
            tex.SetPixels32(px); File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.alphaIsTransparency = true; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Gently rippled water sheet (size 1x1 in XZ, centred), lots of small bumps for sparkle.</summary>
        public static Mesh WaterSheet(int seed)
        {
            string key = $"water_{seed}";
            if (meshCache.TryGetValue(key, out var cached)) return cached;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            int N = 48; var rnd = new System.Random(seed); float p = (float)rnd.NextDouble() * 6f;
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float x = i / (float)N - 0.5f, z = j / (float)N - 0.5f;
                    float y = 0f;
                    for (int w = 0; w < 6; w++)
                    {
                        float ang = w * 1.05f + p, fq = 30f + w * 9f;
                        y += Mathf.Sin((x * Mathf.Cos(ang) + z * Mathf.Sin(ang) * 0.4f) * fq + w * 1.7f) / (1 + w * 0.3f);
                    }
                    y *= 0.12f;
                    v.Add(new Vector3(x, y * 0.06f, z)); uv.Add(new Vector2(i / (float)N, j / (float)N * 4));
                }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * (N + 1) + i;
                    Tri(v, t, a, a + N + 1, a + 1, Vector3.up); Tri(v, t, a + 1, a + N + 1, a + N + 2, Vector3.up);
                }
            return Finish(key, v, t, uv);
        }

        /// <summary>Sparkly water material: clear turquoise, glossy, ripple normal map (scrolled at runtime by WaterFlow).</summary>
        public static Material WaterMat(string name, Color c)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.97f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetTexture("_BumpMap", RippleNormalMap());
            m.SetFloat("_BumpScale", 0.6f);
            m.SetTextureScale("_BaseMap", new Vector2(3f, 9f));
            m.EnableKeyword("_NORMALMAP");
            m.SetColor("_EmissionColor", new Color(0.02f, 0.10f, 0.12f));
            m.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D RippleNormalMap()
        {
            string path = Dir + "/RippleNormal.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int N = 256; var h = new float[N * N]; var rnd = new System.Random(11);
            for (int w = 0; w < 9; w++)
            {
                int fx = rnd.Next(1, 7) * (rnd.Next(2) * 2 - 1), fy = rnd.Next(2, 9);
                float ph = (float)rnd.NextDouble() * 6.28f, amp = 1f / (1 + w * 0.5f);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        h[y * N + x] += amp * Mathf.Sin((fx * x + fy * y) * Mathf.PI * 2 / N + ph);
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true); var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float l = h[y * N + (x + N - 1) % N], r = h[y * N + (x + 1) % N], d = h[((y + N - 1) % N) * N + x], u = h[((y + 1) % N) * N + x];
                    var n = new Vector3((l - r) * 0.9f, (d - u) * 0.9f, 1f).normalized;
                    px[y * N + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), (byte)((n.z * 0.5f + 0.5f) * 255), 255);
                }
            tex.SetPixels32(px); File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.NormalMap; imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
        public static VolumeProfile PostProfile(string file = "ClayPost", bool withDof = true)
        {
            string path = Dir + "/" + file + ".asset";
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
            dof.active = withDof;
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(13f);
            dof.focalLength.Override(150f);
            dof.aperture.Override(5.6f);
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
