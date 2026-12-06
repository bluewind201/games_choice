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

            // ---- light & atmosphere: warm daylight, soft shadows, cream backdrop, no fog ----
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.91f, 0.78f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sun.transform.rotation = Quaternion.Euler(46f, 112f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.76f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.56f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.26f, 0.22f);
            RenderSettings.fog = false;
            RenderSettings.skybox = CreamSky();

            // Play space (unchanged): two 9 x 11 m islands joined by the 30 m bridge.
            const float L = 30f;
            const float HIGH = 2.6f;                         // the arrival island (cabin) is a hill above the start island
            float LX = Mathf.Sqrt(L * L - HIGH * HIGH);      // where the 30 m bridge lands, measured along the ground
            float GY(float x) => x > LX * 0.5f ? HIGH : 0f;
            var world = new GameObject("World").transform;
            const float IW = 9f, ID = 11f; // island top width (x) and depth (z)

            var mTop = ClayKit.Mat("GroundOcher", new Color(0.88f, 0.655f, 0.29f), 0.24f);
            var mStrataA = ClayKit.Mat("StrataA", new Color(0.56f, 0.34f, 0.19f), 0.24f, 0.9f);
            var mStrataB = ClayKit.Mat("StrataB", new Color(0.44f, 0.26f, 0.15f), 0.24f, 0.9f);
            var mStrataC = ClayKit.Mat("StrataC", new Color(0.35f, 0.20f, 0.12f), 0.24f, 0.9f);
            var mPineDark = ClayKit.Mat("PineDark", new Color(0.16f, 0.42f, 0.22f), 0.3f, 0.4f);
            var mFall = ClayKit.WaterMat("WaterfallMat", new Color(0.30f, 0.72f, 0.84f, 0.95f));
            var strata = new[] { mStrataA, mStrataB, mStrataC };

            // creek on the start island: from the left edge down to the front cliff, where it falls off
            Vector2 sA = new Vector2(-IW, -2.6f), sB = new Vector2(-3.2f, -ID / 2f);
            Vector2 sd = (sB - sA).normalized, sn = new Vector2(-sd.y, sd.x);   // sn points to the path side
            float sc = Vector2.Dot(sA, sn);
            const float CH = 0.62f;                                             // half width of the water
            float CreekDist(float x, float z) => x > 0.5f ? 99f : Mathf.Abs(Vector2.Dot(new Vector2(x, z), sn) - sc);

            var taken = new System.Collections.Generic.List<Vector4>(); // x, z, radius, unused
            bool Free(float x, float z, float r)
            {
                if (CreekDist(x, z) < CH + 0.3f + r * 0.6f) return false;
                foreach (var t in taken) if ((new Vector2(t.x - x, t.y - z)).sqrMagnitude < (t.z + r) * (t.z + r)) return false;
                return true;
            }
            void Take(float x, float z, float r) => taken.Add(new Vector4(x, z, r, 0));
            // tall things must not stand between the quarter-view camera and what the player has to see
            var subjects = new System.Collections.Generic.List<Vector2>();
            bool Hides(float x, float z, float r, float h)
            {
                foreach (var q in subjects)
                {
                    float depth = ((q.x - x) + (q.y - z)) * 0.7071f;            // > 0: (x, z) is nearer the camera
                    float lateral = Mathf.Abs((q.x - x) - (q.y - z)) * 0.7071f;
                    if (depth > 0.3f && lateral < r + 0.7f && h > depth * 0.6f + 0.5f) return true;
                }
                return false;
            }
            // keep the walking path and bridge heads clear
            for (float x = -IW; x <= LX + IW; x += 0.8f) if (x < 0.2f || x > LX - 0.2f) { Take(x, 0, 1.0f); subjects.Add(new Vector2(x, 0)); }
            Take(-0.3f, 0, 1.6f); Take(LX + 0.3f, 0, 1.6f);

            foreach (float cx in new[] { -IW / 2f, LX + IW / 2f })
            {
                bool leftIsl = cx < 0;
                float gy = leftIsl ? 0f : HIGH;
                var isl = new GameObject(leftIsl ? "IslandLeft" : "IslandRight").transform;
                isl.SetParent(world);
                // top: yellow-ochre clay with rounded (bevelled) edges
                if (leftIsl)
                {
                    var rect = new System.Collections.Generic.List<Vector2> { new Vector2(-IW, -ID / 2), new Vector2(0, -ID / 2), new Vector2(0, ID / 2), new Vector2(-IW, ID / 2) };
                    var mainPoly = ClayKit.Clip(rect, -sn, -(sc + CH));
                    var cornerPoly = ClayKit.Clip(rect, sn, sc - CH);
                    var waterPoly = ClayKit.Clip(ClayKit.Clip(rect, sn, sc + CH + 0.15f), -sn, -(sc - CH - 0.15f));
                    ClayKit.Obj("Top", ClayKit.Prism("stage_top_main", mainPoly, -0.5f, 0f, 0.2f, 0.03f, 1), mTop, Vector3.zero, Vector3.one, null, isl);
                    ClayKit.Obj("TopCorner", ClayKit.Prism("stage_top_corner", cornerPoly, -0.5f, 0f, 0.2f, 0.03f, 2), mTop, Vector3.zero, Vector3.one, null, isl);
                    ClayKit.Obj("StreamBed", ClayKit.Prism("stage_streambed", waterPoly, -0.52f, -0.38f, 0.03f, 0f, 3), mStreamBed, Vector3.zero, Vector3.one, null, isl);
                    ClayKit.Obj("Stream", ClayKit.Prism("stage_streamwater", waterPoly, -0.38f, -0.2f, 0.03f, 0f, 4), mRiver, Vector3.zero, Vector3.one, null, isl).AddComponent<ClayClimb.WaterFlow>();
                }
                else ClayKit.Obj("Top", ClayKit.RoundedBox(new Vector3(IW, 0.5f, ID), 0.22f, 6, 0.03f, 1), mTop, new Vector3(cx, gy - 0.25f, 0), Vector3.one, null, isl);
                // thick dark-brown strata: each band sits a little in or out, so the cut face reads as layers
                float[] th = { 0.9f, 1.2f, 1.0f, 1.5f, 1.3f, 1.8f };
                float[] inset = { 0.06f, -0.14f, 0.12f, -0.08f, 0.24f, 0.5f };
                float y = gy - 0.44f;
                for (int i = 0; i < 1; i++)   // only the soil lip under the turf: below it the mountainside takes over (StageKit.Backdrop)
                {
                    ClayKit.Obj("Strata" + i, ClayKit.RoundedBox(new Vector3(IW - inset[i] * 2, th[i] + 0.12f, ID - inset[i] * 2), 0.3f, 5, 0.06f + 0.02f * i, 10 + i + (leftIsl ? 0 : 6)), strata[i % 3],
                        new Vector3(cx, y - th[i] / 2, 0), Vector3.one, null, isl);
                    y -= th[i];
                }

                // stone path tiles from the island back edge to the bridge
                float x0 = leftIsl ? -IW + 0.5f : LX + 0.6f, x1 = leftIsl ? -0.6f : LX + IW - 0.5f;
                for (float x = x0; x < x1; x += 0.52f)
                    for (int k = -1; k <= 1; k++)
                    {
                        if (R() < 0.1f) continue;
                        var sz = new Vector3(0.42f + R() * 0.08f, 0.12f, 0.46f + R() * 0.1f);
                        ClayKit.Obj("Tile", ClayKit.RoundedBox(sz, 0.06f, 3, 0f, 0), mStone,
                            new Vector3(x + R() * 0.08f, gy + 0.02f, k * 0.52f + (R() - 0.5f) * 0.08f), Vector3.one, Quaternion.Euler(0, (R() - 0.5f) * 14f, 0), isl);
                    }
                // stone lanterns along the path (the cabin door gets its own pair)
                for (float x = x0 + 1.2f; x < x1 - 0.6f; x += 2.6f)
                {
                    float z = ((int)(x * 3) % 2 == 0 ? 1 : -1) * 1.15f;
                    if (!leftIsl && z > 0 && Mathf.Abs(x - (LX + 4.6f)) < 2.0f) z = -z;
                    Lantern(new Vector3(x, gy, z), mStone, mLamp, isl); Take(x, z, 0.4f);
                }
                // fallen leaves everywhere
                for (int i = 0; i < 90; i++)
                {
                    var p = new Vector3(cx + (R() - 0.5f) * (IW - 0.6f), gy + 0.03f, (R() - 0.5f) * (ID - 0.6f));
                    if (CreekDist(p.x, p.z) < CH + 0.3f) continue;
                    ClayKit.Obj("Leaf", lump(50 + i % 5, 0.2f), leafMats[i % 3], p, new Vector3(0.16f, 0.03f, 0.12f), Quaternion.Euler(0, R() * 360, 0), isl);
                }
            }

            // ---- creek details: glints, bank foam, waterfall off the front cliff, rocks ----
            {
                float sLen = (sB - sA).magnitude;
                var sRot = Quaternion.Euler(0, Mathf.Atan2(sd.x, sd.y) * Mathf.Rad2Deg, 0);
                Vector3 P(Vector2 q, float yy) => new Vector3(q.x, yy, q.y);
                var glints = new GameObject("Glints").transform; glints.SetParent(world);
                glints.gameObject.AddComponent<ClayClimb.Twinkle>();
                for (int i = 0; i < 60; i++)
                {
                    Vector2 q = sA + sd * (0.3f + R() * (sLen - 0.6f)) + sn * (R() - 0.5f) * CH * 1.6f;
                    ClayKit.Obj("Glint", lump(400 + i % 4, 0.1f), mGlint, P(q, -0.19f), new Vector3(0.035f, 0.01f, 0.03f) * (0.6f + R()), sRot * Quaternion.Euler(0, R() * 90f, 0), glints);
                }
                for (int i = 0; i < 30; i++) // white foam along both banks
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    Vector2 q = sA + sd * (0.2f + (i / 2) * (sLen - 0.4f) / 15f + R() * 0.2f) + sn * side * (CH - 0.06f);
                    ClayKit.Obj("Foam", lump(410 + i % 5, 0.3f), mFoam, P(q, -0.2f), new Vector3(0.14f, 0.05f, 0.42f), sRot, world);
                }
                // waterfall: the water sheet hangs down the front face, foam where it leaves the edge and where it thins out
                float fx = sB.x + 0.35f, fz = -ID / 2f - 0.14f;
                var fall = ClayKit.Obj("Waterfall", ClayKit.WaterSheet(3), mFall, new Vector3(fx, -5.95f, -ID / 2f - 2.11f), new Vector3(CH * 2.5f, 1f, 12f), Quaternion.Euler(-77.2f, 0, 0), world);   // lies on the steep slope below the edge
                fall.AddComponent<ClayClimb.WaterFlow>().speed = new Vector2(0f, 0.5f);
                for (int i = 0; i < 9; i++)
                    ClayKit.Obj("Foam", lump(410 + i % 5, 0.3f), mFoam, new Vector3(fx - 0.85f + i * 0.21f, -0.28f - (i % 3) * 0.12f, fz + 0.04f), new Vector3(0.34f, 0.22f, 0.26f), null, world);
                for (int i = 0; i < 10; i++)
                    ClayKit.Obj("FoamLow", lump(415 + i % 5, 0.3f), mFoam, new Vector3(fx - 1.0f + i * 0.22f, -11.8f + (i % 3) * 0.22f, -ID / 2f - 3.44f), new Vector3(0.55f, 0.4f, 0.45f), null, world);
                // rocks in and beside the water
                for (int i = 0; i < 9; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    Vector2 q = sA + sd * (0.7f + i * 0.66f) + sn * side * (CH - 0.1f - R() * 0.2f);
                    MossRock(P(q, -0.4f), 0.4f + R() * 0.3f, mRock, mMoss, world, 60 + i);
                }
                // two big round moss-topped boulders on the bank, an acorn on the bigger one
                Vector2 r1 = sA + sd * 3.1f + sn * (CH + 1.05f), r2 = sA + sd * 4.5f + sn * (CH + 0.95f);
                MossRock(P(r1, 0f), 1.5f, mRock, mMoss, world, 90); Take(r1.x, r1.y, 1.0f); subjects.Add(r1);
                MossRock(P(r2, 0f), 1.15f, mRock, mMoss, world, 93); Take(r2.x, r2.y, 0.8f);
                Acorn(P(r1, 1.5f * 0.83f + 0.17f), 1.1f, world);
            }

            // ---- arrival hill: log cabin, stall and merchant ----
            {
                var cabinAt = new Vector3(LX + 4.4f, HIGH, 3.4f);
                Cabin(cabinAt, mWood, mTrunk, mLamp, world);
                world.Find("Cabin").localScale = Vector3.one * 1.25f;
                Take(cabinAt.x, cabinAt.z, 2.5f);
                float doorZ = cabinAt.z - 1.14f * 1.25f;
                subjects.Add(new Vector2(cabinAt.x, doorZ)); subjects.Add(new Vector2(cabinAt.x - 1f, doorZ)); subjects.Add(new Vector2(cabinAt.x + 1f, doorZ));
                for (float z = 1.2f; z < doorZ - 0.2f; z += 0.52f) for (int k = 0; k <= 1; k++)
                    ClayKit.Obj("Tile", ClayKit.RoundedBox(new Vector3(0.44f, 0.12f, 0.48f), 0.06f, 3, 0f, 0), mStone, new Vector3(cabinAt.x + (k - 0.5f) * 0.52f, HIGH + 0.02f, z), Vector3.one, Quaternion.Euler(0, (R() - 0.5f) * 12f, 0), world);
                foreach (int sgn in new[] { 1, -1 })
                {
                    Lantern(new Vector3(cabinAt.x + sgn * 1.25f, HIGH, doorZ - 0.45f), mStone, mLamp, world); Take(cabinAt.x + sgn * 1.25f, doorZ - 0.45f, 0.45f);
                }
                var stallAt = new Vector3(LX + 7.6f, HIGH, 2.2f);
                Stall(stallAt, world, 1.1f); Take(stallAt.x, stallAt.z, 1.5f);
                var npcAt = new Vector3(LX + 6.25f, HIGH, 1.75f);
                Merchant(npcAt, 225f, 45f, 18f, world, 1.1f); Take(npcAt.x, npcAt.z, 0.7f);
                subjects.Add(new Vector2(npcAt.x, npcAt.z)); subjects.Add(new Vector2(stallAt.x, stallAt.z));
            }
            Signpost(new Vector3(-2.2f, 0, -1.4f), mWood, world); Take(-2.2f, -1.4f, 0.5f); subjects.Add(new Vector2(-2.2f, -1.4f));
            // big mossy rocks at the bridge heads, like the reference
            MossRock(new Vector3(-1.2f, 0, 2.0f), 1.2f, mRock, mMoss, world, 91); Take(-1.2f, 2.0f, 0.9f);
            MossRock(new Vector3(LX + 1.3f, HIGH, -2.1f), 1.3f, mRock, mMoss, world, 92); Take(LX + 1.3f, -2.1f, 1.0f);
            // rope fences beside the bridge heads
            foreach (float fx in new[] { -1.6f, LX + 1.6f })
                foreach (int side in new[] { 1, -1 })
                    for (int k = 0; k < 3; k++)
                    {
                        float x = fx + (fx < 0 ? -k : k) * 0.7f;
                        ClayKit.Obj("FencePost", ClayKit.RoundedBox(new Vector3(0.18f, 0.7f, 0.18f), 0.07f, 3, 0.01f, 40 + k), mWood, new Vector3(x, GY(x) + 0.35f, side * 1.4f), Vector3.one, null, world);
                    }

            // ---- trees: dark cone pines mixed with round maples, packed so the bigger map does not look bare ----
            int placed = 0;
            for (int tries = 0; tries < 6000 && placed < 58; tries++)
            {
                bool left = placed % 2 == 0;
                float x = left ? -IW + 0.7f + R() * (IW - 1.1f) : LX + 0.4f + R() * (IW - 1.1f);
                float z = (R() - 0.5f) * (ID - 1.3f);
                bool pine = placed % 5 < 2;
                float h = (pine ? 2.6f : 2.1f) + R() * 1.5f, r = h * (pine ? 0.24f : 0.34f);
                if (!Free(x, z, r) || Hides(x, z, r, h)) continue;
                Take(x, z, r);
                if (pine) Pine(new Vector3(x, GY(x), z), h, mPineDark, mTrunk, world);
                else Maple(new Vector3(x, GY(x), z), h, leafMats, mTrunk, world, placed, R);
                placed++;
            }
            for (int tries = 0, rocks = 0; tries < 2500 && rocks < 26; tries++)
            {
                bool left = R() < 0.5f;
                float x = left ? -IW + 0.5f + R() * (IW - 0.8f) : LX + 0.3f + R() * (IW - 0.8f);
                float z = (R() - 0.5f) * (ID - 0.8f);
                float s = 0.4f + R() * 0.7f;
                if (!Free(x, z, s * 0.6f) || Hides(x, z, s * 0.5f, s * 0.85f)) continue;
                Take(x, z, s * 0.6f);
                MossRock(new Vector3(x, GY(x), z), s, mRock, mMoss, world, 120 + rocks);
                rocks++;
            }
            for (int tries = 0, bushes = 0; tries < 4000 && bushes < 80; tries++)
            {
                bool left = R() < 0.5f;
                float x = left ? -IW + 0.4f + R() * (IW - 0.7f) : LX + 0.3f + R() * (IW - 0.7f);
                float z = (R() - 0.5f) * (ID - 0.7f);
                float s = 0.3f + R() * 0.35f;
                if (!Free(x, z, s * 0.4f)) continue;
                Take(x, z, s * 0.4f);
                var m = bushes % 4 == 0 ? leafMats[bushes % 3] : (bushes % 2 == 0 ? mGrass : mMoss);
                ClayKit.Obj("Bush", lump(bushes % 8, 0.3f), m, new Vector3(x, GY(x) + s * 0.25f, z), new Vector3(s * 1.2f, s * 0.8f, s), Quaternion.Euler(0, R() * 360, 0), world);
                bushes++;
            }

            Backdrop(world, -IW, LX + IW, IW, ID, HIGH, leafMats, mPineDark, mTrunk, mRock, mMoss, mGrass, mTop);

            // ---- bridge ----
            var bridgeGo = new GameObject("RopeBridge");
            var bridge = bridgeGo.AddComponent<RopeBridge>();
            bridge.length = L;
            // the bridge climbs from the start island (y 0) to the arrival hill (y HIGH); its own U-shaped sag is unchanged
            bridgeGo.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(HIGH, LX) * Mathf.Rad2Deg);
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
            bridge.leftRail = Line("RailL", bridgeGo.transform, mRope, 0.16f);
            bridge.rightRail = Line("RailR", bridgeGo.transform, mRope, 0.16f);
            bridge.leftDeckRope = Line("DeckRopeL", bridgeGo.transform, mRope, 0.12f);
            bridge.rightDeckRope = Line("DeckRopeR", bridgeGo.transform, mRope, 0.12f);
            bridge.hangers = new LineRenderer[40];
            for (int i = 0; i < bridge.hangers.Length; i++) bridge.hangers[i] = Line("Hanger" + i, bridgeGo.transform, mRope, 0.075f);
            foreach (float px in new[] { -0.25f, LX + 0.25f })
                foreach (int side in new[] { 1, -1 })
                {
                    // chunky rounded posts with a fat knob, like the reference
                    var pos = new Vector3(px, GY(px) + 0.85f, side * bridge.width * 0.62f);
                    ClayKit.Obj("Post", ClayKit.RoundedBox(new Vector3(0.36f, 1.8f, 0.36f), 0.14f, 4, 0.015f, 5), mWood, pos, Vector3.one, null, world);
                    ClayKit.Obj("PostKnob", lump(7, 0.1f), mWood, pos + Vector3.up * 0.98f, Vector3.one * 0.46f, null, world);
                    ClayKit.Obj("PostBand", ClayKit.RoundedBox(new Vector3(0.42f, 0.12f, 0.42f), 0.05f, 3, 0f, 0), mRope, pos + Vector3.up * 0.55f, Vector3.one, null, world);
                }
            bridge.Apply();

            // ---- climber (placeholder clay figure until the Meshy model) ----
            var climberGo = new GameObject("Climber");
            var climber = climberGo.AddComponent<Climber>();
            climber.bridge = bridge;
            if (HeroKit.Spawn(climber) != null) { }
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
            hud.climber = climber; hud.wind = wind; hud.showHearts = false;
            climber.flatEnds = true; climber.startY = 0f; climber.endY = HIGH;
            climber.ApplyVisual();

            // ---- post processing ----
            var volGo = new GameObject("PostFX");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = ClayKit.PostProfile("ClayPostStage", false); // sharp all over, like a product photo of a diorama

            // ---- camera ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            // telephoto quarter view: low FOV from far away flattens the perspective like a miniature photo
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 1f; cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.961f, 0.902f, 0.784f); // #F5E6C8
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
            follow.offset = new Vector3(-11.9f, 10.9f, -11.9f);   // yaw 45, pitch 33, 20 m away
            follow.lookAhead = new Vector3(1.0f, 0.8f, 0.4f);
            follow.Snap(0f);
            HeartsCanvas(cam, climber);

            LodgeTalk();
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

        public static string shotClip = "walk";
        /// <summary>Poses the hero for a still: "idle" = standing, "walk" = whatever fits the climber's state, or an action name.</summary>
        public static void PoseForShot(Climber c, float animTime)
        {
            if (c.model == null) return;
            string a = shotClip == "idle" ? "stand" : shotClip == "walk" ? (c.state == Climber.State.Hang ? "hang" : c.crouch ? "crouch_walk" : "walk") : shotClip;
            c.action = a; c.actionT = animTime;
            HeroKit.Sample(c);
            c.ApplyVisual();
            c.PoseArms();
        }

        static void Maple(Vector3 basePos, float h, Material[] leaf, Material trunk, Transform parent, int seed, System.Func<float> R)
        {
            if (MeshyTree(seed % 2 == 0 ? "bg_tree_maple" : "bg_tree_oak", basePos, h, parent, seed) || MeshyTree("bg_tree_maple", basePos, h, parent, seed)) return;
            // hand-rolled clay maple: a forked trunk and a puffy crown of rolled balls,
            // lighter balls on top where the light lands, darker ones tucked underneath
            var root = new GameObject("Maple").transform; root.SetParent(parent); root.position = basePos;
            var m = leaf[seed % 3];
            var col = m.GetColor("_BaseColor");
            var mLight = ClayKit.Mat(m.name + "Light", Color.Lerp(col, new Color(1f, 0.93f, 0.62f), 0.3f), 0.3f, 0.5f);
            var mDark = ClayKit.Mat(m.name + "Dark", new Color(col.r * 0.74f, col.g * 0.66f, col.b * 0.62f), 0.3f, 0.6f);
            float tw = h * 0.13f;
            ClayKit.Obj("Trunk", ClayKit.RoundedBox(new Vector3(tw, h * 0.5f, tw), tw * 0.45f, 4, 0.02f, seed % 5), trunk, basePos + Vector3.up * h * 0.25f, Vector3.one, null, root);
            ClayKit.Obj("TrunkFoot", ClayKit.Lump(0.15f, seed % 6), trunk, basePos + Vector3.up * h * 0.03f, new Vector3(tw * 1.9f, tw * 0.9f, tw * 1.9f), null, root);
            float spin = R() * 360f;
            foreach (int sgn in new[] { 1, -1 })
                ClayKit.Obj("Branch", ClayKit.RoundedBox(new Vector3(tw * 0.6f, h * 0.26f, tw * 0.6f), tw * 0.25f, 3, 0.02f, 1), trunk,
                    basePos + Vector3.up * h * 0.5f + Quaternion.Euler(0, spin, 0) * new Vector3(sgn * h * 0.07f, 0, 0), Vector3.one, Quaternion.Euler(0, spin, 0) * Quaternion.Euler(0, 0, -sgn * 32f), root);
            float cr = h * 0.36f;                                   // crown radius
            var c = basePos + Vector3.up * h * 0.7f;
            ClayKit.Obj("Crown", ClayKit.Lump(0.16f, seed % 6), m, c, new Vector3(cr * 1.75f, cr * 1.5f, cr * 1.75f), Quaternion.Euler(0, spin, 0), root);
            const int K = 8;
            for (int i = 0; i < K; i++)                             // ring of balls around the middle, drooping a little
            {
                float a = (spin + i * 360f / K + R() * 18f) * Mathf.Deg2Rad;
                float up = (i % 2 == 0 ? -0.22f : 0.12f) + (R() - 0.5f) * 0.15f;
                float d = cr * (0.95f + R() * 0.25f);
                var mat = up < 0 ? (i % 4 == 0 ? mDark : m) : (i % 3 == 0 ? mLight : m);
                ClayKit.Obj("Puff", ClayKit.Lump(0.2f, (seed + i) % 8), mat, c + new Vector3(Mathf.Cos(a) * cr * 0.72f, up * cr, Mathf.Sin(a) * cr * 0.72f),
                    new Vector3(d, d * 0.85f, d), Quaternion.Euler(R() * 40f, R() * 360f, 0), root);
            }
            for (int i = 0; i < 4; i++)                             // top balls
            {
                float a = (spin + 40f + i * 90f) * Mathf.Deg2Rad;
                float d = cr * (0.8f + R() * 0.2f);
                ClayKit.Obj("PuffTop", ClayKit.Lump(0.2f, (seed + i + 3) % 8), i % 2 == 0 ? mLight : m, c + new Vector3(Mathf.Cos(a) * cr * 0.38f, cr * 0.55f, Mathf.Sin(a) * cr * 0.38f),
                    new Vector3(d, d * 0.8f, d), Quaternion.Euler(0, R() * 360f, 0), root);
            }
            ClayKit.Obj("PuffCap", ClayKit.Lump(0.2f, seed % 8), mLight, c + Vector3.up * cr * 0.82f, Vector3.one * cr * 0.7f, null, root);
            // detail: pinched leaf chips over the crown in mixed tones, bark bands, roots, a few dropped leaves
            var accent = leaf[(seed + 1) % 3];
            var tcol = trunk.GetColor("_BaseColor");
            var mBark = ClayKit.Mat(trunk.name + "Bark", new Color(tcol.r * 0.7f, tcol.g * 0.68f, tcol.b * 0.66f), 0.3f, 0.8f);
            const int CH = 22;
            for (int i = 0; i < CH; i++)
            {
                float yN = 0.92f - i * 1.25f / CH;                                  // top down to a little under the middle
                float rr = Mathf.Sqrt(Mathf.Max(0f, 1f - yN * yN)), a = spin * Mathf.Deg2Rad + i * 2.39996f;
                var n = new Vector3(Mathf.Cos(a) * rr, yN, Mathf.Sin(a) * rr);
                float rad = cr * Mathf.Lerp(1.2f, 1.0f, Mathf.Clamp01(yN));
                var mat = i % 5 == 0 ? accent : i % 3 == 0 ? mDark : i % 2 == 0 ? mLight : m;
                float s = cr * (0.26f + R() * 0.1f);
                ClayKit.Obj("LeafChip", ClayKit.Lump(0.3f, (seed + i) % 8), mat, c + new Vector3(n.x * rad, n.y * rad * 0.9f, n.z * rad),
                    new Vector3(s, s * 0.32f, s * 0.8f), Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, R() * 360f, 0), root);
            }
            for (int k = 0; k < 2; k++)
                ClayKit.Obj("TrunkBand", ClayKit.RoundedBox(new Vector3(tw * 1.1f, h * 0.025f, tw * 1.1f), tw * 0.2f, 3, 0f, 0), mBark, basePos + Vector3.up * h * (0.13f + k * 0.17f), Vector3.one, Quaternion.Euler(0, 0, (k == 0 ? 6f : -5f)), root);
            for (int k = 0; k < 3; k++)
            {
                float a = (spin + k * 120f) * Mathf.Deg2Rad;
                ClayKit.Obj("Root", ClayKit.Lump(0.15f, k), trunk, basePos + new Vector3(Mathf.Cos(a) * tw * 0.8f, h * 0.012f, Mathf.Sin(a) * tw * 0.8f), new Vector3(tw * 1.2f, tw * 0.5f, tw * 0.7f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), root);
            }
            for (int k = 0; k < 5; k++)
            {
                float a = R() * 6.283f, d = cr * (0.5f + R() * 0.8f);
                ClayKit.Obj("DroppedLeaf", ClayKit.Lump(0.3f, k), k % 2 == 0 ? m : accent, basePos + new Vector3(Mathf.Cos(a) * d, 0.035f, Mathf.Sin(a) * d), new Vector3(0.2f, 0.035f, 0.15f), Quaternion.Euler(0, R() * 360f, 0), root);
            }
            if (TreeKit.Has("maple"))
            {
                // same random draws as before, so nothing else in the scene moves; the hand-rolled tree gives way to the model
                Object.DestroyImmediate(root.gameObject);
                TreeKit.Spawn("maple", basePos, h * 1.08f, parent, spin, seed % 3);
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

        /// <summary>A finished tree model in place of the hand-built one, once its file is in the inbox.</summary>
        static bool MeshyTree(string asset, Vector3 basePos, float h, Transform parent, int seed)
        {
            var go = Extra(asset, basePos + Vector3.down * 0.05f, h * 1.15f, (seed * 47) % 360, parent);
            if (go == null) return false;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return true;
        }
        static void Pine(Vector3 basePos, float h, Material leaf, Material trunk, Transform parent)
        {
            if (MeshyTree("bg_tree_pine", basePos, h, parent, Mathf.RoundToInt(basePos.x * 13 + basePos.z * 7))) return;
            // clay pine: five skirts, each with a scalloped rim of pinched needle tufts, lighter toward the tips
            if (TreeKit.Has("pine")) { TreeKit.Spawn("pine", basePos, h * 1.12f, parent, Mathf.Abs(basePos.x * 53f + basePos.z * 31f) % 360f); return; }
            var root = new GameObject("Pine").transform; root.SetParent(parent); root.position = basePos;
            var col = leaf.GetColor("_BaseColor");
            var mTip = ClayKit.Mat(leaf.name + "Tip", Color.Lerp(col, new Color(0.62f, 0.78f, 0.34f), 0.42f), 0.3f, 0.4f);
            var mDeep = ClayKit.Mat(leaf.name + "Deep", new Color(col.r * 0.7f, col.g * 0.72f, col.b * 0.75f), 0.3f, 0.5f);
            var tcol = trunk.GetColor("_BaseColor");
            var mBark = ClayKit.Mat(trunk.name + "Bark", new Color(tcol.r * 0.7f, tcol.g * 0.68f, tcol.b * 0.66f), 0.3f, 0.8f);
            int seed = Mathf.Abs(Mathf.RoundToInt(basePos.x * 13f + basePos.z * 7f));
            float tw = h * 0.11f;
            ClayKit.Obj("Trunk", ClayKit.RoundedBox(new Vector3(tw, h * 0.3f, tw), tw * 0.45f, 4, 0.02f, seed % 5), trunk, basePos + Vector3.up * h * 0.15f, Vector3.one, null, root);
            ClayKit.Obj("TrunkBand", ClayKit.RoundedBox(new Vector3(tw * 1.12f, h * 0.03f, tw * 1.12f), tw * 0.2f, 3, 0f, 0), mBark, basePos + Vector3.up * h * 0.1f, Vector3.one, null, root);
            for (int k = 0; k < 3; k++)
            {
                float a = (seed * 37 + k * 120) * Mathf.Deg2Rad;
                ClayKit.Obj("Root", ClayKit.Lump(0.15f, k), trunk, basePos + new Vector3(Mathf.Cos(a) * tw * 0.75f, h * 0.015f, Mathf.Sin(a) * tw * 0.75f), new Vector3(tw * 1.1f, tw * 0.55f, tw * 0.7f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), root);
            }
            const int T = 5;
            for (int t = 0; t < T; t++)
            {
                float w = h * (0.66f - t * 0.115f), y = h * (0.2f + t * 0.155f);
                ClayKit.Obj("Tier", ClayKit.Cone(), t % 2 == 0 ? leaf : mDeep, basePos + Vector3.up * y, new Vector3(w, h * 0.32f, w), Quaternion.Euler(0, t * 37f, 0), root);
                int n = 11 - t * 2;
                for (int k = 0; k < n; k++)
                {
                    float a = (k * 360f / n + t * 19f + seed) * Mathf.Deg2Rad, s = w * (0.2f + ((k + t) % 3) * 0.025f);
                    var p = basePos + new Vector3(Mathf.Cos(a) * w * 0.43f, y + h * 0.012f, Mathf.Sin(a) * w * 0.43f);
                    ClayKit.Obj("Tuft", ClayKit.Lump(0.2f, (k + t) % 8), k % 2 == 0 ? mTip : leaf, p, new Vector3(s * 1.25f, s * 0.7f, s), Quaternion.Euler(0, -a * Mathf.Rad2Deg, -22f), root);
                }
            }
            ClayKit.Obj("Tip", ClayKit.Lump(0.12f, seed % 8), mTip, basePos + Vector3.up * h * 1.11f, new Vector3(h * 0.07f, h * 0.11f, h * 0.07f), null, root);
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
            Shot("stage_13_arrival", c => { c.x = 32.5f; });
            Shot("stage_14_creek", c => { c.x = -5.5f; }, new Vector3(-9f, 11f, -15f));
            Shot("stage_15_whole", c => { c.x = 15f; }, new Vector3(-6f, 30f, -62f));
            Shot("clay_06_bridgehead_iso", c => { c.x = -2.5f; }, new Vector3(-7f, 7.5f, -9f));
            Shot("clay_07_follow_low", c => { c.x = 3f; }, new Vector3(-5f, 3.2f, -6.5f));
            Shot("hero_08_close", c => { c.x = 1.5f; }, new Vector3(-2.2f, 2.4f, -3.6f));
            shotClip = "idle";
            Shot("hero_10_stand", c => { c.x = -3f; }, new Vector3(-1.6f, 1.8f, -3.2f));
            shotClip = "walk";
            Shot("hero_09_hold_rails", c => { c.x = 6f; c.crouch = false; ForceHold(c); c.balance = 0.35f; }, new Vector3(-3f, 2.8f, -4.5f));
            Shot("hero_11_hang", c => { c.x = 17f; ForceHold(c); c.state = Climber.State.Hang; }, new Vector3(-2.6f, 2.0f, -4.2f));
            shotClip = "balance_walk";
            Shot("hero_12_balance_walk", c => { c.x = 4f; c.balance = 0.2f; }, new Vector3(-2.6f, 2.0f, -4.2f));
            shotClip = "walk";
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
            var talk = Object.FindFirstObjectByType<NpcSpot>(); if (talk != null) talk.Pose(0f);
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
        static Memo demoMemo; static Climber demoFor;
        /// <summary>The careful computer player's keys for the bridge (used by the recorded play-through).</summary>
        public static ClimbInput DemoBridgeKeys(Climber c, WindGusts w) { if (demoFor != c) { demoFor = c; demoMemo = new Memo(); } return Careful(c, w, demoMemo); }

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
            var waters = Object.FindObjectsByType<WaterFlow>(FindObjectsSortMode.None);
            c.useKeyboard = false; c.x = -4.5f;
            Random.InitState(11);
            var m = new Memo();
            const float dt = 1f / 60f; const int W = 1280, H = 720;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            float t = 0f; int frame = 0, endHold = 0;
            follow.Snap(0f);
            for (int f = 0; f < 60 * 60 && endHold < 90; f++)
            {
                var inp = f < 45 ? new ClimbInput() : Careful(c, w, m); // stand still for a moment first
                w.Step(dt); c.Step(dt, inp); t += dt;
                if (c.finished) endHold++;
                if (f % 2 != 0) continue;
                c.bridge.Apply();
                HeroKit.Sample(c);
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
