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
        /// Far scenery under and behind the stage: the quarter-view camera looks down, so the backdrop is
        /// a layer of autumn hills far below with a sea of cream clouds drifting between them and the islands.
        /// Colours fade toward the backdrop cream with distance instead of using fog.
        /// </summary>
        static void Backdrop(Transform parent, float x0, float x1)
        {
            var root = new GameObject("Backdrop").transform; root.SetParent(parent);
            var rnd = new System.Random(77);
            float R() => (float)rnd.NextDouble();
            var cream = new Color(0.955f, 0.89f, 0.77f);
            float coatWas = ClayKit.Coat; ClayKit.Coat = 0f;   // far scenery stays matte so it does not compete with the stage
            Color Fade(Color c, float t) => Color.Lerp(c, cream, t);
            Color[] hillCols = { new Color(0.80f, 0.52f, 0.22f), new Color(0.72f, 0.36f, 0.18f), new Color(0.56f, 0.56f, 0.24f), new Color(0.86f, 0.66f, 0.28f) };
            Color[] treeCols = { new Color(0.86f, 0.25f, 0.14f), new Color(0.95f, 0.52f, 0.12f), new Color(0.97f, 0.76f, 0.18f), new Color(0.20f, 0.45f, 0.24f) };
            var hillMats = new Material[3, 4]; var treeMats = new Material[3, 4];
            for (int band = 0; band < 3; band++)
                for (int k = 0; k < 4; k++)
                {
                    float t = 0.52f + band * 0.14f;
                    hillMats[band, k] = ClayKit.Mat($"BackHill{band}_{k}", Fade(hillCols[k], t), 0.25f, 0.5f, null, 10f);
                    treeMats[band, k] = ClayKit.Mat($"BackTree{band}_{k}", Fade(treeCols[k], t), 0.3f, 0.4f);
                }
            var mCloud = ClayKit.Mat("BackCloud", new Color(1f, 0.975f, 0.93f), 0.3f, 0.3f);
            var mCloudShade = ClayKit.Mat("BackCloudShade", new Color(0.97f, 0.90f, 0.80f), 0.3f, 0.3f);
            var mLake = ClayKit.WaterMat("BackLake", new Color(0.36f, 0.72f, 0.80f, 0.95f));
            void NoShadow(GameObject g) { var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            // rolling hills, three depth bands (near / middle / far), each paler than the last
            for (int i = 0; i < 70; i++)
            {
                float x = x0 - 45f + R() * (x1 - x0 + 110f), z = -30f + R() * 135f;
                int band = z < 20f ? 0 : z < 60f ? 1 : 2;
                float w = 20f + R() * 22f, ht = 12f + R() * 10f, yTop = -47f + R() * 8f + band * 3f;
                var hill = ClayKit.Obj("Hill", ClayKit.Lump(0.22f, i % 8), hillMats[band, i % 4], new Vector3(x, yTop - ht * 0.5f, z), new Vector3(w, ht, w * (0.8f + R() * 0.4f)), Quaternion.Euler(0, R() * 360f, 0), root);
                NoShadow(hill);
                int trees = 5 + (int)(R() * 7);
                for (int k = 0; k < trees; k++)
                {
                    float a = R() * 6.283f, d = R() * w * 0.3f, s = 2.6f + R() * 2.4f;
                    var tp = new Vector3(x + Mathf.Cos(a) * d, yTop - d * d / w * 0.9f + s * 0.25f, z + Mathf.Sin(a) * d);
                    int tc = (i + k) % 4;
                    var t = ClayKit.Obj("HillTree", ClayKit.Lump(0.2f, k % 8), treeMats[band, tc], tp, tc == 3 ? new Vector3(s * 0.7f, s * 1.5f, s * 0.7f) : new Vector3(s, s * 0.85f, s), Quaternion.Euler(0, R() * 360f, 0), root);
                    NoShadow(t);
                }
            }
            // a winding river on the valley floor, glinting between the hills
            for (int i = 0; i < 26; i++)
            {
                float t = i / 25f;
                var p = new Vector3(Mathf.Lerp(x0 - 30f, x1 + 40f, t), -55.2f, 22f + Mathf.Sin(t * 9f) * 14f + t * 30f);
                NoShadow(ClayKit.Obj("ValleyRiver", ClayKit.Lump(0.1f, i % 4), mLake, p, new Vector3(15f, 0.6f, 8f), Quaternion.Euler(0, Mathf.Cos(t * 9f) * 40f, 0), root));
            }
            var mFloor = ClayKit.Mat("BackFloor", Fade(new Color(0.78f, 0.60f, 0.30f), 0.6f), 0.25f, 0.8f, null, 30f);
            NoShadow(ClayKit.Obj("ValleyFloor", ClayKit.RoundedBox(new Vector3(420f, 2f, 320f), 0.5f, 2, 0f, 0), mFloor, new Vector3((x0 + x1) * 0.5f, -57f, 40f), Vector3.one, null, root));

            // sea of clouds: flat-bottomed puffs in loose rows between the valley and the islands
            for (int i = 0; i < 30; i++)
            {
                float x = x0 - 35f + R() * (x1 - x0 + 90f), z = -22f + R() * 110f, y = -34f + R() * 12f;
                // leave the air right under the bridge open so the drop still reads
                float s = 6f + R() * 6f;
                int puffs = 3 + (int)(R() * 3);
                for (int k = 0; k < puffs; k++)
                {
                    float ks = s * (0.55f + R() * 0.5f);
                    var cp = new Vector3(x + (k - puffs * 0.5f) * s * 0.42f, y + ks * 0.14f, z + (R() - 0.5f) * s * 0.3f);
                    NoShadow(ClayKit.Obj("Cloud", ClayKit.Lump(0.14f, (i + k) % 8), k % 3 == 2 ? mCloudShade : mCloud, cp, new Vector3(ks, ks * 0.5f, ks * 0.8f), Quaternion.Euler(0, R() * 360f, 0), root));
                }
            }
            ClayKit.Coat = coatWas;
        }
    }
}
