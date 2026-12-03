using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Builds the gray-box rope bridge scene, takes screenshots and runs an auto test.
    /// Menu: ClayClimb/...   Batch: -executeMethod ClayClimb.EditorTools.BridgeSceneBuilder.BuildAll
    /// </summary>
    public static partial class BridgeSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/RopeBridge_Greybox.unity";
        const string MatDir = "Assets/Game/Materials";
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../art/unity-greybox-2026-12-03"));

        [MenuItem("ClayClimb/1. Build rope bridge scene")]
        public static void BuildScene()
        {
            Directory.CreateDirectory(MatDir);
            ClayKit.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rnd = new System.Random(3);
            float R() => (float)rnd.NextDouble();

            // ---- clay palette (taken from the reference diorama images) ----
            var mGround = ClayKit.Mat("Ground", new Color(0.88f, 0.60f, 0.33f));
            var mDirt1 = ClayKit.Mat("Dirt1", new Color(0.66f, 0.40f, 0.22f));
            var mDirt2 = ClayKit.Mat("Dirt2", new Color(0.50f, 0.30f, 0.18f));
            var mCliff = ClayKit.Mat("CliffRock", new Color(0.58f, 0.48f, 0.40f));
            var mGrass = ClayKit.Mat("Grass", new Color(0.42f, 0.60f, 0.22f));
            var mStone = ClayKit.Mat("Stone", new Color(0.66f, 0.66f, 0.68f), 0.22f);
            var mRock = ClayKit.Mat("Rock", new Color(0.62f, 0.61f, 0.60f), 0.3f, 0.35f);
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f);
            var mValley = ClayKit.Mat("Valley", new Color(0.46f, 0.58f, 0.26f));
            var mRiver = ClayKit.WaterMat("River", new Color(0.12f, 0.60f, 0.74f, 0.86f));
            var mStreamBed = ClayKit.Mat("StreamBed", new Color(0.10f, 0.36f, 0.50f), 0.5f, 0.5f);
            var mGlint = ClayKit.Mat("Glint", Color.white, 0.9f, 0f, new Color(6f, 6f, 5.6f));
            var mFoam = ClayKit.Mat("Foam", new Color(0.80f, 0.95f, 0.96f), 0.8f, 0.3f, new Color(0.15f, 0.25f, 0.26f));
            var mPlank = ClayKit.Mat("Plank", new Color(0.62f, 0.40f, 0.24f));
            var mPlank2 = ClayKit.Mat("Plank2", new Color(0.70f, 0.47f, 0.28f));
            var mRotten = ClayKit.Mat("PlankRotten", new Color(0.56f, 0.40f, 0.26f));
            var mRottenKnown = ClayKit.Mat("PlankRottenKnown", new Color(0.72f, 0.26f, 0.16f));
            var mRope = ClayKit.Mat("Rope", new Color(0.84f, 0.67f, 0.42f), 0.2f, 0f);
            var mWood = ClayKit.Mat("Wood", new Color(0.52f, 0.32f, 0.18f));
            var mHero = ClayKit.Mat("HeroJacket", new Color(0.16f, 0.21f, 0.36f));
            var mSkin = ClayKit.Mat("Skin", new Color(0.98f, 0.80f, 0.66f), 0.35f, 0.3f);
            var mHair = ClayKit.Mat("Hair", new Color(0.10f, 0.09f, 0.10f), 0.3f);
            var mPack = ClayKit.Mat("Backpack", new Color(0.55f, 0.36f, 0.22f));
            var mRed = ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f);
            var mOrange = ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f);
            var mYellow = ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f);
            var mPine = ClayKit.Mat("Pine", new Color(0.26f, 0.55f, 0.27f), 0.38f, 0.4f);
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f));
            var mLamp = ClayKit.Mat("LanternGlow", new Color(1f, 0.85f, 0.55f), 0.4f, 0f, new Color(2.6f, 1.6f, 0.6f));
            var mFar = ClayKit.Mat("FarIsland", new Color(0.86f, 0.70f, 0.50f));
            var mFarTop = ClayKit.Mat("FarIslandTop", new Color(0.90f, 0.55f, 0.28f));
            var leafMats = new[] { mRed, mOrange, mYellow };

            Mesh lump(int s, float l = 0.18f) => ClayKit.Lump(l, s);

            // ---- light & atmosphere: warm golden hour, soft ----
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.90f, 0.76f);
            sun.intensity = 1.7f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(40f, -42f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.84f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.66f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.32f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.93f, 0.84f, 0.68f);
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 100f;

            const float L = 30f;
            var world = new GameObject("World").transform;

            // ---- two compact clay islands (diorama size: between the reference art and v1) ----
            const float IW = 9f, ID = 11f; // island top width (x) and depth (z)
            var taken = new System.Collections.Generic.List<Vector4>(); // x, z, radius, unused
            bool Free(float x, float z, float r)
            {
                foreach (var t in taken) if ((new Vector2(t.x - x, t.y - z)).sqrMagnitude < (t.z + r) * (t.z + r)) return false;
                return true;
            }
            void Take(float x, float z, float r) => taken.Add(new Vector4(x, z, r, 0));
            // keep the walking path and bridge heads clear
            for (float x = -IW; x <= L + IW; x += 0.8f) if (x < 0.2f || x > L - 0.2f) Take(x, 0, 1.0f);
            Take(-0.3f, 0, 1.6f); Take(L + 0.3f, 0, 1.6f);

            foreach (float cx in new[] { -IW / 2f, L + IW / 2f })
            {
                bool leftIsl = cx < 0;
                var isl = new GameObject(leftIsl ? "IslandLeft" : "IslandRight").transform;
                isl.SetParent(world);
                ClayKit.Obj("Top", ClayKit.RoundedBox(new Vector3(IW, 1.0f, ID), 0.45f, 6, 0.04f, 1), mGround, new Vector3(cx, -0.5f, 0), Vector3.one, null, isl);
                ClayKit.Obj("Band1", ClayKit.RoundedBox(new Vector3(IW - 0.3f, 1.8f, ID - 0.3f), 0.5f, 5, 0.08f, 2), mDirt1, new Vector3(cx, -1.7f, 0), Vector3.one, null, isl);
                ClayKit.Obj("Band2", ClayKit.RoundedBox(new Vector3(IW - 0.6f, 3.6f, ID - 0.6f), 0.6f, 5, 0.12f, 3), mDirt2, new Vector3(cx, -4.3f, 0), Vector3.one, null, isl);
                ClayKit.Obj("Rock", ClayKit.RoundedBox(new Vector3(IW - 1.0f, 16f, ID - 1.0f), 1.2f, 5, 0.3f, 4), mCliff, new Vector3(cx, -13.5f, 0), Vector3.one, null, isl);

                // stone path tiles from the island back edge to the bridge
                float x0 = leftIsl ? -IW + 0.5f : L + 0.6f, x1 = leftIsl ? -0.6f : L + IW - 0.5f;
                for (float x = x0; x < x1; x += 0.52f)
                    for (int k = -1; k <= 1; k++)
                    {
                        if (R() < 0.1f) continue;
                        var sz = new Vector3(0.42f + R() * 0.08f, 0.12f, 0.46f + R() * 0.1f);
                        ClayKit.Obj("Tile", ClayKit.RoundedBox(sz, 0.06f, 3, 0f, 0), mStone,
                            new Vector3(x + R() * 0.08f, 0.02f, k * 0.52f + (R() - 0.5f) * 0.08f), Vector3.one, Quaternion.Euler(0, (R() - 0.5f) * 14f, 0), isl);
                    }
                // lanterns along the path
                for (float x = x0 + 1.2f; x < x1 - 0.6f; x += 2.6f)
                {
                    float z = ((int)(x * 3) % 2 == 0 ? 1 : -1) * 1.15f;
                    Lantern(new Vector3(x, 0, z), mStone, mLamp, isl); Take(x, z, 0.4f);
                }
                // fallen leaves everywhere, more near trees
                for (int i = 0; i < 90; i++)
                {
                    var p = new Vector3(cx + (R() - 0.5f) * (IW - 0.4f), 0.03f, (R() - 0.5f) * (ID - 0.4f));
                    ClayKit.Obj("Leaf", lump(50 + i % 5, 0.2f), leafMats[i % 3], p, new Vector3(0.16f, 0.03f, 0.12f), Quaternion.Euler(0, R() * 360, 0), isl);
                }
            }

            // ---- left island: log cabin behind the path, a little stream in front ----
            Cabin(new Vector3(-5.6f, 0, 3.0f), mWood, mTrunk, mLamp, world); Take(-5.6f, 3.0f, 2.0f);
            {
                var sp = new Vector3(-5.4f, 0.0f, -3.5f);
                var srot = Quaternion.Euler(0, 12f, 0);
                ClayKit.Obj("StreamBank", ClayKit.RoundedBox(new Vector3(1.9f, 0.16f, 4.0f), 0.12f, 3, 0.05f, 30), mDirt2, sp + Vector3.down * 0.02f, Vector3.one, srot, world);
                ClayKit.Obj("StreamBed", ClayKit.RoundedBox(new Vector3(1.5f, 0.1f, 3.9f), 0.08f, 3, 0.03f, 32), mStreamBed, sp + Vector3.up * 0.02f, Vector3.one, srot, world);
                var water = ClayKit.Obj("Stream", ClayKit.WaterSheet(1), mRiver, sp + Vector3.up * 0.09f, new Vector3(1.45f, 1f, 3.9f), srot, world);
                water.AddComponent<ClayClimb.WaterFlow>();
                var glints = new GameObject("Glints").transform; glints.SetParent(world);
                glints.gameObject.AddComponent<ClayClimb.Twinkle>();
                for (int i = 0; i < 44; i++) // glints that catch the light
                {
                    var q = sp + srot * new Vector3((R() - 0.5f) * 1.2f, 0.11f, (R() - 0.5f) * 3.6f);
                    float gs = 0.5f + R();
                    ClayKit.Obj("Glint", lump(400 + i % 4, 0.1f), mGlint, q, new Vector3(0.035f, 0.01f, 0.03f) * gs, srot * Quaternion.Euler(0, R() * 90f, 0), glints);
                }
                for (int i = 0; i < 16; i++) // pale foam along both banks
                {
                    float side = i % 2 == 0 ? 0.66f : -0.66f;
                    var q = sp + srot * new Vector3(side, 0.1f, -1.8f + (i / 2) * 0.5f + R() * 0.2f);
                    ClayKit.Obj("Foam", lump(410 + i % 5, 0.3f), mFoam, q, new Vector3(0.14f, 0.03f, 0.35f), srot, world);
                }
                // stepping stones across the stream
                for (int i = 0; i < 3; i++)
                {
                    var q = sp + srot * new Vector3(-0.45f + i * 0.45f, 0.06f, 0.4f);
                    ClayKit.Obj("StepStone", ClayKit.RoundedBox(new Vector3(0.34f, 0.18f, 0.3f), 0.09f, 3, 0.03f, 33 + i), mRock, q, Vector3.one, srot, world);
                    ClayKit.Obj("StepMoss", ClayKit.RoundedBox(new Vector3(0.32f, 0.06f, 0.28f), 0.03f, 3, 0.03f, 36 + i), mMoss, q + Vector3.up * 0.1f, Vector3.one, srot, world);
                }
                for (int i = 0; i < 7; i++)
                {
                    float t = i / 6f - 0.5f;
                    var q = sp + Quaternion.Euler(0, 12f, 0) * new Vector3((i % 2 == 0 ? 1.0f : -1.0f), 0, t * 3.6f);
                    MossRock(q, 0.35f + R() * 0.3f, mRock, mMoss, world, 60 + i);
                }
                Take(sp.x, sp.z, 1.4f); Take(sp.x - 0.4f, sp.z - 1.8f, 1.0f); Take(sp.x + 0.4f, sp.z + 1.6f, 1.0f);
            }
            Signpost(new Vector3(-2.2f, 0, -1.4f), mWood, world); Take(-2.2f, -1.4f, 0.5f);
            Signpost(new Vector3(L + 2.4f, 0, 1.4f), mWood, world); Take(L + 2.4f, 1.4f, 0.5f);
            // big mossy rocks at the bridge heads, like the reference
            MossRock(new Vector3(-1.2f, 0, 2.0f), 1.2f, mRock, mMoss, world, 90); Take(-1.2f, 2.0f, 0.9f);
            MossRock(new Vector3(L + 1.3f, 0, -2.1f), 1.3f, mRock, mMoss, world, 91); Take(L + 1.3f, -2.1f, 1.0f);
            // rope fences beside the bridge heads
            foreach (float fx in new[] { -1.6f, L + 1.6f })
                foreach (int side in new[] { 1, -1 })
                    for (int k = 0; k < 3; k++)
                    {
                        float x = fx + (fx < 0 ? -k : k) * 0.7f;
                        ClayKit.Obj("FencePost", ClayKit.RoundedBox(new Vector3(0.14f, 0.7f, 0.14f), 0.05f, 3, 0.01f, 40 + k), mWood, new Vector3(x, 0.35f, side * 1.4f), Vector3.one, null, world);
                    }

            // ---- dense trees, rocks and bushes packed around the path (rejection sampling) ----
            int placed = 0;
            for (int tries = 0; tries < 2000 && placed < 46; tries++)
            {
                bool left = R() < 0.5f;
                float x = left ? -IW + 0.6f + R() * (IW - 1.0f) : L + 0.4f + R() * (IW - 1.0f);
                float z = (R() - 0.5f) * (ID - 1.2f);
                float h = 2.0f + R() * 1.6f, r = h * 0.36f;
                if (!Free(x, z, r)) continue;
                Take(x, z, r);
                if (placed % 5 < 2) Pine(new Vector3(x, 0, z), h, mPine, mTrunk, world);
                else Maple(new Vector3(x, 0, z), h, leafMats, mTrunk, world, placed, R);
                placed++;
            }
            for (int tries = 0, rocks = 0; tries < 1500 && rocks < 26; tries++)
            {
                bool left = R() < 0.5f;
                float x = left ? -IW + 0.4f + R() * (IW - 0.6f) : L + 0.3f + R() * (IW - 0.6f);
                float z = (R() - 0.5f) * (ID - 0.6f);
                float s = 0.4f + R() * 0.7f;
                if (!Free(x, z, s * 0.6f)) continue;
                Take(x, z, s * 0.6f);
                MossRock(new Vector3(x, 0, z), s, mRock, mMoss, world, 120 + rocks);
                rocks++;
            }
            for (int tries = 0, bushes = 0; tries < 2000 && bushes < 60; tries++)
            {
                bool left = R() < 0.5f;
                float x = left ? -IW + 0.3f + R() * (IW - 0.4f) : L + 0.2f + R() * (IW - 0.4f);
                float z = (R() - 0.5f) * (ID - 0.4f);
                float s = 0.3f + R() * 0.35f;
                if (!Free(x, z, s * 0.4f)) continue;
                Take(x, z, s * 0.4f);
                var m = bushes % 4 == 0 ? leafMats[bushes % 3] : (bushes % 2 == 0 ? mGrass : mMoss);
                ClayKit.Obj("Bush", lump(bushes % 8, 0.3f), m, new Vector3(x, s * 0.25f, z), new Vector3(s * 1.2f, s * 0.8f, s), Quaternion.Euler(0, R() * 360, 0), world);
                bushes++;
            }

            // ---- valley far below: river, trees ----
            ClayKit.Obj("ValleyFloor", ClayKit.RoundedBox(new Vector3(150f, 2f, 130f), 0.8f, 2, 0f, 0), mValley, new Vector3(L / 2, -29f, 0), Vector3.one, null, world);
            ClayKit.Obj("RiverBed", ClayKit.RoundedBox(new Vector3(7.4f, 0.3f, 130f), 0.2f, 2, 0f, 0), mStreamBed, new Vector3(L / 2, -28.0f, 0), Vector3.one, Quaternion.Euler(0, 8f, 0), world);
            ClayKit.Obj("River", ClayKit.WaterSheet(2), mRiver, new Vector3(L / 2, -27.75f, 0), new Vector3(7f, 3f, 130f), Quaternion.Euler(0, 8f, 0), world).AddComponent<ClayClimb.WaterFlow>();
            for (int i = 0; i < 26; i++)
            {
                float x = -24f + R() * (L + 48f), z = -45f + R() * 90f;
                if (Mathf.Abs(x - L / 2) < 5f) continue;
                var bp = new Vector3(x, -28f, z);
                if (i % 3 == 0) Pine(bp, 4f + R() * 3f, mPine, mTrunk, world);
                else Maple(bp, 4f + R() * 3f, leafMats, mTrunk, world, 100 + i, R);
            }
            // far floating islands in the haze
            for (int i = 0; i < 5; i++)
            {
                var c = new Vector3(-28f + i * 22f, -12f + (i % 3) * 6f, 62f + (i % 2) * 18f);
                ClayKit.Obj("FarIsland", ClayKit.RoundedBox(new Vector3(16f, 18f, 14f), 3f, 4, 0.8f, 10 + i), mFar, c, Vector3.one, null, world);
                ClayKit.Obj("FarIslandTop", ClayKit.RoundedBox(new Vector3(16.4f, 1.6f, 14.4f), 0.7f, 4, 0.1f, 20 + i), mFarTop, c + Vector3.up * 9f, Vector3.one, null, world);
            }

            // ---- bridge ----
            var bridgeGo = new GameObject("RopeBridge");
            var bridge = bridgeGo.AddComponent<RopeBridge>();
            bridge.length = L;
            int n = Mathf.RoundToInt(L / bridge.spacing) + 1;
            bridge.planks = new Transform[n];
            bridge.states = new RopeBridge.PlankState[n];
            bridge.known = new bool[n];
            bridge.rottenKnownMaterial = mRottenKnown;
            int[] rotten = { 18, 22, 23, 27, 52 };
            int[] missing = { 34, 39, 40, 45, 46 };
            foreach (var i in rotten) bridge.states[i] = RopeBridge.PlankState.Rotten;
            foreach (var i in missing) bridge.states[i] = RopeBridge.PlankState.Missing;
            for (int i = 0; i < n; i++)
            {
                if (bridge.states[i] == RopeBridge.PlankState.Missing) continue;
                var mesh = ClayKit.RoundedBox(new Vector3(0.40f, 0.08f, bridge.width), 0.035f, 3, 0f, 0);
                var mat = bridge.states[i] == RopeBridge.PlankState.Rotten ? mRotten : (i % 3 == 0 ? mPlank2 : mPlank);
                var p = ClayKit.Obj("Plank_" + i, mesh, mat, Vector3.zero, new Vector3(1f, 1f, 0.95f + 0.1f * R()), null, bridgeGo.transform);
                bridge.planks[i] = p.transform;
            }
            bridge.leftRail = Line("RailL", bridgeGo.transform, mRope, 0.075f);
            bridge.rightRail = Line("RailR", bridgeGo.transform, mRope, 0.075f);
            bridge.leftDeckRope = Line("DeckRopeL", bridgeGo.transform, mRope, 0.065f);
            bridge.rightDeckRope = Line("DeckRopeR", bridgeGo.transform, mRope, 0.065f);
            bridge.hangers = new LineRenderer[40];
            for (int i = 0; i < bridge.hangers.Length; i++) bridge.hangers[i] = Line("Hanger" + i, bridgeGo.transform, mRope, 0.035f);
            foreach (float px in new[] { -0.25f, L + 0.25f })
                foreach (int side in new[] { 1, -1 })
                {
                    var pos = new Vector3(px, 0.75f, side * bridge.width * 0.6f);
                    ClayKit.Obj("Post", ClayKit.RoundedBox(new Vector3(0.24f, 1.6f, 0.24f), 0.08f, 3, 0.01f, 5), mWood, pos, Vector3.one, null, world);
                    ClayKit.Obj("PostKnob", lump(7, 0.1f), mWood, pos + Vector3.up * 0.85f, Vector3.one * 0.3f, null, world);
                }
            bridge.Apply();

            // ---- climber (placeholder clay figure until the Meshy model) ----
            var climberGo = new GameObject("Climber");
            var climber = climberGo.AddComponent<Climber>();
            climber.bridge = bridge;
            var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroDir + "/hero_walk.glb");
            if (heroPrefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                model.name = "HeroModel";
                model.transform.SetParent(climberGo.transform, false);
                model.transform.localRotation = Quaternion.Euler(0, 90f, 0); // model faces +Z, climber faces +X
                var anim = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                anim.runtimeAnimatorController = HeroController();
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                climber.anim = anim;
                climber.model = model.transform;
                Transform F(string n) => FindDeep(model.transform, n);
                climber.armL = F("LeftArm"); climber.foreArmL = F("LeftForeArm"); climber.handBoneL = F("LeftHand");
                climber.armR = F("RightArm"); climber.foreArmR = F("RightForeArm"); climber.handBoneR = F("RightHand");
                foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.name = "Body";
                body.transform.SetParent(climberGo.transform, false);
                body.GetComponent<Renderer>().sharedMaterial = mHero;
                climber.body = body.transform;
                var head = ClayKit.Obj("Head", lump(8, 0.05f), mSkin, Vector3.zero, Vector3.one * 0.5f, null, climberGo.transform);
                head.transform.localPosition = new Vector3(0, 1.85f, 0);
                var hair = ClayKit.Obj("Hair", lump(9, 0.35f), mHair, Vector3.zero, new Vector3(0.56f, 0.3f, 0.56f), null, climberGo.transform);
                hair.transform.localPosition = new Vector3(-0.03f, 2.02f, 0);
                var pack = ClayKit.Obj("Backpack", ClayKit.RoundedBox(new Vector3(0.28f, 0.55f, 0.45f), 0.1f, 3, 0f, 0), mPack, Vector3.zero, Vector3.one, null, climberGo.transform);
                pack.transform.localPosition = new Vector3(-0.32f, 1.1f, 0);
            }
            climber.handL = ClayKit.Obj("HandL", lump(10, 0.05f), mSkin, Vector3.zero, Vector3.one * 0.16f).transform;
            climber.handR = ClayKit.Obj("HandR", lump(11, 0.05f), mSkin, Vector3.zero, Vector3.one * 0.16f).transform;

            var windGo = new GameObject("Wind");
            var wind = windGo.AddComponent<WindGusts>();
            wind.climber = climber;
            climber.wind = wind;
            var hud = windGo.AddComponent<BridgeHud>();
            hud.climber = climber; hud.wind = wind;
            climber.ApplyVisual();

            // ---- post processing ----
            var volGo = new GameObject("PostFX");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = ClayKit.PostProfile();

            // ---- camera ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.93f, 0.82f, 0.62f);
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None; // MSAA 4x from the pipeline asset keeps the hero crisp
            cam.allowMSAA = true;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<FollowCamera>();
            follow.target = climberGo.transform;
            follow.climber = climber;
            follow.volume = vol;
            follow.Snap(0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ClayClimb] Scene built: " + ScenePath);
        }

        const string HeroDir = "Assets/Game/Characters/Hero";

        static Transform FindDeep(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var r = FindDeep(c, n); if (r != null) return r; }
            return null;
        }

        /// <summary>Copies each Meshy clip as a looping .anim and wires idle/walk/run states.</summary>
        static UnityEditor.Animations.AnimatorController HeroController()
        {
            string cpath = HeroDir + "/HeroController.controller";
            AssetDatabase.DeleteAsset(cpath);
            var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(cpath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var n in new[] { "idle", "walk", "run" })
            {
                AnimationClip src = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{HeroDir}/hero_{n}.glb")) if (o is AnimationClip c) src = c;
                if (src == null) continue;
                string apath = $"{HeroDir}/hero_{n}.anim";
                AssetDatabase.DeleteAsset(apath);
                var clip = Object.Instantiate(src);
                clip.name = "hero_" + n;
                var st = AnimationUtility.GetAnimationClipSettings(clip);
                st.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, st);
                AssetDatabase.CreateAsset(clip, apath);
                var state = sm.AddState(n);
                state.motion = clip;
                if (n == "idle")
                {
                    // "stand": the idle clip frozen on its first frame, so the hero stays still instead of fidgeting
                    var stand = sm.AddState("stand");
                    stand.motion = clip;
                    stand.speed = 0f;
                    sm.defaultState = stand;
                }
            }
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        public static string shotClip = "walk";
        public static void PoseForShot(Climber c, float animTime)
        {
            if (c.model == null) return;
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HeroDir}/hero_{shotClip}.anim");
            if (clip != null) clip.SampleAnimation(c.model.gameObject, animTime);
            c.model.localPosition = Vector3.zero;
            c.ApplyVisual();
            c.PoseArms();
        }

        static void Maple(Vector3 basePos, float h, Material[] leaf, Material trunk, Transform parent, int seed, System.Func<float> R)
        {
            // round, full crown: petal clumps spread over a dome, each tipped outward so the leaves drip down the sides
            var root = new GameObject("Maple").transform; root.SetParent(parent); root.position = basePos;
            var m = leaf[seed % 3];
            ClayKit.Obj("Trunk", ClayKit.RoundedBox(new Vector3(h * 0.1f, h * 0.55f, h * 0.1f), h * 0.04f, 3, 0.01f, 0), trunk, basePos + Vector3.up * h * 0.27f, Vector3.one, null, root);
            float cr = h * 0.42f;
            var c = basePos + Vector3.up * h * 0.72f;
            ClayKit.Obj("Core", ClayKit.Lump(0.12f, seed % 6), m, c + Vector3.down * cr * 0.1f, new Vector3(cr * 1.25f, cr * 1.05f, cr * 1.25f), null, root);
            const int K = 9;
            float spin = R() * 6.28f;
            for (int i = 0; i < K; i++)
            {
                // points on the upper 3/4 of a sphere (golden spiral)
                float yN = 1f - (i + 0.5f) / K * 1.45f;
                float rr = Mathf.Sqrt(Mathf.Max(0f, 1f - yN * yN));
                float a = spin + i * 2.39996f;
                var n = new Vector3(Mathf.Cos(a) * rr, yN, Mathf.Sin(a) * rr);
                var up = Vector3.Slerp(Vector3.up, n, 0.8f).normalized;
                var rot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, R() * 360f, 0);
                float size = cr * (i == 0 ? 1.1f : 1.0f + R() * 0.15f);
                ClayKit.Obj("Tier", ClayKit.MapleTier(10 + i % 3, (seed * 7 + i) % 10), m, c + n * cr * 0.7f - up * size * 0.1f,
                    new Vector3(size * 0.95f, size * 0.55f, size * 0.95f), rot, root);
                ClayKit.Obj("Tier", ClayKit.MapleTier(8 + i % 2, (seed * 7 + i + 5) % 10), m, c + n * cr * 0.7f + up * size * 0.08f,
                    new Vector3(size * 0.6f, size * 0.4f, size * 0.6f), rot * Quaternion.Euler(0, 20f, 0), root);
            }
        }

        static void Cabin(Vector3 p, Material wood, Material dark, Material glow, Transform parent)
        {
            var root = new GameObject("Cabin").transform; root.SetParent(parent); root.position = p;
            // stacked log walls
            for (int i = 0; i < 6; i++)
            {
                float y = 0.14f + i * 0.26f;
                ClayKit.Obj("LogF", ClayKit.RoundedBox(new Vector3(2.6f, 0.26f, 0.26f), 0.12f, 3, 0.01f, 70 + i), i % 2 == 0 ? wood : dark, p + new Vector3(0, y, -1.0f), Vector3.one, null, root);
                ClayKit.Obj("LogB", ClayKit.RoundedBox(new Vector3(2.6f, 0.26f, 0.26f), 0.12f, 3, 0.01f, 80 + i), i % 2 == 0 ? wood : dark, p + new Vector3(0, y, 1.0f), Vector3.one, null, root);
                ClayKit.Obj("LogL", ClayKit.RoundedBox(new Vector3(0.26f, 0.26f, 2.2f), 0.12f, 3, 0.01f, 90 + i), i % 2 == 1 ? wood : dark, p + new Vector3(-1.2f, y + 0.13f, 0), Vector3.one, null, root);
                ClayKit.Obj("LogR", ClayKit.RoundedBox(new Vector3(0.26f, 0.26f, 2.2f), 0.12f, 3, 0.01f, 95 + i), i % 2 == 1 ? wood : dark, p + new Vector3(1.2f, y + 0.13f, 0), Vector3.one, null, root);
            }
            // glowing windows and door on the front (camera) side
            ClayKit.Obj("WindowL", ClayKit.RoundedBox(new Vector3(0.42f, 0.42f, 0.08f), 0.05f, 3, 0f, 0), glow, p + new Vector3(-0.65f, 0.95f, -1.14f), Vector3.one, null, root);
            ClayKit.Obj("WindowR", ClayKit.RoundedBox(new Vector3(0.42f, 0.42f, 0.08f), 0.05f, 3, 0f, 0), glow, p + new Vector3(0.65f, 0.95f, -1.14f), Vector3.one, null, root);
            ClayKit.Obj("Door", ClayKit.RoundedBox(new Vector3(0.5f, 0.95f, 0.08f), 0.06f, 3, 0f, 0), dark, p + new Vector3(0f, 0.48f, -1.14f), Vector3.one, null, root);
            // pitched roof: two slabs
            ClayKit.Obj("RoofF", ClayKit.RoundedBox(new Vector3(3.0f, 0.16f, 1.6f), 0.07f, 3, 0.02f, 100), dark, p + new Vector3(0, 1.95f, -0.62f), Vector3.one, Quaternion.Euler(-32f, 0, 0), root);
            ClayKit.Obj("RoofB", ClayKit.RoundedBox(new Vector3(3.0f, 0.16f, 1.6f), 0.07f, 3, 0.02f, 101), dark, p + new Vector3(0, 1.95f, 0.62f), Vector3.one, Quaternion.Euler(32f, 0, 0), root);
            ClayKit.Obj("Chimney", ClayKit.RoundedBox(new Vector3(0.22f, 0.95f, 0.22f), 0.05f, 3, 0.02f, 102), dark, p + new Vector3(0.95f, 2.3f, 0.3f), Vector3.one, null, root);
            // lattice bars over the glowing windows
            foreach (float wx in new[] { -0.65f, 0.65f })
            {
                ClayKit.Obj("BarV", ClayKit.RoundedBox(new Vector3(0.05f, 0.46f, 0.05f), 0.02f, 2, 0f, 0), dark, p + new Vector3(wx, 0.95f, -1.19f), Vector3.one, null, root);
                ClayKit.Obj("BarH", ClayKit.RoundedBox(new Vector3(0.46f, 0.05f, 0.05f), 0.02f, 2, 0f, 0), dark, p + new Vector3(wx, 0.95f, -1.19f), Vector3.one, null, root);
                ClayKit.Obj("Frame", ClayKit.RoundedBox(new Vector3(0.54f, 0.07f, 0.07f), 0.02f, 2, 0f, 0), dark, p + new Vector3(wx, 1.19f, -1.17f), Vector3.one, null, root);
                ClayKit.Obj("Frame", ClayKit.RoundedBox(new Vector3(0.54f, 0.07f, 0.07f), 0.02f, 2, 0f, 0), dark, p + new Vector3(wx, 0.71f, -1.17f), Vector3.one, null, root);
            }
            var l = new GameObject("CabinLight").AddComponent<Light>();
            l.transform.SetParent(root); l.transform.position = p + new Vector3(0, 0.95f, -1.5f);
            l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.4f); l.range = 3f; l.intensity = 1.0f; l.shadows = LightShadows.None;
        }

        static void Pine(Vector3 basePos, float h, Material leaf, Material trunk, Transform parent)
        {
            var root = new GameObject("Pine").transform; root.SetParent(parent); root.position = basePos;
            ClayKit.Obj("Trunk", ClayKit.RoundedBox(new Vector3(h * 0.1f, h * 0.3f, h * 0.1f), h * 0.03f, 3, 0f, 0), trunk, basePos + Vector3.up * h * 0.15f, Vector3.one, null, root);
            for (int t = 0; t < 4; t++)
            {
                float w = h * (0.62f - t * 0.12f);
                ClayKit.Obj("Tier", ClayKit.Cone(), leaf, basePos + Vector3.up * h * (0.2f + t * 0.19f), new Vector3(w, h * 0.36f, w), null, root);
            }
        }

        static void MossRock(Vector3 basePos, float s, Material rock, Material moss, Transform parent, int seed)
        {
            // smooth rounded boulder with a thick moss cap draped over the top like icing
            var root = new GameObject("MossRock").transform; root.SetParent(parent); root.position = basePos;
            var rot = Quaternion.Euler(0, seed * 37f, 0);
            var scale = new Vector3(s * 1.2f, s * 0.9f, s * 1.05f);
            var c = basePos + Vector3.up * s * 0.36f;
            ClayKit.Obj("Rock", ClayKit.Lump(0.05f, 200 + seed % 6), rock, c, scale, rot, root);
            ClayKit.Obj("Moss", ClayKit.MossCap(seed % 8), moss, c, scale, rot * Quaternion.Euler(0, seed * 13f, 0), root);
        }

        static void Lantern(Vector3 p, Material stone, Material glow, Transform parent)
        {
            var root = new GameObject("Lantern").transform; root.SetParent(parent); root.position = p;
            ClayKit.Obj("Base", ClayKit.RoundedBox(new Vector3(0.34f, 0.5f, 0.34f), 0.08f, 3, 0f, 0), stone, p + Vector3.up * 0.25f, Vector3.one, null, root);
            ClayKit.Obj("Lamp", ClayKit.RoundedBox(new Vector3(0.3f, 0.28f, 0.3f), 0.06f, 3, 0f, 0), glow, p + Vector3.up * 0.64f, Vector3.one, null, root);
            ClayKit.Obj("Roof", ClayKit.RoundedBox(new Vector3(0.5f, 0.12f, 0.5f), 0.05f, 3, 0f, 0), stone, p + Vector3.up * 0.84f, Vector3.one, null, root);
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(root); l.transform.position = p + Vector3.up * 0.64f;
            l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.4f); l.range = 2.5f; l.intensity = 0.9f; l.shadows = LightShadows.None;
        }

        static void Signpost(Vector3 p, Material wood, Transform parent)
        {
            var root = new GameObject("Signpost").transform; root.SetParent(parent); root.position = p;
            ClayKit.Obj("Pole", ClayKit.RoundedBox(new Vector3(0.14f, 1.6f, 0.14f), 0.05f, 3, 0f, 0), wood, p + Vector3.up * 0.8f, Vector3.one, null, root);
            ClayKit.Obj("Board", ClayKit.RoundedBox(new Vector3(0.9f, 0.26f, 0.08f), 0.06f, 3, 0f, 0), wood, p + new Vector3(0.25f, 1.35f, 0), Vector3.one, Quaternion.Euler(0, 0, 4), root);
            ClayKit.Obj("Board", ClayKit.RoundedBox(new Vector3(0.8f, 0.24f, 0.08f), 0.06f, 3, 0f, 0), wood, p + new Vector3(-0.2f, 1.0f, 0), Vector3.one, Quaternion.Euler(0, 0, -5), root);
        }

        [MenuItem("ClayClimb/2. Capture screenshots")]
        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);
            Shot("bridge_01_start", c => { c.x = -1.5f; });
            Shot("bridge_02_mid_wind", c => { c.x = 9f; c.bridge.swayZ = 0.7f; c.balance = 0.55f; });
            Shot("bridge_03_hold_crouch", c => { c.x = 14f; c.crouch = true; c.bridge.swayZ = -0.5f; c.balance = -0.3f; ForceHold(c); });
            Shot("bridge_04_gaps", c => { c.x = 17f; });
            Shot("bridge_05_overview", c => { c.x = 15f; }, new Vector3(-14f, 14f, -26f));
            Shot("clay_06_bridgehead_iso", c => { c.x = -2.5f; }, new Vector3(-7f, 7.5f, -9f));
            Shot("clay_07_follow_low", c => { c.x = 3f; }, new Vector3(-5f, 3.2f, -6.5f));
            Shot("hero_08_close", c => { c.x = 1.5f; }, new Vector3(-2.2f, 2.4f, -3.6f));
            shotClip = "idle";
            Shot("hero_10_stand", c => { c.x = -3f; }, new Vector3(-1.6f, 1.8f, -3.2f));
            shotClip = "walk";
            Shot("hero_09_hold_rails", c => { c.x = 6f; c.crouch = false; ForceHold(c); c.balance = 0.35f; }, new Vector3(-3f, 2.8f, -4.5f));
            Debug.Log("[ClayClimb] Screenshots saved to " + OutDir);
        }

        static void ForceHold(Climber c)
        {
            // HoldL/HoldR are set by Step; run one tiny step with both hands pressed
            c.useKeyboard = false;
            var b = c.balance; var cr = c.crouch;
            c.Step(0.001f, new ClimbInput { left = true, right = true, down = true });
            c.balance = b; c.crouch = cr;
        }

        static void Shot(string name, System.Action<Climber> setup, Vector3? camOffset = null)
        {
            EditorSceneManager.OpenScene(ScenePath);
            var c = Object.FindFirstObjectByType<Climber>();
            setup(c);
            c.bridge.loadX = c.x; c.bridge.loadAmount = 1f;
            c.bridge.Apply();
            c.ApplyVisual();
            PoseForShot(c, shotClip == "idle" ? 0f : 0.3f);
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            if (camOffset.HasValue) follow.offset = camOffset.Value;
            follow.Snap(0f);
            var cam = follow.GetComponent<Camera>();
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render(); // warm-up: the first frame after loading can miss lighting/grading
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
        }

        [MenuItem("ClayClimb/3. Run auto test")]
        public static void AutoTest()
        {
            Directory.CreateDirectory(OutDir);
            var sb = new StringBuilder();
            sb.AppendLine(Run("careful (tap planks, hold rails in wind, jump hazards)", Careful));
            sb.AppendLine(Run("reckless (just walk right)", (c, w, s) => new ClimbInput { move = 1 }));
            sb.AppendLine(Run("no hands in wind (crouch only)", (c, w, s) =>
            {
                var i = Careful(c, w, s); i.left = i.right = false; return i;
            }));
            File.WriteAllText(Path.Combine(OutDir, "autotest.txt"), sb.ToString());
            Debug.Log("[ClayClimb] AUTOTEST\n" + sb);
        }

        class Memo { public int tapped = -1; public bool tapNow; }

        static ClimbInput Careful(Climber c, WindGusts w, Memo m)
        {
            var i = new ClimbInput();
            var b = c.bridge;
            if (c.state == Climber.State.Hang) { i.left = i.right = true; i.up = true; return i; }
            if (c.state != Climber.State.Walk) return i;
            bool windy = w != null && (w.Warning || Mathf.Abs(w.Force) > 0.5f);
            if (windy && b.OnBridge(c.x))
            {
                i.left = i.right = true; i.down = true;
                return i;
            }
            if (Mathf.Abs(c.balance) > 0.3f) { i.left = i.right = true; return i; }
            int cur = b.PlankIndexAt(c.x);
            int next = cur + 1;
            if (c.x < -0.3f || next >= b.Count) { i.move = 1; return i; }
            var st = b.states[next];
            if (st != RopeBridge.PlankState.Missing && st != RopeBridge.PlankState.Broken && !b.known[next])
            {
                if (m.tapped != next) { m.tapped = next; i.upDown = true; return i; }
            }
            bool bad = st == RopeBridge.PlankState.Missing || st == RopeBridge.PlankState.Broken || (st == RopeBridge.PlankState.Rotten && b.known[next]);
            if (bad)
            {
                float stopX = next * b.spacing - 0.4f;
                if (c.x < stopX) { i.move = 0.5f; return i; }
                i.jumpDown = true; i.move = 1; return i;
            }
            i.move = 1;
            return i;
        }

        static string Run(string label, System.Func<Climber, WindGusts, Memo, ClimbInput> policy)
        {
            EditorSceneManager.OpenScene(ScenePath);
            var c = Object.FindFirstObjectByType<Climber>();
            var w = Object.FindFirstObjectByType<WindGusts>();
            c.useKeyboard = false;
            Random.InitState(11);
            var m = new Memo();
            const float dt = 1f / 60f;
            float maxBal = 0f, minGrip = 1f;
            int heartsLost = 0, lastHearts = c.hearts;
            var log = new StringBuilder();
            string lastMsg = ""; float prevT = 0f;
            for (int f = 0; f < 60 * 150 && !c.finished; f++)
            {
                w.Step(dt);
                c.Step(dt, policy(c, w, m));
                maxBal = Mathf.Max(maxBal, Mathf.Abs(c.balance));
                minGrip = Mathf.Min(minGrip, Mathf.Min(c.gripL, c.gripR));
                if (c.hearts < lastHearts) heartsLost++;
                lastHearts = c.hearts;
                if (c.messageT > prevT + 0.001f || c.message != lastMsg) { lastMsg = c.message; log.AppendLine($"    {c.playTime,6:0.0}s x={c.x,5:0.0} {c.message}"); }
                prevT = c.messageT;
            }
            return $"[{label}] finished={c.finished} time={c.playTime:0.0}s falls={c.falls} heartsLost={heartsLost} maxBalance={maxBal:0.00} minGrip={minGrip:0.00} x={c.x:0.0}\n{log}";
        }

        /// <summary>Plays the "careful" crossing and renders it frame by frame (30 fps) for a preview video.</summary>
        public static void RecordVideo()
        {
            string dir = "D:/Unity/video_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ScenePath);
            var c = Object.FindFirstObjectByType<Climber>();
            var w = Object.FindFirstObjectByType<WindGusts>();
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            var cam = follow.GetComponent<Camera>();
            var walk = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HeroDir}/hero_walk.anim");
            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HeroDir}/hero_idle.anim");
            var waters = Object.FindObjectsByType<WaterFlow>(FindObjectsSortMode.None);
            c.useKeyboard = false; c.x = -4.5f;
            Random.InitState(11);
            var m = new Memo();
            const float dt = 1f / 60f; const int W = 1280, H = 720;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            float walkT = 0f, t = 0f; int frame = 0, endHold = 0;
            follow.Snap(0f);
            for (int f = 0; f < 60 * 60 && endHold < 90; f++)
            {
                var inp = f < 45 ? new ClimbInput() : Careful(c, w, m); // stand still for a moment first
                w.Step(dt); c.Step(dt, inp); t += dt;
                if (c.finished) endHold++;
                bool moving = c.state == Climber.State.Walk && Mathf.Abs(inp.move) > 0.01f;
                if (moving) walkT += dt * Mathf.Lerp(0.6f, 1.1f, Mathf.Abs(inp.move)) * (c.crouch ? 0.6f : 1f);
                if (f % 2 != 0) continue;
                c.bridge.Apply();
                if (c.model != null)
                {
                    if (moving && walk != null) walk.SampleAnimation(c.model.gameObject, walkT % walk.length);
                    else if (idle != null) idle.SampleAnimation(c.model.gameObject, 0f);
                    c.model.localPosition = Vector3.zero;
                }
                c.ApplyVisual(); c.PoseArms();
                foreach (var wf in waters) { var mat = wf.GetComponent<Renderer>().sharedMaterial; mat.SetTextureOffset("_BaseMap", wf.speed * t); }
                follow.Snap(dt * 2);
                cam.Render();
                if (frame == 0) cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                File.WriteAllBytes($"{dir}/f_{frame:00000}.jpg", tex.EncodeToJPG(92));
                frame++;
            }
            foreach (var wf in waters) wf.GetComponent<Renderer>().sharedMaterial.SetTextureOffset("_BaseMap", Vector2.zero);
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Debug.Log($"[ClayClimb] VIDEO frames={frame} finished={c.finished} time={c.playTime:0.0}");
        }

        public static void CheckMeshes()
        {
            var seen = new System.Collections.Generic.HashSet<Mesh>();
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var m = mf.sharedMesh; if (m == null || !seen.Add(m)) continue;
                var v = m.vertices; var nn = m.normals; var t = m.triangles; int bad = 0;
                for (int i = 0; i < t.Length; i += 3)
                {
                    var fn = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    if (fn.sqrMagnitude < 1e-12f) continue;
                    if (Vector3.Dot(fn, nn[t[i]] + nn[t[i + 1]] + nn[t[i + 2]]) < 0) bad++;
                }
                if (bad > 0) Debug.Log($"[ClayClimb] MESHCHECK {m.name} on {mf.name}: {bad} inverted triangles of {t.Length / 3}");
            }
        }

        public static void BuildAll()
        {
            BuildScene();
            CheckMeshes();
            AutoTest();
            Capture();
            EditorSceneManager.OpenScene(ScenePath);
        }

        // ---------- helpers ----------
        static Material Mat(string name, Color c)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Prim(PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(t);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.position = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }
        static GameObject Box(string n, Vector3 p, Vector3 s, Material m) => Prim(PrimitiveType.Cube, n, p, s, m);
        static GameObject Blob(string n, Vector3 p, Vector3 s, Material m) => Prim(PrimitiveType.Sphere, n, p, s, m);
        static GameObject Cyl(string n, Vector3 p, Vector3 s, Material m) => Prim(PrimitiveType.Cylinder, n, p, s, m);

        static void Tree(Vector3 basePos, float h, Material leaf, Material trunk)
        {
            var root = new GameObject("Tree");
            root.transform.position = basePos;
            var t = Cyl("Trunk", basePos + Vector3.up * h * 0.3f, new Vector3(h * 0.12f, h * 0.3f, h * 0.12f), trunk);
            t.transform.SetParent(root.transform, true);
            var c = Blob("Crown", basePos + Vector3.up * h * 0.8f, new Vector3(h * 0.7f, h * 0.8f, h * 0.7f), leaf);
            c.transform.SetParent(root.transform, true);
        }

        static LineRenderer Line(string name, Transform parent, Material m, float width)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            var lr = g.AddComponent<LineRenderer>();
            lr.sharedMaterial = m;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = ShadowCastingMode.On;
            return lr;
        }
    }
}
