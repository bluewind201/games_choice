using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ClayClimb.EditorTools
{
    /// <summary>Props and screen furniture shared by the stages (stall, merchant, acorn, hearts, sky).</summary>
    public static partial class BridgeSceneBuilder
    {
        /// <summary>Wooden market stall facing -Z (toward the camera side).</summary>
        static Transform Stall(Vector3 sp, Transform parent, float scale = 1f)
        {
            var mWood = ClayKit.Mat("Wood", new Color(0.52f, 0.32f, 0.18f));
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f));
            var mCloth = ClayKit.Mat("StallCloth", new Color(0.36f, 0.24f, 0.16f), 0.3f);
            var mPan = ClayKit.Mat("Pan", new Color(0.16f, 0.15f, 0.15f), 0.35f, 0.2f);
            var mAcorn = ClayKit.Mat("Acorn", new Color(0.78f, 0.55f, 0.26f), 0.35f, 0.3f);
            var mYellow = ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.3f, 0.45f);
            var mRed = ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.3f, 0.45f);
            var mOrange = ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.3f, 0.45f);
            var stall = new GameObject("Stall").transform; stall.SetParent(parent); stall.position = sp;
            foreach (float px in new[] { -0.8f, 0.8f }) foreach (float pz in new[] { -0.4f, 0.4f })
                ClayKit.Obj("Post", ClayKit.RoundedBox(new Vector3(0.13f, 1.75f, 0.13f), 0.05f, 3, 0.01f, 60), mWood, sp + new Vector3(px, 0.87f, pz), Vector3.one, null, stall);
            ClayKit.Obj("Counter", ClayKit.RoundedBox(new Vector3(1.9f, 0.14f, 1.0f), 0.06f, 3, 0.02f, 61), mWood, sp + new Vector3(0, 0.82f, 0), Vector3.one, null, stall);
            ClayKit.Obj("Apron", ClayKit.RoundedBox(new Vector3(1.8f, 0.5f, 0.06f), 0.03f, 3, 0.02f, 62), mCloth, sp + new Vector3(0, 0.55f, -0.48f), Vector3.one, null, stall);
            ClayKit.Obj("Roof", ClayKit.RoundedBox(new Vector3(2.2f, 0.12f, 1.35f), 0.05f, 3, 0.02f, 63), mTrunk, sp + new Vector3(0, 1.78f, -0.05f), Vector3.one, Quaternion.Euler(-12f, 0, 0), stall);
            ClayKit.Obj("Griddle", ClayKit.RoundedBox(new Vector3(0.8f, 0.07f, 0.55f), 0.03f, 3, 0f, 0), mPan, sp + new Vector3(-0.35f, 0.92f, 0), Vector3.one, null, stall);
            for (int i = 0; i < 5; i++)
                ClayKit.Obj("Pancake", ClayKit.Lump(0.08f, 70 + i), i % 2 == 0 ? mAcorn : mYellow, sp + new Vector3(-0.6f + (i % 3) * 0.25f, 0.98f, -0.12f + (i / 3) * 0.26f), new Vector3(0.2f, 0.05f, 0.2f), null, stall);
            for (int i = 0; i < 3; i++)
                ClayKit.Obj("Jar", ClayKit.Lump(0.05f, 80 + i), i == 1 ? mRed : mOrange, sp + new Vector3(0.35f + i * 0.22f, 1.0f, 0.1f), new Vector3(0.18f, 0.24f, 0.18f), null, stall);
            stall.localScale = Vector3.one * scale;
            return stall;
        }

        /// <summary>Merchant NPC (standing still) with a round yellow "!" bubble above her head. Returns the bubble.</summary>
        static Transform Merchant(Vector3 at, float yaw, float bubbleYaw, float bubblePitch, Transform parent, float scale = 1f)
        {
            var mBubble = ClayKit.Mat("Bubble", new Color(1f, 0.82f, 0.25f), 0.35f, 0.2f, new Color(0.35f, 0.26f, 0.05f));
            var mBang = ClayKit.Mat("Bang", new Color(0.78f, 0.22f, 0.10f), 0.35f, 0.2f);
            const string path = "Assets/Game/Characters/Sunja/sunja_idle.glb";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            float top = 1.9f * scale;
            if (prefab != null)
            {
                var npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                PrefabUtility.UnpackPrefabInstance(npc, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                npc.name = "Merchant";
                npc.transform.SetParent(parent);
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is AnimationClip clip) { clip.SampleAnimation(npc, 0f); break; }
                npc.transform.position = at; npc.transform.rotation = Quaternion.Euler(0, yaw, 0); npc.transform.localScale = Vector3.one * scale;
                var an = npc.GetComponent<Animator>(); if (an != null) Object.DestroyImmediate(an);
                var bounds = new Bounds(at, Vector3.zero);
                foreach (var r in npc.GetComponentsInChildren<Renderer>()) { bounds.Encapsulate(r.bounds); r.shadowCastingMode = ShadowCastingMode.On; }
                top = bounds.max.y - at.y;
            }
            var bub = new GameObject("Bubble").transform; bub.SetParent(parent);
            Vector3 bp = at + Vector3.up * (top + 0.62f * scale);
            bub.position = bp;
            ClayKit.Obj("Disc", ClayKit.Lump(0.03f, 3), mBubble, bp, new Vector3(0.78f, 0.78f, 0.2f) * scale, null, bub);
            ClayKit.Obj("Tail", ClayKit.Lump(0.05f, 4), mBubble, bp + new Vector3(-0.2f, -0.4f, 0) * scale, new Vector3(0.22f, 0.22f, 0.12f) * scale, null, bub);
            ClayKit.Obj("BangBar", ClayKit.RoundedBox(new Vector3(0.11f, 0.3f, 0.08f) * scale, 0.04f * scale, 3, 0f, 0), mBang, bp + new Vector3(0, 0.07f, -0.1f) * scale, Vector3.one, null, bub);
            ClayKit.Obj("BangDot", ClayKit.Lump(0.03f, 5), mBang, bp + new Vector3(0, -0.2f, -0.1f) * scale, Vector3.one * 0.12f * scale, null, bub);
            bub.rotation = Quaternion.Euler(bubblePitch, bubbleYaw, 0);
            return bub;
        }

        static void Acorn(Vector3 ap, float s, Transform parent)
        {
            var mAcorn = ClayKit.Mat("Acorn", new Color(0.78f, 0.55f, 0.26f), 0.35f, 0.3f);
            var mCap = ClayKit.Mat("AcornCap", new Color(0.45f, 0.29f, 0.16f), 0.3f, 0.6f);
            var rot = Quaternion.Euler(8f, 0, 12f);
            ClayKit.Obj("Acorn", ClayKit.Lump(0.04f, 21), mAcorn, ap, new Vector3(0.42f, 0.46f, 0.42f) * s, rot, parent);
            ClayKit.Obj("AcornCap", ClayKit.MossCap(3), mCap, ap + Vector3.up * 0.03f * s, new Vector3(0.48f, 0.44f, 0.48f) * s, rot, parent);
            ClayKit.Obj("AcornStem", ClayKit.RoundedBox(new Vector3(0.05f, 0.12f, 0.05f) * s, 0.02f * s, 2, 0f, 0), mCap, ap + new Vector3(-0.04f, 0.27f, 0.02f) * s, Vector3.one, rot, parent);
        }

        /// <summary>Five red hearts anchored to the top-left corner.</summary>
        static void HeartsCanvas(Camera cam, Climber climber)
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam; canvas.planeDistance = 2f;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var heart = ClayKit.HeartSprite();
            var ui = canvasGo.AddComponent<HeartsUI>();
            ui.climber = climber; ui.hearts = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var h = new GameObject("Heart" + (i + 1), typeof(Image));
                h.transform.SetParent(canvasGo.transform, false);
                var img = h.GetComponent<Image>(); img.sprite = heart; img.raycastTarget = false;
                var rt = h.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(44 + i * 76, -36); rt.sizeDelta = new Vector2(72, 72);
                ui.hearts[i] = img;
            }
        }

        /// <summary>Warm cream backdrop that is a little deeper toward the bottom (#F5E6C8 in the middle).</summary>
        static Material CreamSky()
        {
            const string tpath = "Assets/Game/Clay/CreamSky.png", mpath = "Assets/Game/Clay/CreamSky.mat";
            var tex = new Texture2D(8, 256, TextureFormat.RGB24, false);
            Color top = new Color(0.985f, 0.945f, 0.86f), mid = new Color(0.961f, 0.902f, 0.784f), bot = new Color(0.93f, 0.83f, 0.68f);
            for (int y = 0; y < 256; y++)
            {
                float t = y / 255f;
                // the horizon band is where the camera looks: keep the gradient gentle there
                Color c = t < 0.5f ? Color.Lerp(bot, mid, Mathf.SmoothStep(0f, 1f, t / 0.5f)) : Color.Lerp(mid, top, Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.5f));
                for (int x = 0; x < 8; x++) tex.SetPixel(x, y, c);
            }
            File.WriteAllBytes(tpath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tpath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(tpath);
            imp.wrapModeU = TextureWrapMode.Repeat; imp.wrapModeV = TextureWrapMode.Clamp; imp.mipmapEnabled = false; imp.sRGBTexture = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var m = AssetDatabase.LoadAssetAtPath<Material>(mpath);
            if (m == null) { m = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(m, mpath); }
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(tpath));
            m.SetFloat("_Exposure", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Far scenery under and behind the stage: a forested valley. Wooded slopes fall from both sides
        /// to a gorge with a river that runs under the bridge. Colours fade toward the backdrop cream with
        /// distance instead of using fog, and everything here is matte and casts no shadow.
        /// </summary>
        static void Backdrop(Transform parent, float x0, float x1, float iw, float id, float high,
            Material[] leaf, Material pine, Material trunk, Material rock, Material moss, Material grass, Material top)
        {
            var root = new GameObject("Backdrop").transform; root.SetParent(parent);
            var rnd = new System.Random(77);
            float R() => (float)rnd.NextDouble();
            var cream = new Color(0.955f, 0.89f, 0.77f);
            float coatWas = ClayKit.Coat; ClayKit.Coat = 0f;
            Color Fade(Color c, float t) => Color.Lerp(c, cream, t);
            void NoShadow(GameObject g) { g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            float mid = (x0 + x1) * 0.5f;
            float RiverX(float z) => mid + 4f * Mathf.Sin(z * 0.045f) + 2f * Mathf.Sin(z * 0.11f + 1.3f);
            const float BED = -36f;
            // the two play areas are flat shoulders of two mountains: steep rocky drops toward the gorge and toward
            // the camera, wooded slopes climbing on behind them
            float[] rx0 = { x0, x1 - iw }, rx1 = { x0 + iw, x1 }, peak = { 0f, high };
            float Steep(float d) => d < 8f ? d * 4.4f : 35.2f + (d - 8f) * 1.0f;   // near-vertical rock wall down to the river
            float Hump(float d, float rate, float cap) => d < cap ? d * rate : cap * rate - (d - cap) * 0.35f;
            float OutDist(float x, float z, int k)
            {
                float ox = x < rx0[k] ? rx0[k] - x : x > rx1[k] ? x - rx1[k] : 0f, oz = Mathf.Max(0f, Mathf.Abs(z) - id * 0.5f);
                return Mathf.Sqrt(ox * ox + oz * oz);
            }
            float Mount(float x, float z, int k)
            {
                float ox = x < rx0[k] ? x - rx0[k] : x > rx1[k] ? x - rx1[k] : 0f;
                float oz = z < -id * 0.5f ? z + id * 0.5f : z > id * 0.5f ? z - id * 0.5f : 0f;
                if (ox == 0f && oz == 0f) return peak[k] - 0.62f;                             // tucked under the turf slab
                float gorge = k == 0 ? Mathf.Max(0f, ox) : Mathf.Max(0f, -ox), outer = k == 0 ? Mathf.Max(0f, -ox) : Mathf.Max(0f, ox);
                float front = Mathf.Max(0f, -oz), back = Mathf.Max(0f, oz);
                float h = peak[k] - 0.15f - Steep(gorge) - Steep(front) + Hump(back, 0.38f, 22f) + (k == 0 ? -outer * 0.9f : Hump(outer, 0.3f, 20f));
                float dOut = Mathf.Sqrt(ox * ox + oz * oz);
                return h + (1.1f * Mathf.Sin(x * 0.31f + z * 0.23f) + 0.8f * Mathf.Sin(x * 0.17f - z * 0.41f + 1f)) * Mathf.Clamp01((dOut - 1f) / 5f);
            }
            float Ground(float x, float z) => Mathf.Max(Valley(x, z), Mathf.Max(Mount(x, z, 0), Mount(x, z, 1)));
            float Valley(float x, float z)
            {
                float d = Mathf.Abs(x - RiverX(z));
                float rise = Mathf.Clamp((d - 4.5f) * 0.62f, 0f, 24f);                       // slopes up from the river, then levels off
                float bumps = 2.2f * Mathf.Sin(x * 0.13f + z * 0.07f) + 1.6f * Mathf.Sin(x * 0.05f - z * 0.16f + 2f);
                return BED + rise + bumps * Mathf.Clamp01((d - 4.5f) / 12f) + Mathf.Max(0f, z - 60f) * 0.12f;   // far ridges climb a little
            }

            // ground: one big sculpted sheet
            const float GX0 = -85f, GX1 = 115f, GZ0 = -60f, GZ1 = 150f; const int NX = 176, NZ = 184;
            var verts = new Vector3[(NX + 1) * (NZ + 1)]; var uvs = new Vector2[verts.Length];
            for (int j = 0; j <= NZ; j++)
                for (int i = 0; i <= NX; i++)
                {
                    float x = Mathf.Lerp(GX0, GX1, i / (float)NX), z = Mathf.Lerp(GZ0, GZ1, j / (float)NZ);
                    verts[j * (NX + 1) + i] = new Vector3(x, Ground(x, z), z);
                    uvs[j * (NX + 1) + i] = new Vector2((x - GX0) / (GX1 - GX0), (z - GZ0) / (GZ1 - GZ0));
                }
            var tris = new int[NX * NZ * 6];
            for (int j = 0, t = 0; j < NZ; j++)
                for (int i = 0; i < NX; i++)
                {
                    int a = j * (NX + 1) + i, b = a + 1, c = a + NX + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var mesh = new Mesh { name = "backdrop_valley", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string mp = ClayKit.Dir + "/Meshes/backdrop_valley.asset";
            AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh, mp);
            // one painted colour map for the whole mountainside: the play areas' ochre soil spreads outward and
            // darkens slowly into forest floor, and steep faces turn to brown rock. No colour seam at the edges.
            var groundCol = Fade(new Color(0.60f, 0.43f, 0.21f), 0.12f);
            var mGround = ClayKit.Mat("BackGround", Color.white, 0.25f, 0f);
            {
                const int TN = 512;
                var topCol = top.GetColor("_BaseColor"); var rockCol = new Color(0.50f, 0.32f, 0.19f);
                var px = new Color32[TN * TN];
                for (int j = 0; j < TN; j++)
                    for (int i = 0; i < TN; i++)
                    {
                        float x = Mathf.Lerp(GX0, GX1, (i + 0.5f) / TN), z = Mathf.Lerp(GZ0, GZ1, (j + 0.5f) / TN);
                        float dMin = Mathf.Min(OutDist(x, z, 0), OutDist(x, z, 1)), g = Ground(x, z);
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dMin - 1.5f) / 16f));
                        var c = Color.Lerp(topCol, groundCol, t);
                        float steep = Mathf.Max(Mathf.Abs(Ground(x + 0.6f, z) - g), Mathf.Abs(Ground(x, z + 0.6f) - g)) / 0.6f;
                        c = Color.Lerp(c, rockCol, Mathf.Clamp01((steep - 1.1f) / 1.2f) * 0.85f);
                        float n = 0.5f + 0.25f * Mathf.Sin(x * 0.9f + z * 0.37f) + 0.25f * Mathf.Sin(x * 0.23f - z * 0.71f + 1.7f);   // kneaded blotches
                        c *= Mathf.Lerp(0.86f, 1.04f, n);
                        px[j * TN + i] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
                    }
                var tex = new Texture2D(TN, TN, TextureFormat.RGBA32, true);
                tex.SetPixels32(px);
                string tp = ClayKit.Dir + "/BackdropTint.png";
                File.WriteAllBytes(tp, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(tp);
                var imp = (TextureImporter)AssetImporter.GetAtPath(tp);
                imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
                mGround.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
                mGround.SetTextureScale("_BaseMap", Vector2.one);
                // the thumb-pressed clay surface rides on the detail slot so it can tile on its own
                var nrmTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ClayKit.Dir + "/ClayNormal.png");
                mGround.SetTexture("_DetailNormalMap", nrmTex);
                mGround.SetTextureScale("_DetailAlbedoMap", new Vector2((GX1 - GX0) / 14f, (GZ1 - GZ0) / 14f));
                mGround.SetFloat("_DetailNormalMapScale", 0.8f);
                mGround.EnableKeyword("_DETAIL_MULX2");
                EditorUtility.SetDirty(mGround);
            }
            NoShadow(ClayKit.Obj("ValleyGround", mesh, mGround, Vector3.zero, Vector3.one, null, root));

            // river along the gorge floor, with rocks and white water
            const int RN = 70;
            var rv = new Vector3[(RN + 1) * 2]; var ruv = new Vector2[rv.Length]; var rt = new int[RN * 6];
            for (int i = 0; i <= RN; i++)
            {
                float z = Mathf.Lerp(GZ0, GZ1, i / (float)RN), cx = RiverX(z);
                rv[i * 2] = new Vector3(cx - 4.6f, BED + 0.55f, z); rv[i * 2 + 1] = new Vector3(cx + 4.6f, BED + 0.55f, z);
                ruv[i * 2] = new Vector2(0, z / 9f); ruv[i * 2 + 1] = new Vector2(1, z / 9f);
                if (i < RN) { int a = i * 2; rt[i * 6] = a; rt[i * 6 + 1] = a + 2; rt[i * 6 + 2] = a + 1; rt[i * 6 + 3] = a + 1; rt[i * 6 + 4] = a + 2; rt[i * 6 + 5] = a + 3; }
            }
            var rmesh = new Mesh { name = "backdrop_river", vertices = rv, uv = ruv, triangles = rt };
            rmesh.RecalculateNormals(); rmesh.RecalculateTangents(); rmesh.RecalculateBounds();
            string rp = ClayKit.Dir + "/Meshes/backdrop_river.asset";
            AssetDatabase.DeleteAsset(rp); AssetDatabase.CreateAsset(rmesh, rp);
            var mRiver = ClayKit.WaterMat("BackRiver", new Color(0.22f, 0.66f, 0.76f, 0.96f));
            var river = ClayKit.Obj("ValleyRiver", rmesh, mRiver, Vector3.zero, Vector3.one, null, root);
            NoShadow(river); river.AddComponent<ClayClimb.WaterFlow>().speed = new Vector2(0f, 0.25f);
            var mBank = ClayKit.Mat("BackRock", Fade(new Color(0.60f, 0.58f, 0.55f), 0.2f), 0.3f, 0.5f);
            var mMoss = ClayKit.Mat("BackMoss", Fade(new Color(0.42f, 0.54f, 0.20f), 0.2f), 0.3f, 0.4f);
            var mFoam = ClayKit.Mat("BackFoam", new Color(0.93f, 0.98f, 0.97f), 0.3f, 0.3f);
            for (int i = 0; i < 150; i++)
            {
                float z = GZ0 + 6f + R() * (GZ1 - GZ0 - 12f), side = R() < 0.5f ? -1f : 1f;
                bool inWater = i % 3 == 0;
                float off = inWater ? R() * 3.6f : 4.2f + R() * 2.2f, s = inWater ? 1.2f + R() * 1.4f : 1.8f + R() * 2.6f;
                var p = new Vector3(RiverX(z) + side * off, BED + 0.5f + (inWater ? 0f : 0.3f), z);
                NoShadow(ClayKit.Obj("ValleyRock", ClayKit.Lump(0.22f, i % 8), mBank, p, new Vector3(s, s * 0.7f, s), Quaternion.Euler(0, R() * 360f, 0), root));
                if (i % 2 == 0) NoShadow(ClayKit.Obj("ValleyRockMoss", ClayKit.Lump(0.22f, (i + 3) % 8), mMoss, p + Vector3.up * s * 0.22f, new Vector3(s * 0.85f, s * 0.4f, s * 0.85f), Quaternion.Euler(0, R() * 360f, 0), root));
                if (inWater) NoShadow(ClayKit.Obj("ValleyFoam", ClayKit.Lump(0.3f, i % 5), mFoam, p + new Vector3(0, -0.15f, -s * 0.6f), new Vector3(s * 1.1f, 0.3f, s * 0.7f), Quaternion.Euler(0, R() * 360f, 0), root));
            }

            // forest: maples and pines packed over both slopes, three distance bands, each paler than the last
            Color[] leafCols = { new Color(0.84f, 0.22f, 0.13f), new Color(0.94f, 0.50f, 0.12f), new Color(0.96f, 0.74f, 0.18f), new Color(0.74f, 0.34f, 0.14f) };
            var pineCol = new Color(0.15f, 0.40f, 0.22f); var trunkCol = new Color(0.40f, 0.27f, 0.17f);
            var leafMats = new Material[3, 4]; var leafLight = new Material[3, 4]; var pineMats = new Material[3]; var pineLight = new Material[3]; var trunkMats = new Material[3];
            for (int band = 0; band < 3; band++)
            {
                float t = 0.20f + band * 0.17f;
                for (int k = 0; k < 4; k++)
                {
                    leafMats[band, k] = ClayKit.Mat($"BackLeaf{band}_{k}", Fade(leafCols[k], t), 0.3f, 0.4f);
                    leafLight[band, k] = ClayKit.Mat($"BackLeafLight{band}_{k}", Fade(Color.Lerp(leafCols[k], new Color(1f, 0.92f, 0.6f), 0.3f), t), 0.3f, 0.4f);
                }
                pineMats[band] = ClayKit.Mat($"BackPine{band}", Fade(pineCol, t), 0.3f, 0.4f);
                pineLight[band] = ClayKit.Mat($"BackPineLight{band}", Fade(new Color(0.26f, 0.52f, 0.26f), t), 0.3f, 0.4f);
                trunkMats[band] = ClayKit.Mat($"BackTrunk{band}", Fade(trunkCol, t), 0.3f, 0.4f);
            }
            // trail points (x, z): down the slope behind the start, up the mountain past the cabin
            var trail = new System.Collections.Generic.List<Vector2>();
            for (float d = 0.5f; d < 17f; d += 0.56f) trail.Add(new Vector2(x0 - d, 2.2f * Mathf.Sin(d * 0.22f)));
            int trailSplit = trail.Count;
            for (float d = 0.5f; d < 26f; d += 0.56f) trail.Add(new Vector2(x1 + d, 3f * Mathf.Sin(d * 0.16f) + d * 0.25f));
            bool OnTrail(float x, float z, float r)
            {
                foreach (var q in trail) if ((q.x - x) * (q.x - x) + (q.y - z) * (q.y - z) < r * r) return true;
                return false;
            }
            int made = 0;
            for (int tries = 0; tries < 18000 && made < 1900; tries++)
            {
                float x = GX0 + 4f + R() * (GX1 - GX0 - 8f), z = GZ0 + 4f + R() * (GZ1 - GZ0 - 8f);
                float d = Mathf.Abs(x - RiverX(z));
                if (d < 7.5f || OnTrail(x, z, 3.2f)) continue;                             // keep the river banks and the trail open
                float g = Ground(x, z), s = 3.3f + R() * 2.6f;
                // no trees on the rock walls of the gorge
                bool blocked = Mathf.Max(Mathf.Abs(Ground(x + 1f, z) - g), Mathf.Abs(Ground(x, z + 1f) - g)) > 1.3f;
                for (int k = 0; k < 2 && !blocked; k++)
                {
                    float dOut = OutDist(x, z, k);
                    if (dOut < 1.2f) blocked = true;                                         // not on the play area
                    // in front of or beside a play area (camera side): the top must stay under the 33 degree sightline
                    else if ((z < id * 0.5f || x < rx0[k]) && dOut < 30f && g + s * 1.3f > peak[k] - 0.4f - dOut * 0.62f) blocked = true;
                }
                if (blocked) continue;
                int band = z < 12f ? 0 : z < 60f ? 1 : 2;
                var bp = new Vector3(x, g, z);
                if (made % 5 < 2)
                {   // pine: three stacked skirts
                    NoShadow(ClayKit.Obj("FarTrunk", ClayKit.Lump(0.1f, 0), trunkMats[band], bp + Vector3.up * s * 0.15f, new Vector3(s * 0.16f, s * 0.5f, s * 0.16f), null, root));
                    for (int k = 0; k < 3; k++)
                        NoShadow(ClayKit.Obj("FarPine", ClayKit.Lump(0.12f, (made + k) % 8), k == 2 ? pineLight[band] : pineMats[band],
                            bp + Vector3.up * s * (0.42f + k * 0.34f), new Vector3(s * (0.78f - k * 0.2f), s * 0.5f, s * (0.78f - k * 0.2f)), Quaternion.Euler(0, R() * 360f, 0), root));
                }
                else
                {   // maple: trunk, round crown, a lighter ball on the sunny side
                    int k = made % 4;
                    NoShadow(ClayKit.Obj("FarTrunk", ClayKit.Lump(0.1f, 0), trunkMats[band], bp + Vector3.up * s * 0.2f, new Vector3(s * 0.16f, s * 0.6f, s * 0.16f), null, root));
                    NoShadow(ClayKit.Obj("FarMaple", ClayKit.Lump(0.22f, made % 8), leafMats[band, k], bp + Vector3.up * s * 0.7f, new Vector3(s, s * 0.82f, s), Quaternion.Euler(0, R() * 360f, 0), root));
                    NoShadow(ClayKit.Obj("FarMapleTop", ClayKit.Lump(0.22f, (made + 2) % 8), leafLight[band, k], bp + new Vector3(s * 0.12f, s * 0.98f, -s * 0.1f), new Vector3(s * 0.62f, s * 0.5f, s * 0.62f), Quaternion.Euler(0, R() * 360f, 0), root));
                }
                made++;
            }
            // thin mist puffs low in the gorge
            var mMist = ClayKit.Mat("BackCloud", new Color(1f, 0.975f, 0.93f), 0.3f, 0.3f);
            for (int i = 0; i < 5; i++)
            {
                float z = 62f + i * 16f, s = 5f + R() * 4f;
                for (int k = 0; k < 3; k++)
                    NoShadow(ClayKit.Obj("Mist", ClayKit.Lump(0.14f, (i + k) % 8), mMist, new Vector3(RiverX(z) + (R() - 0.5f) * 30f + k * s * 0.45f, BED + 9f + R() * 5f, z), new Vector3(s, s * 0.4f, s * 0.75f), Quaternion.Euler(0, R() * 360f, 0), root));
            }
            ClayKit.Coat = coatWas;

            // ---- around the two play areas: the mountainside is dressed like the stage itself, so the flat
            // tops read as clearings on a wooded mountain instead of slabs. Full-detail trees stand where they
            // cannot cover the play area; everything on the camera side stays low (bushes, grass, rocks).
            var near = new System.Collections.Generic.List<Vector3>();   // x, z, radius
            bool Clear(float x, float z, float r)
            {
                foreach (var q in near) if ((q.x - x) * (q.x - x) + (q.y - z) * (q.y - z) < (q.z + r) * (q.z + r)) return false;
                return true;
            }
            // ---- the stone path does not stop at the clearings: steps lead down the mountain behind the start
            // and climb on past the cabin, with a lantern every few metres
            {
                var mStone = ClayKit.Mat("Stone", new Color(0.66f, 0.66f, 0.68f), 0.22f);
                var mLampGlow = ClayKit.Mat("LanternGlow", new Color(1f, 0.85f, 0.55f), 0.4f, 0f, new Color(2.6f, 1.6f, 0.6f));
                for (int i = 0; i < trail.Count; i++)
                {
                    int lo = i < trailSplit ? 0 : trailSplit, hi = i < trailSplit ? trailSplit - 1 : trail.Count - 1;
                    var a = trail[i]; var b = trail[Mathf.Min(i + 1, hi)]; var pv = trail[Mathf.Max(i - 1, lo)];
                    var dir = new Vector2(b.x - pv.x, b.y - pv.y); if (dir.sqrMagnitude < 0.01f) continue;
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    float gy = Ground(a.x, a.y);
                    ClayKit.Obj("TrailStep", ClayKit.RoundedBox(new Vector3(1.5f + R() * 0.2f, 0.2f, 0.5f), 0.07f, 3, 0.01f, i % 6), mStone, new Vector3(a.x, gy + 0.05f, a.y), Vector3.one, Quaternion.Euler(0, yaw + (R() - 0.5f) * 8f, 0), root);
                    ClayKit.Obj("TrailSoil", ClayKit.Lump(0.25f, i % 8), top, new Vector3(a.x, gy - 0.22f, a.y), new Vector3(2.6f, 0.6f, 1.5f), Quaternion.Euler(0, yaw, 0), root);
                    near.Add(new Vector3(a.x, a.y, 1.3f));
                    if (i % 9 == 4)
                    {
                        var side = new Vector2(dir.y, -dir.x).normalized * 1.25f;
                        Lantern(new Vector3(a.x + side.x, Ground(a.x + side.x, a.y + side.y) - 0.05f, a.y + side.y), mStone, mLampGlow, root);
                        near.Add(new Vector3(a.x + side.x, a.y + side.y, 0.5f));
                    }
                }
            }
            var mOutA = ClayKit.Mat("OutcropA", new Color(0.56f, 0.36f, 0.21f), 0.25f, 0.9f);
            var mOutB = ClayKit.Mat("OutcropB", new Color(0.44f, 0.28f, 0.17f), 0.25f, 0.9f);
            for (int k = 0; k < 2; k++)
            {
                int trees = 0, lows = 0, crags = 0;
                for (int tries = 0; tries < 9000; tries++)
                {
                    float x = rx0[k] - 26f + R() * (iw + 52f), z = -id * 0.5f - 22f + R() * (id + 48f);
                    float dOut = OutDist(x, z, k);
                    if (dOut < 0.5f || dOut > 26f || OutDist(x, z, 1 - k) < 0.5f) continue;
                    if (Mathf.Abs(z) < 1.6f && (k == 0 ? x > rx1[k] : x < rx0[k])) continue;        // keep the bridge line open
                    float g = Ground(x, z);
                    if (g < peak[k] - 34f) continue;
                    float steep = Mathf.Max(Mathf.Abs(Ground(x + 0.8f, z) - g), Mathf.Abs(Ground(x, z + 0.8f) - g)) / 0.8f;
                    bool cameraSide = z < id * 0.5f || x < rx0[k];
                    if (steep > 1.5f)
                    {   // rock face: layered brown crags and grey boulders pressed into the slope
                        if (crags >= 300 || !Clear(x, z, 0.9f)) continue;
                        float s = 1.6f + R() * 2.4f;
                        var mat = crags % 4 == 0 ? rock : crags % 2 == 0 ? mOutA : mOutB;
                        ClayKit.Obj("Crag", ClayKit.Lump(0.3f, crags % 8), mat, new Vector3(x, g - s * 0.1f, z), new Vector3(s * 1.3f, s * 0.55f, s), Quaternion.Euler((R() - 0.5f) * 16f, R() * 360f, 0), root);
                        if (crags % 5 == 0) ClayKit.Obj("CragMoss", ClayKit.Lump(0.3f, (crags + 2) % 8), moss, new Vector3(x, g + s * 0.14f, z), new Vector3(s * 0.9f, s * 0.3f, s * 0.7f), Quaternion.Euler(0, R() * 360f, 0), root);
                        near.Add(new Vector3(x, z, 0.9f)); crags++;
                        continue;
                    }
                    float h = 2.5f + R() * 1.7f;
                    bool tall = trees < 46 && dOut > 1.6f && !(cameraSide && g + h * 1.1f > peak[k] - 0.4f - dOut * 0.62f);
                    if (tall && Clear(x, z, h * 0.3f))
                    {
                        near.Add(new Vector3(x, z, h * 0.3f));
                        if (trees % 5 < 2) Pine(new Vector3(x, g - 0.1f, z), h + 0.3f, pine, trunk, root);
                        else Maple(new Vector3(x, g - 0.1f, z), h, leaf, trunk, root, trees + k * 3, R);
                        trees++;
                    }
                    else if (lows < 230 && Clear(x, z, 0.45f))
                    {
                        float s = 0.45f + R() * 0.55f;
                        if (cameraSide && g + s > peak[k] - 0.3f - dOut * 0.62f) continue;
                        near.Add(new Vector3(x, z, 0.45f));
                        if (lows % 4 == 0) MossRock(new Vector3(x, g - 0.05f, z), s * 1.3f, rock, moss, root, 200 + lows);
                        else ClayKit.Obj("Bush", ClayKit.Lump(0.3f, lows % 8), lows % 5 == 1 ? leaf[lows % 3] : (lows % 2 == 0 ? grass : moss), new Vector3(x, g + s * 0.22f, z), new Vector3(s * 1.3f, s * 0.8f, s * 1.1f), Quaternion.Euler(0, R() * 360f, 0), root);
                        lows++;
                    }
                }
            }

            // ---- soften the rectangular outline: soil mounds straddle the edges of the play areas, a second
            // looser ring melts into the mountainside, grass grows over the seam
            var mBlend = ClayKit.Mat("GroundBlend", Color.Lerp(top.GetColor("_BaseColor"), groundCol, 0.5f), 0.24f);
            for (int k = 0; k < 2; k++)
            {
                float w = rx1[k] - rx0[k], per = 2f * (w + id);
                int n = 0;
                for (float t = 0f; t < per; t += 0.75f, n++)
                {
                    Vector2 p, nrm;
                    if (t < w) { p = new Vector2(rx0[k] + t, -id * 0.5f); nrm = new Vector2(0, -1); }
                    else if (t < w + id) { p = new Vector2(rx1[k], -id * 0.5f + (t - w)); nrm = new Vector2(1, 0); }
                    else if (t < 2 * w + id) { p = new Vector2(rx1[k] - (t - w - id), id * 0.5f); nrm = new Vector2(0, 1); }
                    else { p = new Vector2(rx0[k], id * 0.5f - (t - 2 * w - id)); nrm = new Vector2(-1, 0); }
                    if (Mathf.Abs(nrm.x) > 0.5f && Mathf.Abs(p.y) < 1.9f) continue;                    // bridge head and the path's far end
                    if (k == 0 && nrm.y < -0.5f && p.x > -5.4f && p.x < -1.4f) continue;              // creek mouth and waterfall
                    if (k == 0 && nrm.x < -0.5f && p.y > -4.2f && p.y < -1.0f) continue;              // creek source
                    var q = p + nrm * (0.15f + R() * 0.55f);
                    float s = 1.5f + R() * 1.3f;
                    ClayKit.Obj("RimMound", ClayKit.Lump(0.22f, n % 8), top, new Vector3(q.x, peak[k] - 0.27f - R() * 0.05f, q.y), new Vector3(s, 0.58f + R() * 0.1f, s * (0.8f + R() * 0.4f)), Quaternion.Euler(0, R() * 360f, 0), root);
                    var q2 = p + nrm * (1.3f + R() * 1.8f) + new Vector2(nrm.y, -nrm.x) * (R() - 0.5f);
                    float s2 = 2.0f + R() * 1.6f, y2 = Mathf.Min(peak[k] - 0.45f, Ground(q2.x, q2.y) + 0.1f);
                    if (Ground(q2.x, q2.y) > peak[k] - 3f)
                        ClayKit.Obj("RimSoil", ClayKit.Lump(0.25f, (n + 3) % 8), n % 2 == 0 ? mBlend : top, new Vector3(q2.x, y2, q2.y), new Vector3(s2, 0.7f + R() * 0.3f, s2 * 0.85f), Quaternion.Euler((R() - 0.5f) * 14f, R() * 360f, (R() - 0.5f) * 14f), root);
                    if (n % 2 == 0)
                    {
                        var q3 = p + nrm * (R() * 0.7f);
                        float gs = 0.3f + R() * 0.3f;
                        ClayKit.Obj("RimGrass", ClayKit.Lump(0.3f, n % 8), n % 4 == 0 ? grass : moss, new Vector3(q3.x, peak[k] + gs * 0.12f, q3.y), new Vector3(gs * 1.4f, gs * 0.7f, gs * 1.1f), Quaternion.Euler(0, R() * 360f, 0), root);
                    }
                }
            }

            // ---- the gorge walls beside the bridge: hanging vines, pines leaning out of the rock, thin falls
            var mFallThin = ClayKit.WaterMat("WaterfallMat", new Color(0.30f, 0.72f, 0.84f, 0.95f));
            for (int k = 0; k < 2; k++)
            {
                float sgn = k == 0 ? 1f : -1f;                                         // which way the wall faces
                float WallX(float y) => (k == 0 ? rx1[0] : rx0[1]) + sgn * (peak[k] - 0.15f - y) / 4.4f;
                for (int i = 0; i < 26; i++)                                           // vines: strings of leaf beads
                {
                    float z = -15f + R() * 34f;
                    if (Mathf.Abs(z) < 1.3f) continue;
                    float yTop = peak[k] - 0.6f - R() * 9f; int beads = 7 + (int)(R() * 9);
                    for (int b = 0; b < beads; b++)
                    {
                        float y = yTop - b * 0.42f, bs = 0.34f + R() * 0.18f;
                        ClayKit.Obj("Vine", ClayKit.Lump(0.3f, (i + b) % 8), b % 3 == 0 ? grass : moss, new Vector3(WallX(y) + sgn * 0.12f, y, z + Mathf.Sin(b * 0.8f + i) * 0.14f),
                            new Vector3(bs * 0.6f, bs, bs * 1.1f), Quaternion.Euler(0, R() * 360f, 0), root);
                    }
                }
                for (int i = 0; i < 12; i++)                                           // pines growing out of the wall
                {
                    float z = i % 3 == 0 ? -4f - R() * 10f : 2.2f + R() * 14f;
                    float y = (z < 0 ? -9f : -3.5f) - R() * 16f + peak[k], h = 2.6f + R() * 1.6f;
                    var bp = new Vector3(WallX(y) - sgn * 0.2f, y, z);
                    ClayKit.Obj("Ledge", ClayKit.Lump(0.3f, i % 8), i % 2 == 0 ? rock : mOutA, bp + new Vector3(sgn * 0.3f, -0.25f, 0), new Vector3(2.2f, 0.9f, 2.4f), Quaternion.Euler(0, R() * 360f, 0), root);
                    Pine(bp, h, pine, trunk, root);
                    var pr = root.GetChild(root.childCount - 1);
                    pr.rotation = Quaternion.Euler((R() - 0.5f) * 14f, 0, -sgn * (24f + R() * 16f));
                }
                for (int i = 0; i < 2; i++)                                            // thin waterfalls down the wall
                {
                    float z = i == 0 ? 6.5f + k * 3f : -8.5f - k * 2f, yTop = peak[k] - 1.5f, len = 20f;
                    var d = new Vector3(sgn * 0.222f, -0.975f, 0f); var nrm3 = new Vector3(sgn * 0.975f, 0.222f, 0f);
                    var topP = new Vector3(WallX(yTop), yTop, z);
                    var fall = ClayKit.Obj("WallFall", ClayKit.WaterSheet(3), mFallThin, topP + d * len * 0.5f + nrm3 * 0.45f, new Vector3(1.0f, 1f, len), Quaternion.LookRotation(-d, nrm3), root);
                    fall.AddComponent<ClayClimb.WaterFlow>().speed = new Vector2(0f, 0.5f);
                    for (int f = 0; f < 5; f++)
                    {
                        ClayKit.Obj("WallFallFoam", ClayKit.Lump(0.3f, f), mFoam, topP + nrm3 * 0.5f + new Vector3(0, (f % 2) * 0.2f, (f - 2) * 0.25f), new Vector3(0.5f, 0.35f, 0.45f), null, root);
                        ClayKit.Obj("WallFallFoam", ClayKit.Lump(0.3f, f + 2), mFoam, topP + d * len + nrm3 * 0.6f + new Vector3(0, (f % 2) * 0.3f, (f - 2) * 0.4f), new Vector3(0.9f, 0.6f, 0.8f), null, root);
                    }
                    ClayKit.Obj("WallFallRock", ClayKit.Lump(0.3f, i + 4), rock, topP + new Vector3(-sgn * 0.3f, 0.5f, 0), new Vector3(2.4f, 1.2f, 2.6f), null, root);
                }
            }
        }
    }
}
