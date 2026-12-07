using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// The mountain around every place (terrain pass, 2026-12-07):
    ///  A. granite cliff faces made of rounded rock columns instead of a flat panel (Meshy cliff modules take over when their files arrive),
    ///  B. one continuous sculpted slope under each scene, with boulders, trees, grass, moss and scree scattered over it,
    ///  C. a ring of far Meshy mountains, mist and haze behind everything.
    /// Gameplay is untouched: colliders, holds, ledges and the climbing rules stay where they were.
    /// </summary>
    public static partial class BridgeSceneBuilder
    {
        // ------------------------------------------------------------------ materials
        static Material[] GraniteMats() => new[]
        {
            ClayKit.Mat("Granite", new Color(0.73f, 0.69f, 0.63f), 0.26f, 0.8f),
            ClayKit.Mat("GraniteWarm", new Color(0.69f, 0.62f, 0.54f), 0.26f, 0.8f),
            ClayKit.Mat("GranitePale", new Color(0.80f, 0.76f, 0.70f), 0.26f, 0.8f),
        };
        static Material GraniteDark() => ClayKit.Mat("GraniteDark", new Color(0.36f, 0.31f, 0.27f), 0.24f, 0.6f);
        static Material SlopeMat() => ClayKit.Mat("MountainSlope", new Color(0.50f, 0.55f, 0.30f), 0.24f, 0.9f, null, 3f);
        /// <summary>A rounded rock column (stretched per use): the one shape every cliff and spire is built from.</summary>
        static Mesh ColumnMesh(int v) => ClayKit.RoundedBox(new Vector3(1f, 2.5f, 1f), 0.24f, 4, 0.05f, 900 + ((v % 5) + 5) % 5);

        static void MakeStatic(Transform t)
        {
            if (t == null) return;
            foreach (var tr in t.GetComponentsInChildren<Transform>(true))
                if (tr.GetComponent<Rigidbody>() == null && tr.GetComponentInParent<Rigidbody>() == null)
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        /// <summary>A model by its full asset path (like Extra, which only looks in the Meshy folder).</summary>
        static GameObject PlaceModel(string path, Vector3 at, float size, float yaw, Transform parent, string name = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            go.name = name ?? prefab.name; go.transform.SetParent(parent, true); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Bounds b = BoundsOf(go); float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); if (m > 1e-5f) go.transform.localScale *= size / m;
            b = BoundsOf(go); go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
            return go;
        }

        // ------------------------------------------------------------------ Meshy terrain pieces (with LODs, in soft clay)
        /// <summary>
        /// The Meshy Agent terrain set (2026-12-07), each cut down in Blender to terrain_{key}_lod0/1/2.glb (about 14k / 3.5k / 0.9k triangles).
        /// A piece that is missing simply leaves the clay stand-in in its place.
        /// </summary>
        const string TerrainDir = "Assets/Game/Props/Meshy/Terrain";
        const string PFace = "granite_cliff_face_module", PSlab = "columnar_granite_cliff_slab", PLedge = "cliff_top_ledge_terrace", PSpire = "granite_spire_peak_pines",
                     PRidge = "three_granite_peaks_ridge", PBoulders = "granite_boulder_cluster", PScree = "granite_scree_rubble_mound", POutcrop = "granite_outcrop_red_pine";
        static bool HasPiece(string key) => System.Environment.GetEnvironmentVariable("TERRAIN_NO_PIECES") != "1" && AssetDatabase.LoadAssetAtPath<GameObject>($"{TerrainDir}/terrain_{key}_lod0.glb") != null;
        public static bool UsesCliffModules => HasPiece(PFace) || HasPiece(PSlab);
        static readonly Color ClayWarm = new Color(0.96f, 0.93f, 0.89f);
        static readonly Dictionary<string, Material> pieceClay = new Dictionary<string, Material>();
        /// <summary>The piece's own colour and rock detail on the clay material: same matte body and thin varnish as the hand-made clay, normals softened.</summary>
        static Material PieceClay(string key, Material src)
        {
            if (pieceClay.TryGetValue(key, out var have) && have != null) return have;
            var m = ClayKit.Mat("TerrainClay_" + key, ClayWarm, 0.24f, 0f);
            Texture baseTex = null, nrm = null;
            if (src != null)
                foreach (var p in src.GetTexturePropertyNames())
                {
                    var t = src.GetTexture(p); if (t == null) continue; string lp = p.ToLowerInvariant();
                    if (lp.Contains("basecolor") || lp == "_basemap" || lp == "_maintex") baseTex = baseTex ?? t;
                    else if (lp.Contains("normal") || lp == "_bumpmap") nrm = nrm ?? t;
                }
            if (baseTex != null) { m.SetTexture("_BaseMap", SoftClayTex(key, baseTex, out var mean)); m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero); pieceMean[key] = mean; }
            // clay, not photo: rock detail only as soft dents, a little more sheen than bare rock
            if (nrm != null && System.Environment.GetEnvironmentVariable("TERRAIN_NO_NORMAL") != "1") { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 0.22f); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness", 0.33f);
            EditorUtility.SetDirty(m); pieceClay[key] = m; return m;
        }
        static readonly Dictionary<string, Color> pieceMean = new Dictionary<string, Color>();
        /// <summary>The average colour of a piece's (softened) texture: what the shaded cores behind the cliff pieces are painted with.</summary>
        static Color PieceMean(string key) => pieceMean.TryGetValue(key, out var c) ? c : new Color(0.62f, 0.54f, 0.45f);

        /// <summary>
        /// The piece's colour texture pushed toward the clay of the characters and trees: micro detail blurred away, contrast and saturation
        /// pulled toward the average, shifted a little warm. Saved once next to the pieces as a 512 PNG.
        /// </summary>
        static Texture SoftClayTex(string key, Texture src, out Color mean)
        {
            string dir = TerrainDir + "/ClayTex", path = $"{dir}/{key}_clay.png";
            const int N = 512;
            var rt = RenderTexture.GetTemporary(N, N, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active; Graphics.Blit(src, rt); RenderTexture.active = rt;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, N, N), 0, 0); t.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels(); var o = new Color[px.Length];
            Color sum = Color.clear; foreach (var p in px) sum += p; mean = sum / px.Length;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {   // 5x5 box blur (wraps): kills grain and crisp crack lines, keeps the big blocks
                    Color b = Color.clear;
                    for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) b += px[((y + dy + N) % N) * N + (x + dx + N) % N];
                    b /= 25f;
                    float l = b.r * 0.3f + b.g * 0.59f + b.b * 0.11f;
                    var g = Color.Lerp(new Color(l, l, l), b, 0.75f);            // a little less saturated
                    var c = Color.Lerp(mean, g, 0.6f);                           // much less contrast
                    o[y * N + x] = new Color(c.r * 1.04f, c.g * 1.0f, c.b * 0.93f, 1f);   // warm
                }
            t.SetPixels(o); t.Apply();
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(TerrainDir, "ClayTex");
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null && (imp.maxTextureSize != N || !imp.sRGBTexture)) { imp.maxTextureSize = N; imp.sRGBTexture = true; imp.SaveAndReimport(); }
            mean = new Color(mean.r * 1.04f, mean.g, mean.b * 0.93f);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        /// <summary>
        /// One Meshy terrain piece with its LODs under a LODGroup, fitted to size (metres along the piece's own width, height, depth;
        /// 0 = keep proportion from the first given side), turned by yaw, mirrored on request, standing with its base centre at foot.
        /// </summary>
        static GameObject TerrainPiece(string key, Vector3 foot, Vector3 size, float yaw, Transform parent, string name = null, bool mirror = false, bool shadows = true, float[] lodAt = null)
        {
            string b = $"{TerrainDir}/terrain_{key}";
            var p0 = AssetDatabase.LoadAssetAtPath<GameObject>(b + "_lod0.glb"); if (p0 == null) return null;
            var root = new GameObject(name ?? key); root.transform.SetParent(parent, false);
            root.transform.position = Vector3.zero; root.transform.rotation = Quaternion.identity;
            var lods = new List<Renderer[]>(); Material clay = null;
            for (int li = 0; li < 3; li++)
            {
                var pf = li == 0 ? p0 : AssetDatabase.LoadAssetAtPath<GameObject>($"{b}_lod{li}.glb"); if (pf == null) break;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                go.name = "LOD" + li; go.transform.SetParent(root.transform, false);
                var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(go); break; }
                if (clay == null) clay = PieceClay(key, rs[0].sharedMaterial);
                foreach (var r in rs)
                {
                    var ms = new Material[r.sharedMaterials.Length]; for (int k = 0; k < ms.Length; k++) ms[k] = clay; r.sharedMaterials = ms;
                    r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true;
                }
                lods.Add(rs);
            }
            var bb = new Bounds(); bool first = true;
            foreach (var r in lods[0]) { if (first) { bb = r.bounds; first = false; } else bb.Encapsulate(r.bounds); }
            float u = size.y > 0 ? size.y / bb.size.y : size.x > 0 ? size.x / bb.size.x : size.z / bb.size.z;
            var s = new Vector3(size.x > 0 ? size.x / bb.size.x : u, size.y > 0 ? size.y / bb.size.y : u, size.z > 0 ? size.z / bb.size.z : u);
            if (mirror) s.x = -s.x;
            root.transform.localScale = s; root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var wb = BoundsOf(root); root.transform.position += new Vector3(foot.x - wb.center.x, foot.y - wb.min.y, foot.z - wb.center.z);
            var lg = root.AddComponent<LODGroup>();
            float[] t = lodAt ?? (lods.Count >= 3 ? new[] { 0.32f, 0.11f, 0.012f } : new[] { 0.16f, 0.012f });
            var arr = new LOD[lods.Count]; for (int i = 0; i < arr.Length; i++) arr[i] = new LOD(t[Mathf.Min(i, t.Length - 1)], lods[i]);
            lg.SetLODs(arr); lg.RecalculateBounds();
            return root;
        }
        static bool InLod0(Transform t) { for (; t != null; t = t.parent) if (t.name == "LOD0") return true; return false; }

        // ------------------------------------------------------------------ A. cliff faces

        /// <summary>
        /// A granite cliff facing the camera (-z): rock columns packed side by side, cracked into blocks, from y0 up to top(x).
        /// Inside the climbing lane [laneX0, laneX1] the fronts stay nearly flush with zFront so the holds sit on the rock;
        /// outside it the columns step in and out, and small pines and moss grow on the steps.
        /// </summary>
        static Transform CliffFace(Transform world, string name, float x0, float x1, float y0, System.Func<float, float> top, float zFront,
                                   float laneX0, float laneX1, int seed, float depth = 1.4f, bool plants = true, bool columnsOnly = false)
        {
            var root = new GameObject(name).transform; root.SetParent(world);
            var rr = new System.Random(seed); float Q() => (float)rr.NextDouble();
            var mats = GraniteMats(); var dark = GraniteDark();
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f);
            var mPine = ClayKit.Mat("Pine", new Color(0.26f, 0.55f, 0.27f), 0.38f, 0.4f); var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f));
            var leaf = new[] { ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f) };
            var backMesh = ClayKit.RoundedBox(Vector3.one, 0.05f, 2, 0f, 0);

            if (UsesCliffModules && !columnsOnly)
            {   // Meshy cliff pieces: columns of them across the face, each a little different (which piece, mirrored, height, a slight turn and set-back),
                // fronts pressed to zFront. Behind them the clay granite columns stand a little set back, so a gap between pieces only ever shows rock;
                // in the climbing lane the pieces stay shallow, so every hold still sits on rock.
                var keys = new List<string>(); if (HasPiece(PFace)) keys.Add(PFace); if (HasPiece(PSlab)) keys.Add(PSlab);
                PieceClay(keys[0], AssetDatabase.LoadAssetAtPath<GameObject>($"{TerrainDir}/terrain_{keys[0]}_lod0.glb").GetComponentInChildren<Renderer>().sharedMaterial);
                // the core behind the pieces is painted the rock's own average colour, a shade darker: where a piece's outline leaves a gap,
                // it reads as rock in shadow, never as a flat grey panel
                var mean = PieceMean(keys[0]);
                var shade = ClayKit.Mat("GraniteShade", new Color(mean.r * 0.78f, mean.g * 0.76f, mean.b * 0.74f), 0.24f, 0.6f);
                // two layers: the front columns, and behind them a second row of pieces set half a column over and half a row up,
                // so a seam or notch in the front row always has broken rock behind it
                for (int layer = 1; layer >= 0; layer--)
                {
                    float x = x0 + (layer == 1 ? 1.3f : 0f);
                    for (int mc = 0; x < x1 - 0.1f; mc++)
                    {
                        bool lane = x + 2.5f > laneX0 && x < laneX1;
                        float rowH = 6.2f + Q() * 2.2f;
                        float cw = Mathf.Clamp(rowH * (0.36f + Q() * 0.16f), 2.2f, 3.8f); if (x1 - (x + cw) < 1.2f) cw = x1 - x;
                        float colTop = top(Mathf.Clamp(x + cw * 0.5f, x0, x1)), colPush = lane ? 0f : Q() * 0.4f;
                        // each column starts at its own height, so the joins between stacked pieces never line up across the face
                        float y = y0 - Q() * rowH * 0.6f - (layer == 1 ? rowH * 0.5f : 0f);
                        while (y < colTop - 0.1f)
                        {
                            float h = rowH * (0.75f + Q() * 0.4f); if (colTop - (y + h) < 2.2f) h = colTop - y;
                            string key = keys[(int)(Q() * keys.Count) % keys.Count];
                            float d = layer == 1 ? 0.6f : lane ? 0.3f : 0.55f + Q() * 0.25f;   // shallow: the whole piece stays in front of the core behind it
                            // pieces overlap their neighbours (wider than the column, taller than the step), and the ragged top/bottom of one hides in the next
                            var piece = TerrainPiece(key, Vector3.zero, new Vector3(cw * (layer == 1 ? 1.3f : 1.22f), h * 1.28f, d), 180f + (lane && layer == 0 ? 0f : (Q() - 0.5f) * 10f), root,
                                layer == 1 ? "CliffModuleBack" : "CliffModule", Q() < 0.5f, layer == 0, layer == 1 ? new[] { 0.9f, 0.3f, 0.012f } : lane ? new[] { 0.45f, 0.14f, 0.012f } : new[] { 0.7f, 0.2f, 0.012f });
                            var b = BoundsOf(piece);
                            float zf = layer == 1 ? zFront + 0.32f + (lane ? 0f : colPush * 0.6f) : zFront + (lane ? 0f : -0.15f + colPush * 0.6f + Q() * 0.12f);
                            piece.transform.position += new Vector3(x + cw * 0.5f - b.center.x, y + h * 0.5f - b.center.y, zf - b.min.z);
                            y += h;
                        }
                        // a shaded granite core behind each column of pieces: a gap between pieces reads as a deep crack in the rock
                        if (layer == 0)
                            ClayKit.Obj("CliffBack", backMesh, shade, new Vector3(x + cw * 0.5f, (y0 + colTop) * 0.5f - 0.2f, zFront + 0.95f + depth * 0.5f), new Vector3(cw + 0.15f, colTop - y0 - 0.2f, depth), null, root);
                        x += cw;
                    }
                }
                return root;
            }

            int col = 0;
            for (float x = x0; x < x1 - 0.1f; col++)
            {
                bool lane = x + 1.2f > laneX0 && x < laneX1;
                float cw = lane ? 0.9f + Q() * 0.35f : 0.65f + Q() * 0.85f; if (x1 - (x + cw) < 0.5f) cw = x1 - x;
                float colTop = top(x + cw * 0.5f), colPush = lane ? 0f : Q() * 0.3f;
                float y = y0 - Q() * 1.5f;
                while (y < colTop - 0.1f)
                {
                    float bh = 1.3f + Q() * 2.8f; if (colTop - (y + bh) < 0.7f) bh = colTop - y;
                    float push = lane ? Q() * 0.03f : colPush + Q() * 0.18f;
                    const float g = 0.05f;
                    var c = new Vector3(x + cw * 0.5f, y + bh * 0.5f, zFront + push + depth * 0.5f);
                    ClayKit.Obj("Granite", ColumnMesh(col * 7 + Mathf.RoundToInt(y * 3)), mats[(((col + Mathf.RoundToInt(y * 0.7f)) % 3) + 3) % 3], c,
                        new Vector3(cw - g, (bh - g) / 2.5f, depth), Quaternion.Euler(0, 0, lane ? 0f : (Q() - 0.5f) * 2.5f), root);
                    // a step on the face: moss along its lip, now and then a small pine or maple growing out of the crack
                    float yTop = y + bh;
                    if (plants && !lane && yTop < colTop - 0.6f && Q() < 0.16f)
                    {
                        var at = new Vector3(c.x, yTop - 0.04f, zFront + push + 0.32f);
                        ClayKit.Obj("CliffMoss", ClayKit.Lump(0.25f, 560 + col % 5), mMoss, at, new Vector3(cw * 0.8f, 0.12f, 0.5f), null, root);
                        if (Q() < 0.55f) { if (Q() < 0.7f) Pine(at, 0.9f + Q() * 0.8f, mPine, mTrunk, root); else Maple(at, 0.9f + Q() * 0.7f, leaf, mTrunk, root, seed + col, Q); }
                    }
                    y += bh;
                }
                // a dark core right behind the column (same outline): the cracks read as deep shadow, never as what lies behind
                ClayKit.Obj("CliffBack", backMesh, dark, new Vector3(x + cw * 0.5f, (y0 + colTop) * 0.5f - 0.3f, zFront + colPush + 0.75f + depth * 0.4f), new Vector3(cw + 0.06f, colTop - y0 - 0.5f, depth * 0.8f), null, root);
                if (plants && !lane && colTop > y0 + 1.5f && Q() < 0.3f)   // the head of a column that ends below its neighbours
                    ClayKit.Obj("CliffMoss", ClayKit.Lump(0.25f, 565 + col % 5), mMoss, new Vector3(x + cw * 0.5f, colTop - 0.05f, zFront + colPush + 0.5f), new Vector3(cw * 0.9f, 0.16f, 0.8f), null, root);
                x += cw;
            }
            return root;
        }

        /// <summary>With Meshy cliff modules the face is not flat: each hold is pressed onto the rock in front of it (the climb itself is unchanged).</summary>
        static void SnapHoldsToRock(Transform cliff, Transform[] holds, System.Func<int, bool> skip)
        {
            if (cliff == null || holds == null || !UsesCliffModules) return;
            var temp = new List<MeshCollider>();
            foreach (var mf in cliff.GetComponentsInChildren<MeshFilter>())
                if (mf.name != "CliffBack" && (mf.name == "Granite" || InLod0(mf.transform))) temp.Add(mf.gameObject.AddComponent<MeshCollider>());
            Physics.SyncTransforms();
            int moved = 0;
            for (int i = 0; i < holds.Length; i++)
            {
                if (holds[i] == null || skip(i)) continue;
                var p = holds[i].position;
                // only small moves: the hands reach for a fixed depth, so a hold may settle at most 15 cm onto the rock
                if (Physics.Raycast(new Vector3(p.x, p.y, p.z - 3f), Vector3.forward, out var hit, 6f) && Mathf.Abs(hit.point.z - p.z) < 0.15f)
                { holds[i].position = new Vector3(p.x, p.y, hit.point.z - 0.01f); moved++; }
            }
            Debug.Log($"[ClayClimb] SNAP {moved}/{holds.Length} holds pressed onto the rock");
            foreach (var c in temp) Object.DestroyImmediate(c);
        }

        /// <summary>
        /// On the Meshy rock the holds must still read at a glance: each sits in a soft dark socket (a shallow hollow in the rock, a little
        /// wider than the hold), and the holds' own clay gets a touch brighter and warmer. Looks only; nothing the climb uses changes.
        /// </summary>
        static void HoldSockets(Transform[] holds, System.Func<int, bool> skip)
        {
            if (holds == null || !UsesCliffModules) return;
            var rock = PieceMean(HasPiece(PFace) ? PFace : PSlab); var mSock = ClayKit.Mat("HoldSocket", new Color(rock.r * 0.55f, rock.g * 0.5f, rock.b * 0.46f), 0.22f, 0.5f);
            var bright = new Dictionary<Material, Material>();
            Material Bright(Material src)
            {
                if (src == null) return null;
                if (bright.TryGetValue(src, out var have)) return have;
                // the hold models' own materials can be unnamed: name the copy by texture and colour so different holds never share one file
                // (and Meshy models all call theirs the same): prefix with the model file the material lives in
                string from = AssetDatabase.GetAssetPath(src); if (string.IsNullOrEmpty(from) && src.mainTexture != null) from = AssetDatabase.GetAssetPath(src.mainTexture);
                string id = (string.IsNullOrEmpty(from) ? "" : System.IO.Path.GetFileNameWithoutExtension(from) + "_") + src.name;
                if (string.IsNullOrEmpty(src.name))
                    id += (src.mainTexture != null ? src.mainTexture.name : "plain") + "_" + ColorUtility.ToHtmlStringRGB(src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white);
                foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) id = id.Replace(ch, '_');
                string path = $"{ClayKit.Dir}/HoldBright_{id.Replace(" ", "_")}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(src);
                var c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(Mathf.Min(1f, c.r * 1.12f + 0.03f), Mathf.Min(1f, c.g * 1.08f + 0.02f), c.b * 1.0f, c.a));
                // the Meshy jug is pale granite like the wall itself: warm it to the jug's terracotta so the big holds still stand out
                if (id.Contains("hold_jug") && m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(1.0f, 0.62f, 0.40f, c.a));
                // Meshy models come in on the glTF shader, whose colour and glow are named differently
                // (the moss-shelf rest hold's stone reads purple-grey: warmed toward the clay palette)
                if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", id.Contains("hold_jug") ? new Color(1.0f, 0.62f, 0.40f, 1f) : id.Contains("hold_rest") ? new Color(1.14f, 0.98f, 0.80f, 1f) : new Color(1.1f, 1.06f, 1.0f, 1f));
                if (m.HasProperty("emissiveFactor")) m.SetColor("emissiveFactor", new Color(0.10f, 0.07f, 0.04f));
                m.SetColor("_EmissionColor", new Color(0.10f, 0.07f, 0.04f)); m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.enableInstancing = true;
                EditorUtility.SetDirty(m); bright[src] = m; return m;
            }
            int n = 0;
            for (int i = 0; i < holds.Length; i++)
            {
                var h = holds[i]; if (h == null || skip(i)) continue;
                var rs = h.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                foreach (var r in rs) { var ms = r.sharedMaterials; for (int k = 0; k < ms.Length; k++) ms[k] = Bright(ms[k]); r.sharedMaterials = ms; }
                // the socket: flat, behind the hold's centre, so it shows as a dark rim around it
                var s = ClayKit.Obj("HoldSocket", ClayKit.Lump(0.2f, 590 + i % 5), mSock, new Vector3(b.center.x, b.center.y, b.max.z - 0.015f),
                    new Vector3(b.size.x * 1.3f + 0.04f, b.size.y * 1.3f + 0.04f, 0.04f), Quaternion.Euler(0, 0, i * 53 % 360), null);
                s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                s.transform.SetParent(h, true); n++;
            }
            Debug.Log($"[ClayClimb] SOCKETS {n}/{holds.Length}");
        }

        /// <summary>
        /// The grassy lip holds on the ledges share the moss-shelf model with the rest holds: give them their own mossy, sunlit tint
        /// so the two read apart (looks only).
        /// </summary>
        static void TintLedgeTops(Transform[] holds, System.Func<int, bool> isTop)
        {
            if (holds == null) return;
            var made = new Dictionary<Material, Material>(); int n = 0;
            for (int i = 0; i < holds.Length; i++)
            {
                if (holds[i] == null || !isTop(i)) continue;
                foreach (var r in holds[i].GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int k = 0; k < ms.Length; k++)
                    {
                        var src = ms[k]; if (src == null || !src.HasProperty("baseColorFactor")) continue;
                        if (!made.TryGetValue(src, out var m))
                        {
                            string path = $"{ClayKit.Dir}/HoldLedgeTop_{made.Count}.mat";
                            m = AssetDatabase.LoadAssetAtPath<Material>(path);
                            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(src);
                            m.SetColor("baseColorFactor", new Color(0.98f, 1.04f, 0.62f, 1f));   // moss in the sun: yellow-green, warm
                            if (m.HasProperty("emissiveFactor")) m.SetColor("emissiveFactor", new Color(0.08f, 0.08f, 0.03f));
                            m.enableInstancing = true; EditorUtility.SetDirty(m); made[src] = m;
                        }
                        ms[k] = m;
                    }
                    r.sharedMaterials = ms;
                }
                n++;
            }
            Debug.Log($"[ClayClimb] LEDGETOPS {n} tinted");
        }

        /// <summary>
        /// Foot holds stay where they are and still work, but melt into the rock: flattened against the face and wearing the cliff's own
        /// clay granite, no socket, so on the wall only the hand holds stand out (워누님 2026-12-07, card "디딤은 바위에 녹이기").
        /// </summary>
        static void SubtleFootHolds(Transform[] holds, System.Func<int, bool> isFoot)
        {
            if (holds == null || !UsesCliffModules) return;
            string key = HasPiece(PFace) ? PFace : PSlab;
            var rock = PieceClay(key, AssetDatabase.LoadAssetAtPath<GameObject>($"{TerrainDir}/terrain_{key}_lod0.glb").GetComponentInChildren<Renderer>().sharedMaterial);
            var mean = PieceMean(key);
            var mFoot = ClayKit.Mat("HoldFootRock", new Color(mean.r * 0.9f, mean.g * 0.86f, mean.b * 0.82f), 0.26f, 0.5f);
            if (rock.GetTexture("_BaseMap") != null) { mFoot.SetTexture("_BaseMap", rock.GetTexture("_BaseMap")); mFoot.SetColor("_BaseColor", new Color(0.86f, 0.82f, 0.78f)); }
            mFoot.enableInstancing = true; EditorUtility.SetDirty(mFoot);
            int n = 0;
            for (int i = 0; i < holds.Length; i++)
            {
                var h = holds[i]; if (h == null || !isFoot(i)) continue;
                var rs = h.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                foreach (var r in rs)
                {
                    if (r.name == "HoldSocket") { Object.DestroyImmediate(r.gameObject); continue; }
                    var ms = r.sharedMaterials; for (int k = 0; k < ms.Length; k++) ms[k] = mFoot; r.sharedMaterials = ms;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                // flatten: thinner out from the rock and a little lower, keeping its back on the rock
                var b = rs[0].bounds; foreach (var r in h.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                var pivot = new Vector3(b.center.x, b.center.y, b.max.z);
                var p0 = h.position; var s = h.localScale;
                var k3 = new Vector3(1f, 0.75f, 0.45f);
                // scale in world terms: holds are only turned about z, so x/y mix but z stays z
                h.localScale = new Vector3(s.x * Mathf.Lerp(1f, 0.85f, 0.5f), s.y * 0.8f, s.z * k3.z);
                var d = p0 - pivot; h.position = pivot + new Vector3(d.x, d.y * k3.y, d.z * k3.z);
                n++;
            }
            Debug.Log($"[ClayClimb] FEET {n} foot holds melted into the rock");
        }

        /// <summary>A granite spire cluster: a few tall rock columns with weathered round heads, moss and a tree on the highest (replaces the smooth clay blobs).</summary>
        static void GraniteSpires(Transform world, Vector3 foot, float w, float h, float d, int seed, System.Func<float> R, bool tree)
        {
            var mats = GraniteMats();
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f); var mGrass = ClayKit.Mat("Grass", new Color(0.42f, 0.60f, 0.22f));
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f)); var mPine = ClayKit.Mat("Pine", new Color(0.26f, 0.55f, 0.27f), 0.38f, 0.4f);
            var leaf = new[] { ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f) };
            var rr = new System.Random(seed * 97 + 13); float Q() => (float)rr.NextDouble();
            var root = new GameObject("Spires").transform; root.SetParent(world);
            if (HasPiece(PSpire))
            {   // Meshy spires (and a granite outcrop with its red pine as the tallest when a tree belongs here), rooted 2 m into the slope
                int m = 2 + seed % 3;
                for (int i = 0; i < m; i++)
                {
                    float u = (i + 0.5f) / m; bool main = i == m / 2;
                    string key = main && tree && HasPiece(POutcrop) ? POutcrop : PSpire;
                    float ch = h * (main ? 1f : 0.5f + Q() * 0.4f) + 2f;
                    float sw = Mathf.Max(ch * (key == POutcrop ? 0.5f : 0.27f), w * (0.28f + Q() * 0.14f));
                    var at = foot + new Vector3((u - 0.5f) * w * 0.8f + (Q() - 0.5f) * w * 0.1f, -2f, (Q() - 0.5f) * d * 0.4f);
                    TerrainPiece(key, at, new Vector3(sw, ch, Mathf.Max(ch * 0.2f, d * 0.35f)), 180f + (Q() - 0.5f) * 70f, root, "Spire", Q() < 0.5f);
                }
                MakeStatic(root);
                return;
            }
            int n = 3 + seed % 4; float best = -1e9f; Vector3 bestTop = foot + Vector3.up * h; float bestW = w * 0.3f;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n;
                float cw = w * (0.22f + Q() * 0.16f), cd = d * (0.4f + Q() * 0.35f);
                float ch = h * (i == n / 2 ? 1f : 0.5f + Q() * 0.42f) + 2f;      // the root goes 2 m into the ground
                var p = foot + new Vector3((u - 0.5f) * w * 0.85f + (Q() - 0.5f) * w * 0.12f, ch * 0.5f - 2f, (Q() - 0.5f) * d * 0.45f);
                var rot = Quaternion.Euler((Q() - 0.5f) * 3f, Q() * 50f - 25f, (Q() - 0.5f) * 5f);
                ClayKit.Obj("Spire", ColumnMesh(seed + i), mats[(seed + i) % 3], p, new Vector3(cw, ch / 2.5f, cd), rot, root);
                ClayKit.Obj("SpireHead", ClayKit.Lump(0.2f, 520 + (seed + i) % 7), mats[(seed + i + 1) % 3], p + rot * Vector3.up * (ch * 0.5f - cw * 0.12f), new Vector3(cw * 0.96f, Mathf.Min(cw * 0.6f, 2.2f), cd * 0.96f), rot, root);
                // a crack band part way up: a darker thin slab, so a tall column reads as stacked blocks
                if (ch > 6f) ClayKit.Obj("SpireJoint", ColumnMesh(seed + i + 3), GraniteDark(), p + rot * Vector3.up * ((Q() - 0.3f) * ch * 0.4f), new Vector3(cw * 1.004f, 0.035f, cd * 1.004f), rot, root);
                float topY = p.y + ch * 0.5f; if (topY > best) { best = topY; bestTop = new Vector3(p.x, topY, p.z); bestW = cw; }
            }
            ClayKit.Obj("CragMoss", ClayKit.Lump(0.25f, 520 + seed % 7), seed % 3 == 0 ? mGrass : mMoss, bestTop + Vector3.up * 0.05f, new Vector3(bestW * 0.7f, Mathf.Min(0.6f, h * 0.06f), bestW * 0.6f), Quaternion.Euler(0, seed * 71, 0), root);
            if (!tree) return;
            float th = Mathf.Clamp(w * 0.4f, 1.6f, 3.4f);
            if (seed % 3 == 0) Maple(bestTop + Vector3.up * 0.1f, th, leaf, mTrunk, root, seed * 5, R); else Pine(bestTop + Vector3.up * 0.1f, th, mPine, mTrunk, root);
        }

        // ------------------------------------------------------------------ B. the slope under everything
        static float TNoise(float x, float z) =>
            0.55f * Mathf.Sin(x * 0.21f + z * 0.13f) * Mathf.Sin(z * 0.17f - x * 0.07f + 1.3f)
          + 0.30f * Mathf.Sin(x * 0.53f + 1.1f) * Mathf.Sin(z * 0.47f + 0.4f)
          + 0.15f * Mathf.Sin(x * 1.3f + z * 1.1f);
        /// <summary>Distance from (x, z) to a box on the ground (0 inside).</summary>
        static float BoxDist(float x, float z, float x0, float x1, float z0, float z1)
        {
            float dx = Mathf.Max(0f, Mathf.Max(x0 - x, x - x1)), dz = Mathf.Max(0f, Mathf.Max(z0 - z, z - z1));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
        /// <summary>Terraced clay: heights gently bunch into layers, like strata on a mountainside.</summary>
        static float Layered(float h) => h + 0.1f * Mathf.Sin(h * 1.4f);

        /// <summary>The ground as one mesh: a grid lifted to H(x, z). Saved as an asset per scene.</summary>
        static GameObject GroundMesh(Transform world, string key, float x0, float x1, float z0, float z1, float step, System.Func<float, float, float> H)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1, nz = Mathf.CeilToInt((z1 - z0) / step) + 1;
            var v = new Vector3[nx * nz]; var uv = new Vector2[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = x0 + i * step, z = z0 + j * step;
                    v[j * nx + i] = new Vector3(x, H(x, z), z); uv[j * nx + i] = new Vector2(x, z) * 0.06f;
                }
            var t = new int[(nx - 1) * (nz - 1) * 6]; int k = 0;
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i;
                    t[k++] = a; t[k++] = a + nx; t[k++] = a + 1; t[k++] = a + 1; t[k++] = a + nx; t[k++] = a + nx + 1;
                }
            var mesh = new Mesh { name = "ground_" + key, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = t;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = $"{ClayKit.Dir}/Meshes/ground_{key}.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; } else AssetDatabase.CreateAsset(mesh, path);
            var go = ClayKit.Obj("MountainSlope", mesh, SlopeMat(), Vector3.zero, Vector3.one, null, world);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        /// <summary>
        /// What grows and lies on the slope: trees on the gentle parts, Meshy boulders, bushes and grass, moss patches and scree.
        /// ok(x, z) keeps the play areas and the camera's line clear.
        /// </summary>
        static void ScatterSlope(Transform world, System.Func<float, float, float> H, System.Func<float, float, bool> ok,
                                 float x0, float x1, float z0, float z1, int seed, int trees, int boulders, int greens, int scree, int forest = 0, System.Func<float, float, bool> far = null)
        {
            var root = new GameObject("SlopeLife").transform; root.SetParent(world);
            var rr = new System.Random(seed); float Q() => (float)rr.NextDouble();
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f)); var mPine = ClayKit.Mat("Pine", new Color(0.26f, 0.55f, 0.27f), 0.38f, 0.4f);
            var leaf = new[] { ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f) };
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f); var mGrass = ClayKit.Mat("Grass", new Color(0.42f, 0.60f, 0.22f));
            var mScree = ClayKit.Mat("Scree", new Color(0.66f, 0.64f, 0.60f), 0.3f, 0.4f); var mScree2 = ClayKit.Mat("ScreeWarm", new Color(0.62f, 0.55f, 0.47f), 0.3f, 0.4f);
            var mats = GraniteMats(); if (far == null) far = (x, z) => true;
            bool Spot(float maxSlope, out Vector3 p)
            {
                for (int t = 0; t < 40; t++)
                {
                    float x = Mathf.Lerp(x0, x1, Q()), z = Mathf.Lerp(z0, z1, Q());
                    if (!ok(x, z)) continue;
                    float h = H(x, z), sl = Mathf.Max(Mathf.Abs(H(x + 0.6f, z) - H(x - 0.6f, z)), Mathf.Abs(H(x, z + 0.6f) - H(x, z - 0.6f))) / 1.2f;
                    if (sl > maxSlope) continue;
                    p = new Vector3(x, h, z); return true;
                }
                p = default; return false;
            }
            for (int i = 0; i < trees; i++)
            {
                if (!Spot(1.1f, out var p)) continue;
                float th = 2.0f + Q() * 1.8f;
                if (i % 5 == 0 || i % 5 == 3) Pine(p - Vector3.up * 0.1f, th * 1.1f, mPine, mTrunk, root); else Maple(p - Vector3.up * 0.1f, th, leaf, mTrunk, root, seed + i * 3, Q);
            }
            string[] rockGlb = { $"{MeshyDir}/rock_boulder_moss_a.glb", "Assets/Game/Props/Env/env_moss_boulder.glb", $"{MeshyDir}/rock_cliff_chunk_a.glb" };
            for (int i = 0; i < boulders; i++)
            {
                if (!Spot(1.6f, out var p)) continue;
                float s = 0.8f + Q() * Q() * 2.4f;
                // the Meshy granite set takes half the spots: boulder clusters, scree mounds, now and then an outcrop with its red pine
                string piece = i % 6 == 5 ? POutcrop : i % 2 == 0 ? PBoulders : i % 4 == 1 ? PScree : null;
                if (piece != null && HasPiece(piece))
                {
                    var size = piece == POutcrop ? new Vector3(0, 2.6f + Q() * 2.2f, 0) : piece == PScree ? new Vector3(2.2f + s * 1.4f, 0, 0) : new Vector3(0, s * 1.1f, 0);
                    TerrainPiece(piece, p - Vector3.up * (piece == PScree ? 0.12f : s * 0.18f), size, Q() * 360f, root, piece == PScree ? "ScreeMound" : piece == POutcrop ? "Outcrop" : "Boulder", Q() < 0.5f);
                    continue;
                }
                var go = PlaceModel(rockGlb[i % 3], p - Vector3.up * s * 0.22f, s, Q() * 360f, root, "Boulder");
                if (go == null) ClayKit.Obj("Boulder", ClayKit.Lump(0.22f, 540 + i % 8), mats[i % 3], p + Vector3.up * s * 0.2f, new Vector3(s * 1.2f, s * 0.8f, s), Quaternion.Euler(0, Q() * 360, 0), root);
                else if (i % 3 == 2) Tone(go, new Color(0.92f, 0.88f, 0.82f));
            }
            for (int i = 0; i < greens; i++)
            {
                if (!Spot(1.4f, out var p)) continue;
                bool bush = i % 3 == 0;
                if (PlaceModel($"{MeshyDir}/{(bush ? "bg_bush_a" : "bg_grass_tuft")}.glb", p - Vector3.up * 0.05f, bush ? 0.7f + Q() * 0.5f : 0.45f + Q() * 0.3f, Q() * 360f, root, bush ? "Bush" : "Grass") == null)
                    ClayKit.Obj("Bush", ClayKit.Lump(0.25f, 40 + i % 9), i % 2 == 0 ? mGrass : mMoss, p + Vector3.up * 0.12f, new Vector3(0.6f, 0.32f, 0.5f), null, root);
                if (i % 4 == 1)   // a moss patch pressed onto the slope
                    ClayKit.Obj("MossPatch", ClayKit.Lump(0.3f, 70 + i % 6), mMoss, p + new Vector3(0.6f, 0.02f, 0.3f), new Vector3(1.4f + Q(), 0.1f, 1.0f + Q()), Quaternion.Euler(0, Q() * 360, 0), root);
            }
            for (int i = 0; i < scree; i++)
            {   // a fan of loose stones below the steep parts
                if (!Spot(2.2f, out var p)) continue;
                int n = 6 + (int)(Q() * 7);
                for (int k = 0; k < n; k++)
                {
                    float px = p.x + (Q() - 0.5f) * 2.2f, pz = p.z + (Q() - 0.5f) * 1.6f, s = 0.14f + Q() * 0.26f;
                    if (!ok(px, pz)) continue;
                    ClayKit.Obj("Scree", ClayKit.Lump(0.2f, 140 + k % 7), k % 3 == 0 ? mScree2 : mScree, new Vector3(px, H(px, pz) + s * 0.25f, pz), new Vector3(s * 1.3f, s * 0.7f, s), Quaternion.Euler(Q() * 30, Q() * 360, 0), root);
                }
            }
            // the autumn forest further off: clumps of rolled clay crowns (red, orange, yellow maples among dark pines) cover the slopes
            float coatWas = ClayKit.Coat; ClayKit.Coat = 0f;   // the forest is matte: no varnish shine on the far crowns
            var mDarkPine = ClayKit.Mat("ForestPine", new Color(0.20f, 0.38f, 0.21f), 0.22f, 0.9f); var mPineF = ClayKit.Mat("ForestPineLight", new Color(0.30f, 0.47f, 0.24f), 0.22f, 0.9f);
            var crowns = new[] { ClayKit.Mat("ForestRed", new Color(0.70f, 0.22f, 0.13f), 0.22f, 0.9f), ClayKit.Mat("ForestOrange", new Color(0.84f, 0.42f, 0.15f), 0.22f, 0.9f),
                                 ClayKit.Mat("ForestYellow", new Color(0.86f, 0.64f, 0.24f), 0.22f, 0.9f), ClayKit.Mat("ForestRust", new Color(0.62f, 0.30f, 0.16f), 0.22f, 0.9f), mDarkPine, mPineF };
            ClayKit.Coat = coatWas;
            for (int i = 0; i < forest; i++)
            {
                if (!Spot(1.8f, out var p) || !far(p.x, p.z)) continue;
                int n = 3 + (int)(Q() * 4); var m = crowns[(int)(Q() * crowns.Length)];
                for (int k = 0; k < n; k++)
                {
                    float px = p.x + (Q() - 0.5f) * 3.0f, pz = p.z + (Q() - 0.5f) * 3.0f, s = 0.9f + Q() * 1.1f;
                    if (!ok(px, pz)) continue;
                    var mk = Q() < 0.3f ? crowns[(int)(Q() * crowns.Length)] : m;
                    ClayKit.Obj("ForestCrown", ClayKit.Lump(0.45f, 80 + (i + k) % 6), mk, new Vector3(px, H(px, pz) + s * 0.5f, pz), new Vector3(s, s * (mk == mDarkPine || mk == mPineF ? 1.5f : 0.9f), s), Quaternion.Euler(0, Q() * 360, 0), root);
                }
            }
            MakeStatic(root);
        }

        // ------------------------------------------------------------------ C. far mountains and haze
        /// <summary>A ring of far Meshy mountains behind the scene (peaks, ridges, a forest hill, granite crags, a waterfall) with mist in the valleys.</summary>
        static void MountainRing(Transform world, float cx, float zNear, float floorY, int seed)
        {
            var root = new GameObject("FarMountains").transform; root.SetParent(world);
            var rr = new System.Random(seed); float Q() => (float)rr.NextDouble();
            (string a, float size, float dx, float dz, float yaw)[] list =
            {
                ("bg_ridge_far", 190f, -150f, 175f, 180f), ("bg_ridge_far", 170f, 140f, 185f, 170f), ("bg_ridge_far", 150f, 0f, 205f, 190f),
                ("bg_peak_rocky", 95f, -85f, 120f, 200f), ("bg_peak_rocky", 120f, 55f, 150f, 160f), ("bg_peak_rocky", 70f, 125f, 105f, 230f),
                ("rock_cliff_chunk_a", 42f, -125f, 90f, 150f), ("rock_cliff_chunk_a", 36f, 95f, 80f, 210f), ("rock_cliff_chunk_a", 30f, -30f, 98f, 190f),
                ("bg_hill_forest", 55f, -50f, 70f, 30f), ("bg_hill_forest", 48f, 45f, 66f, 200f), ("bg_hill_forest", 60f, 150f, 75f, 120f),
            };
            for (int i = 0; i < list.Length; i++)
            {
                var e = list[i];
                var go = Extra(e.a, new Vector3(cx + e.dx + (Q() - 0.5f) * 10f, floorY - 6f, zNear + e.dz), e.size, e.yaw + (Q() - 0.5f) * 30f, root);
                if (go == null) continue;
                go.name = e.a + "_far" + i;
                // aerial perspective: the further, the paler and bluer (the haze of the fog does the rest)
                float far = Mathf.InverseLerp(60f, 210f, e.dz);
                Tone(go, Color.Lerp(new Color(0.92f, 0.90f, 0.86f), new Color(0.74f, 0.80f, 0.94f), far));
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (HasPiece(PRidge))
            {   // Meshy granite: a three-peak ridge and needle spires standing in the middle distance, between the near slope and the far ring
                (string k, float s, float dx, float dz)[] mid =
                {
                    (PRidge, 52f, -118f, 92f), (PRidge, 46f, 102f, 84f), (PRidge, 38f, -12f, 112f),
                    (PSpire, 30f, -72f, 76f), (PSpire, 24f, 64f, 70f), (PSpire, 20f, 140f, 96f),
                };
                for (int i = 0; i < mid.Length; i++)
                {
                    var e = mid[i]; bool ridge = e.k == PRidge;
                    var go = TerrainPiece(e.k, new Vector3(cx + e.dx + (Q() - 0.5f) * 10f, floorY - 8f, zNear + e.dz), ridge ? new Vector3(e.s, 0, 0) : new Vector3(0, e.s, 0),
                                          180f + (Q() - 0.5f) * 40f, root, (ridge ? "GraniteRidge_far" : "GraniteSpire_far") + i, Q() < 0.5f, false, new[] { 0.06f, 0.015f, 0f });
                    if (go == null) continue;
                    Tone(go, Color.Lerp(new Color(1.0f, 0.95f, 0.86f), new Color(0.80f, 0.84f, 0.95f), Mathf.InverseLerp(60f, 210f, e.dz)));
                }
            }
            var wf = Extra("bg_waterfall", new Vector3(cx - 95f, floorY - 6f, zNear + 125f), 34f, 190f, root);   // far back in the haze: nearer, it hung like a green curtain beside the shelters if (wf != null) wf.name = "bg_waterfall_far";
            for (int i = 0; i < 7; i++)
            {   // mist lying in the valleys between the near slope and the far ring
                var c = Extra("bg_cloud_a", new Vector3(cx + (i - 3) * 42f + (Q() - 0.5f) * 20f, floorY + 2f + Q() * 14f, zNear + 40f + Q() * 70f), 22f + Q() * 20f, 160f + Q() * 40f, root);
                if (c == null) continue;
                c.name = "ValleyMist"; c.transform.localScale = Vector3.Scale(c.transform.localScale, new Vector3(1.4f, 0.45f, 1f));
                foreach (var r in c.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            MakeStatic(root);
        }
        /// <summary>Linear haze in the cream colour of the sky: the near scene stays clear, the far ring fades into it.</summary>
        static void MountainHaze(float start = 95f, float end = 380f)
        {
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.92f, 0.88f, 0.81f);
            RenderSettings.fogStartDistance = start; RenderSettings.fogEndDistance = end;
        }

        public static void SampleAndDebug() { JourneySample(); TerrainDebug(); }

        /// <summary>Which holds on the climb scenes are Meshy models and which are still clay lumps, per type; plus a close-up of the holds on one tall wall.</summary>
        public static void HoldCensus()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var pl in Journey.Places)
            {
                if (pl.after || !(pl.stage > 0 || pl.tall > 0)) continue;
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/" + pl.scene + ".unity");
                var holds = GameObject.Find("Holds"); if (holds == null) continue;
                var count = new SortedDictionary<string, int[]>();
                foreach (Transform h in holds.transform)
                {
                    string t = h.name.StartsWith("Hold_") ? h.name.Substring(5) : h.name;
                    var mf = h.GetComponentInChildren<MeshFilter>(); bool clay = mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("lump");
                    if (!count.TryGetValue(t, out var c)) count[t] = c = new int[2];
                    c[clay ? 1 : 0]++;
                }
                sb.Append($"\n{pl.scene} tall={pl.tall}:");
                foreach (var kv in count) sb.Append($" {kv.Key} meshy={kv.Value[0]} clay={kv.Value[1]};");
            }
            Debug.Log("[ClayClimb] HOLDCENSUS" + sb);
            // close-up: about 3 m of wall around the hero on the first tall wall
            Journey.Place wall = null; foreach (var pl in Journey.Places) if (pl.tall > 0) { wall = pl; break; }
            BuildQuestScene(Journey.Spec(wall), "Assets/Scenes/" + wall.scene + ".unity", false, wall);
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/" + wall.scene + ".unity");
            var cc = Object.FindFirstObjectByType<ClimbCourse>(); cc.sim = new ClimbSim(Journey.Spec(wall));
            cc.sim.Warp(cc.sim.ledgePl >= 0 ? cc.sim.ledgePl : 0, (cc.sim.WALLS[0].x1 + cc.sim.WALLS[0].x2) / 2);
            cc.camOffset = new Vector3(1.4f, 0.4f, -8.5f); ClimbShot(cc, System.Environment.GetEnvironmentVariable("CLOSEUP_NAME") ?? "holds_closeup_now", 1600, 900);
            Debug.Log("[ClayClimb] HOLDCENSUS done");
        }
        /// <summary>Debug: what stands left of the shelter terrace (where the climb comes up), with bounds in the log.</summary>
        public static void ShelterDebug()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/K02_Shelter.unity");
            foreach (var n in new[] { "YardCliff", "YardCliffLeft", "TerraceLip", "bg_waterfall_far", "YardRock" })
            {
                var go = GameObject.Find(n); if (go == null) { Debug.Log($"[ClayClimb] SHELTERDBG {n} missing"); continue; }
                var b = BoundsOf(go); Debug.Log($"[ClayClimb] SHELTERDBG {n} children={go.transform.childCount} min={b.min} max={b.max}");
            }
            var tg = Object.FindFirstObjectByType<TrailGame>(); var cam = tg.cam.GetComponent<Camera>();
            tg.cam.position = tg.startAt + tg.camOffset; tg.cam.rotation = Quaternion.LookRotation(tg.startAt + Vector3.up * tg.camLook - tg.cam.position);
            void Snap(string n)
            {
                var rt = new RenderTexture(800, 450, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(800, 450, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0); tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(ClimbOut, $"dbg_shelter_{n}.png"), tex.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            }
            Snap("all");
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "MountainSlope") r.enabled = false;
            Snap("noslope");
            var ray = cam.ViewportPointToRay(new Vector3(0.12f, 0.3f, 0));
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "MountainSlope") r.enabled = true;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.bounds.IntersectRay(ray, out float dist) && dist < 400f) Debug.Log($"[ClayClimb] SHELTERDBG ray hits {r.name} (parent {r.transform.parent?.name}) at {dist:F1} m, mat {r.sharedMaterial?.name}");
        }
        /// <summary>Debug stills of one tall wall: as built, without the slope mesh, and from high up at an angle.</summary>
        public static void TerrainDebug()
        {
            string scene = System.Environment.GetEnvironmentVariable("TERRAIN_SCENE") ?? "K05_Tall1";
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
            var cc = Object.FindFirstObjectByType<ClimbCourse>(); var cam = cc.cam.GetComponent<Camera>();
            cc.sim = new ClimbSim(cc.wall); cc.Pose(0f);
            float hgt = cc.sim.wallSpec.height * CS; Vector3 mid = ClimbCourse.W(585, 1300 - cc.sim.wallSpec.height * 0.5f, 0);
            void Snap(string n, Vector3 from)
            {
                cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(mid - from);
                const int w = 1000, h = 800; var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(ClimbOut, $"dbg_{n}.png"), tex.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            }
            Snap("front", mid + new Vector3(1.5f, 0.5f, -(hgt * 2.4f + 14f)));
            Snap("high", mid + new Vector3(-45f, 40f, -70f));
            Snap("far", mid + new Vector3(0f, 25f, -160f));
            {   // rough frame cost at 1920x1080 from a play-like distance (each render waits for the GPU by reading a pixel back)
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 }; var px = new Texture2D(1, 1, TextureFormat.RGB24, false);
                Vector3 from = mid + new Vector3(1.5f, -hgt * 0.3f, -16f); cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(mid + Vector3.down * hgt * 0.3f - from);
                cam.targetTexture = rt; RenderTexture.active = rt;
                for (int i = 0; i < 3; i++) { cam.Render(); px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); px.Apply(); }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 20; i++) { cam.Render(); px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); px.Apply(); }
                Debug.Log($"[ClayClimb] FRAMECOST {scene} {sw.Elapsed.TotalMilliseconds / 20.0:F1} ms per frame (1080p, MSAA4, editor batch)");
                cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(px);
            }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "MountainSlope") r.enabled = false;
            Snap("front_noslope", mid + new Vector3(1.5f, 0.5f, -(hgt * 2.4f + 14f)));
            Debug.Log("[ClayClimb] TERRAINDEBUG done");
        }

        // ------------------------------------------------------------------ per place
        /// <summary>
        /// Around one climbing wall: the granite face (with ridges stepping down on both sides), the slope it stands in, and the far ring.
        /// x in metres; the face is at zFace, the top of the wall at hgt, the flat top runs back to zBack.
        /// </summary>
        static Transform WallTerrain(Transform world, float xl, float xr, float laneX1, float hgt, float zFace, float zBack, int seed)
        {
            float span = hgt / 2.2f, spanR = hgt / 1.6f;
            float Bump(float x) => 2.2f * Mathf.Sin(x * 0.83f + seed) + 1.3f * Mathf.Sin(x * 2.1f + seed * 0.7f);
            float Ridge(float x) => x < xl ? hgt - (xl - x) * 2.2f + Bump(x) * Mathf.Clamp01((xl - x) / 2f) : x > xr ? hgt - (x - xr) * 1.6f + Bump(x) * Mathf.Clamp01((x - xr) / 2f) : hgt;
            float footR = laneX1 + 1.2f;      // the hero walks the foot of the wall only from the signpost to the face
            var cliff = CliffFace(world, "GraniteFace", xl - span, xr + spanR, -0.4f, x => Mathf.Max(0.6f, Ridge(x)) - 0.02f, zFace - 0.05f, xl - 0.1f, laneX1 + 0.1f, seed);
            float H(float x, float z)
            {
                float front = z < -7f ? -0.3f - (-7f - z) * 0.45f : -0.3f;
                float rb = Mathf.Max(0f, Ridge(x)); float behind = z > zFace + 1.1f ? rb - 0.35f + Mathf.Min(Mathf.Max(0f, z - zBack) * 0.4f, 9f) : -99f;
                float side = ((x < xl - span - 4f ? (xl - span - 4f - x) * 0.7f : 0f) + (x > xr + spanR + 4f ? (x - xr - spanR - 4f) * 0.7f : 0f)) * Mathf.Clamp01((z + 16f) / 12f);
                // slopes rising on both sides of the foot, in front of the stepped ridges: they bury the lower columns like scree
                float fs = ((x < -1.5f ? (-1.5f - x) * 0.85f : 0f) + (x > footR ? (x - footR) * 0.85f : 0f)) * Mathf.Clamp01((z + 14f) / 8f) * (z < zFace + 0.6f ? 1f : 0f);
                float h = Mathf.Max(Mathf.Max(front, fs - 0.3f), Mathf.Max(behind, side - 0.3f));
                float dFloor = BoxDist(x, z, -1.5f, footR, -7f, zFace), dCore = BoxDist(x, z, xl - 0.2f, xr, zFace, zBack);
                h = Layered(h) + TNoise(x, z) * 0.9f * Mathf.Clamp01(dFloor / 2.5f) * Mathf.Clamp01(dCore / 2.5f);
                h = Mathf.Min(h, -0.2f + dFloor * 0.9f);              // the floor at the foot of the wall stays clear
                h = Mathf.Min(h, hgt - 0.3f + dCore * 1.2f);          // and nothing pokes through the top
                return h;
            }
            float gx0 = xl - span - 45f, gx1 = xr + spanR + 45f, gz0 = -95f, gz1 = zBack + 45f;
            GroundMesh(world, $"wall_{seed}_{Mathf.RoundToInt(hgt)}", gx0, gx1, gz0, gz1, 1.0f, H);
            bool Ok(float x, float z) => BoxDist(x, z, -2.1f, footR + 0.6f, -7.6f, zFace + 1.0f) > 0.6f && BoxDist(x, z, xl - 0.6f, xr + 0.5f, zFace - 0.5f, zBack + 0.6f) > 0.4f
                                         && !(z < zFace + 1.2f && x > -3f && x < footR + 1.5f)            // nothing grows in front of the climbing face
                                         && !(z < zFace + 0.1f && z > zFace - 1.6f);                       // nor right against the columns
            ScatterSlope(world, H, Ok, gx0 + 10f, gx1 - 10f, -38f, gz1 - 8f, seed * 13 + 5, 60, 34, 60, 18, 420,
                (x, z) => BoxDist(x, z, -7f, footR + 6f, -26f, zBack + 2f) > 0.01f && z > -48f && BoxDist(x, z, xl - span, xr + spanR, zFace, zBack) > 3f);
            MountainRing(world, (xl + xr) * 0.5f, zBack, -0.3f, seed);
            MakeStatic(cliff);
            return cliff;
        }

        /// <summary>The ground around a side path or shelter: H is that place's own height function; keep(x, z) = no props there.</summary>
        static void TrailTerrain(Transform world, string key, System.Func<float, float, float> H, System.Func<float, float, bool> keep, float x0, float x1, int seed)
        {
            GroundMesh(world, key, x0 - 40f, x1 + 40f, -42f, 60f, 0.8f, H);
            ScatterSlope(world, H, (x, z) => !keep(x, z), x0 - 30f, x1 + 30f, -30f, 50f, seed, 50, 28, 55, 14, 380, (x, z) => BoxDist(x, z, x0, x1, -5f, 14f) > 7f);
            MountainRing(world, (x0 + x1) * 0.5f, 22f, -4f, seed);
        }
    }
}
