using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// The start diorama, laid out to match the reference image:
    /// one square island seen corner-on (quarter view), two ground levels split by a diagonal stream
    /// that falls off the front-right cliff, a short arched rope bridge over the stream,
    /// cabin + stall + merchant on the high side, hero and signpost on the low side.
    /// </summary>
    public static partial class BridgeSceneBuilder
    {
        const string DioramaPath = "Assets/Scenes/Diorama_Start.unity";
        static string DioramaOut => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../art/unity-diorama-2026-12-04"));

        // ---- layout numbers (world metres; camera looks along +X+Z, so the (-,-) corner is the front) ----
        const float HALF = 5.0f;      // island is 10 x 10 (about 7 hero heights corner to corner, like the reference)
        const float HIGH = 1.7f;      // height of the back plateau above the front ground
        const float CHAN = 1.0f;      // half width of the stream channel
        static readonly Vector2 StreamA = new Vector2(-HALF, 2.25f);   // stream enters on the front-left edge
        static readonly Vector2 StreamB = new Vector2(3.1f, -HALF);   // and falls off the front-right edge
        static Vector2 StreamDir => (StreamB - StreamA).normalized;
        static Vector2 StreamNrm { get { var d = StreamDir; return new Vector2(-d.y, d.x); } } // points to the high side
        static float Side(Vector2 p) => Vector2.Dot(p - StreamA, StreamNrm);
        static readonly Vector2 WalkDir = new Vector2(0.97f, 0.24f).normalized;                   // bridge / path direction
        static Vector2 BridgeMid => StreamA + StreamDir * 5.2f;
        const float BridgeLen = 4.3f;
        static Vector2 P0 => BridgeMid - WalkDir * BridgeLen * 0.5f;
        static Vector2 P1 => BridgeMid + WalkDir * BridgeLen * 0.5f;
        static Vector3 V3(Vector2 p, float y) => new Vector3(p.x, y, p.y);
        static float GroundAt(Vector2 p) => Side(p) > 0 ? HIGH : 0f;

        [MenuItem("ClayClimb/5. Build start diorama")]
        public static void BuildDiorama()
        {
            Directory.CreateDirectory(MatDir);
            ClayKit.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rnd = new System.Random(7);
            float R() => (float)rnd.NextDouble();

            var mGround = ClayKit.Mat("Ground", new Color(0.88f, 0.60f, 0.33f));
            var mDirt1 = ClayKit.Mat("Dirt1", new Color(0.66f, 0.40f, 0.22f));
            var mDirt2 = ClayKit.Mat("Dirt2", new Color(0.50f, 0.30f, 0.18f));
            var mDirt3 = ClayKit.Mat("Dirt3", new Color(0.40f, 0.24f, 0.15f));
            var mStone = ClayKit.Mat("Stone", new Color(0.66f, 0.66f, 0.68f), 0.22f);
            var mRock = ClayKit.Mat("Rock", new Color(0.62f, 0.61f, 0.60f), 0.3f, 0.35f);
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f);
            var mGrass = ClayKit.Mat("Grass", new Color(0.42f, 0.60f, 0.22f));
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
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f));
            var mRed = ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f);
            var mOrange = ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f);
            var mYellow = ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f);
            var mPine = ClayKit.Mat("PineDark", new Color(0.16f, 0.42f, 0.22f), 0.38f, 0.4f);
            var mLamp = ClayKit.Mat("LanternGlow", new Color(1f, 0.85f, 0.55f), 0.4f, 0f, new Color(2.6f, 1.6f, 0.6f));
            var mBubble = ClayKit.Mat("Bubble", new Color(1f, 0.82f, 0.25f), 0.45f, 0.2f, new Color(0.35f, 0.26f, 0.05f));
            var mBang = ClayKit.Mat("Bang", new Color(0.78f, 0.22f, 0.10f), 0.4f, 0.2f);
            var mAcorn = ClayKit.Mat("Acorn", new Color(0.78f, 0.55f, 0.26f), 0.45f, 0.3f);
            var mAcornCap = ClayKit.Mat("AcornCap", new Color(0.45f, 0.29f, 0.16f), 0.3f, 0.6f);
            var mCloth = ClayKit.Mat("StallCloth", new Color(0.36f, 0.24f, 0.16f), 0.3f);
            var mPan = ClayKit.Mat("Pan", new Color(0.16f, 0.15f, 0.15f), 0.5f, 0.2f);
            var leafMats = new[] { mRed, mOrange, mRed }; // reds and oranges, like the reference
            Mesh lump(int s, float l = 0.18f) => ClayKit.Lump(l, s);

            // ---- light: warm, soft ----
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.91f, 0.78f);
            sun.intensity = 1.75f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(46f, 112f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.88f, 0.84f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.68f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.34f, 0.27f);
            RenderSettings.fog = false;

            var world = new GameObject("World").transform;
            Vector2 d = StreamDir, nrm = StreamNrm;
            float aC = Vector2.Dot(StreamA, nrm);

            // ---- base: thick square slab with dirt strata ----
            ClayKit.Obj("Strata1", ClayKit.RoundedBox(new Vector3(HALF * 2, 0.9f, HALF * 2), 0.3f, 5, 0.05f, 1), mDirt1, new Vector3(0, -1.05f, 0), Vector3.one, null, world);
            ClayKit.Obj("Strata2", ClayKit.RoundedBox(new Vector3(HALF * 2 + 0.12f, 1.0f, HALF * 2 + 0.12f), 0.35f, 5, 0.07f, 2), mDirt2, new Vector3(0, -1.9f, 0), Vector3.one, null, world);
            ClayKit.Obj("Strata3", ClayKit.RoundedBox(new Vector3(HALF * 2 - 0.1f, 1.2f, HALF * 2 - 0.1f), 0.45f, 5, 0.09f, 3), mDirt3, new Vector3(0, -2.9f, 0), Vector3.one, null, world);

            // ---- two ground levels, cut along the diagonal stream ----
            var square = new List<Vector2> { new Vector2(-HALF, -HALF), new Vector2(HALF, -HALF), new Vector2(HALF, HALF), new Vector2(-HALF, HALF) };
            var lowPoly = ClayKit.Clip(square, nrm, aC - CHAN);
            var highPoly = ClayKit.Clip(square, -nrm, -(aC + CHAN));
            var waterPoly = ClayKit.Clip(ClayKit.Clip(square, nrm, aC + CHAN + 0.15f), -nrm, -(aC - CHAN - 0.15f));
            ClayKit.Obj("LowDirt", ClayKit.Prism("lowdirt", lowPoly, -0.75f, -0.1f, 0.1f, 0.04f, 1), mDirt1, Vector3.zero, Vector3.one, null, world);
            ClayKit.Obj("LowTop", ClayKit.Prism("lowtop", lowPoly, -0.16f, 0f, 0.14f, 0.03f, 2), mGround, Vector3.zero, Vector3.one, null, world);
            ClayKit.Obj("HighRock", ClayKit.Prism("highrock", highPoly, -0.75f, HIGH * 0.55f, 0.12f, 0.07f, 3), mDirt2, Vector3.zero, Vector3.one, null, world);
            ClayKit.Obj("HighDirt", ClayKit.Prism("highdirt", highPoly, HIGH * 0.5f, HIGH - 0.1f, 0.1f, 0.05f, 4), mDirt1, Vector3.zero, Vector3.one, null, world);
            ClayKit.Obj("HighTop", ClayKit.Prism("hightop", highPoly, HIGH - 0.18f, HIGH, 0.16f, 0.03f, 5), mGround, Vector3.zero, Vector3.one, null, world);
            ClayKit.Obj("StreamBed", ClayKit.Prism("streambed", waterPoly, -0.75f, -0.5f, 0.05f, 0f, 6), mStreamBed, Vector3.zero, Vector3.one, null, world);
            ClayKit.Obj("Stream", ClayKit.Prism("streamwater", waterPoly, -0.5f, -0.26f, 0.04f, 0f, 7), mRiver, Vector3.zero, Vector3.one, null, world).AddComponent<WaterFlow>();

            // waterfall off the front-right cliff + foam
            {
                var fall = ClayKit.Obj("Waterfall", ClayKit.WaterSheet(3), ClayKit.WaterMat("WaterfallMat", new Color(0.30f, 0.72f, 0.84f, 0.95f)), new Vector3(StreamB.x + 0.25f, -2.0f, -HALF - 0.12f), new Vector3(CHAN * 2.3f, 1f, 3.5f), Quaternion.Euler(-90f, 0, 0), world);
                fall.AddComponent<WaterFlow>().speed = new Vector2(0f, 0.5f);
                for (int i = 0; i < 9; i++)
                    ClayKit.Obj("Foam", lump(410 + i % 5, 0.3f), mFoam, new Vector3(StreamB.x - 1.1f + i * 0.33f, -0.3f - (i % 3) * 0.12f, -HALF - 0.08f), new Vector3(0.36f, 0.22f, 0.26f), null, world);
                for (int i = 0; i < 7; i++)
                    ClayKit.Obj("FoamLow", lump(415 + i % 5, 0.3f), mFoam, new Vector3(StreamB.x - 0.9f + i * 0.36f, -3.5f + (i % 2) * 0.1f, -HALF - 0.25f), new Vector3(0.5f, 0.3f, 0.4f), null, world);
            }
            // glints and bank foam along the stream
            var glints = new GameObject("Glints").transform; glints.SetParent(world);
            glints.gameObject.AddComponent<Twinkle>();
            float sLen = (StreamB - StreamA).magnitude;
            var sRot = Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0);
            for (int i = 0; i < 70; i++)
            {
                Vector2 q = StreamA + d * (0.3f + R() * (sLen - 0.6f)) + nrm * (R() - 0.5f) * CHAN * 1.6f;
                ClayKit.Obj("Glint", lump(400 + i % 4, 0.1f), mGlint, V3(q, -0.245f), new Vector3(0.035f, 0.01f, 0.03f) * (0.6f + R()), sRot * Quaternion.Euler(0, R() * 90f, 0), glints);
            }
            for (int i = 0; i < 40; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Vector2 q = StreamA + d * (0.2f + (i / 2) * (sLen - 0.4f) / 20f + R() * 0.2f) + nrm * side * (CHAN - 0.08f);
                ClayKit.Obj("Foam", lump(410 + i % 5, 0.3f), mFoam, V3(q, -0.25f), new Vector3(0.14f, 0.04f, 0.4f), sRot, world);
            }

            // ---- keep-out bookkeeping for random props ----
            var taken = new List<Vector3>(); // x, z, radius
            bool Free(Vector2 p, float r)
            {
                if (Mathf.Abs(p.x) > HALF - 0.35f - r * 0.3f || Mathf.Abs(p.y) > HALF - 0.35f - r * 0.3f) return false;
                if (Mathf.Abs(Side(p)) < CHAN + 0.3f + r * 0.5f) return false;
                foreach (var t in taken) if ((new Vector2(t.x, t.y) - p).sqrMagnitude < (t.z + r) * (t.z + r)) return false;
                return true;
            }
            void Take(Vector2 p, float r) => taken.Add(new Vector3(p.x, p.y, r));
            // tall things must not stand between the camera and the things the player has to see
            var subjects = new List<Vector2>();
            bool Hides(Vector2 p, float r)
            {
                foreach (var q in subjects)
                {
                    float depth = (q.x + q.y) - (p.x + p.y);          // > 0: p is nearer the camera
                    float lateral = Mathf.Abs((p.x - p.y) - (q.x - q.y)) * 0.7071f;
                    if (depth > 0.3f && depth < 9f && lateral < r + 0.9f) return true;
                }
                return false;
            }
            for (float s = -1.8f; s <= BridgeLen + 2.8f; s += 0.6f) { Take(P0 + WalkDir * s, 1.0f); subjects.Add(P0 + WalkDir * s); }

            // ---- arched rope bridge over the stream (low front ground -> high back ground) ----
            var bridgeGo = new GameObject("RopeBridge");
            var bridge = bridgeGo.AddComponent<RopeBridge>();
            {
                Vector3 a = V3(P0, 0.03f), b = V3(P1, HIGH + 0.03f);
                Vector3 right = (b - a).normalized;
                Vector3 up = (Vector3.up - Vector3.Dot(Vector3.up, right) * right).normalized;
                bridgeGo.transform.position = a;
                bridgeGo.transform.rotation = Quaternion.LookRotation(Vector3.Cross(right, up), up);
                bridge.length = (b - a).magnitude;
                bridge.sag = -0.28f; // arch up instead of sagging
                bridge.width = 1.3f;
                bridge.railHeight = 0.85f;
                int n = Mathf.RoundToInt(bridge.length / bridge.spacing) + 1;
                bridge.planks = new Transform[n];
                bridge.states = new RopeBridge.PlankState[n];
                bridge.known = new bool[n];
                bridge.rottenKnownMaterial = mRottenKnown;
                bridge.states[5] = RopeBridge.PlankState.Rotten; // one soft plank to teach "tap first"
                for (int i = 0; i < n; i++)
                {
                    var mesh = ClayKit.RoundedBox(new Vector3(0.40f, 0.08f, bridge.width), 0.035f, 3, 0f, 0);
                    var mat = bridge.states[i] == RopeBridge.PlankState.Rotten ? mRotten : (i % 3 == 0 ? mPlank2 : mPlank);
                    bridge.planks[i] = ClayKit.Obj("Plank_" + i, mesh, mat, Vector3.zero, new Vector3(1f, 1f, 0.95f + 0.1f * R()), null, bridgeGo.transform).transform;
                }
                bridge.leftRail = Line("RailL", bridgeGo.transform, mRope, 0.07f);
                bridge.rightRail = Line("RailR", bridgeGo.transform, mRope, 0.07f);
                bridge.leftDeckRope = Line("DeckRopeL", bridgeGo.transform, mRope, 0.06f);
                bridge.rightDeckRope = Line("DeckRopeR", bridgeGo.transform, mRope, 0.06f);
                bridge.hangers = new LineRenderer[12];
                for (int i = 0; i < bridge.hangers.Length; i++) bridge.hangers[i] = Line("Hanger" + i, bridgeGo.transform, mRope, 0.035f);
                Vector2 sideDir = new Vector2(-WalkDir.y, WalkDir.x);
                foreach (var end in new[] { (P0 - WalkDir * 0.2f, 0f), (P1 + WalkDir * 0.2f, HIGH) })
                    foreach (int sgn in new[] { 1, -1 })
                    {
                        var pos = V3(end.Item1 + sideDir * sgn * bridge.width * 0.6f, end.Item2 + 0.6f);
                        ClayKit.Obj("Post", ClayKit.RoundedBox(new Vector3(0.22f, 1.3f, 0.22f), 0.08f, 3, 0.01f, 5), mWood, pos, Vector3.one, null, world);
                        ClayKit.Obj("PostKnob", lump(7, 0.1f), mWood, pos + Vector3.up * 0.7f, Vector3.one * 0.28f, null, world);
                    }
                bridge.Apply();
            }

            // ---- stone path: front patio -> bridge -> merchant, and a branch to the cabin door ----
            var walkRot = Quaternion.Euler(0, -Mathf.Atan2(WalkDir.y, WalkDir.x) * Mathf.Rad2Deg, 0);
            Vector2 walkSide = new Vector2(-WalkDir.y, WalkDir.x);
            void Tile(Vector2 p, float y, Quaternion rot)
            {
                var sz = new Vector3(0.42f + R() * 0.08f, 0.12f, 0.46f + R() * 0.1f);
                ClayKit.Obj("Tile", ClayKit.RoundedBox(sz, 0.06f, 3, 0f, 0), mStone, V3(p, y + 0.02f), Vector3.one, rot * Quaternion.Euler(0, (R() - 0.5f) * 12f, 0), world);
            }
            for (float s = -1.75f; s < -0.3f; s += 0.52f) for (int k = -1; k <= 1; k++) Tile(P0 + WalkDir * s + walkSide * k * 0.52f, 0f, walkRot);
            for (float s = BridgeLen + 0.35f; s < BridgeLen + 2.6f; s += 0.52f) for (int k = -1; k <= 1; k++) Tile(P0 + WalkDir * s + walkSide * k * 0.52f, HIGH, walkRot);
            // patio on the front ground, toward the front corner
            for (float x = -3.6f; x <= 1.7f; x += 0.54f)
                for (float z = -4.6f; z <= -2.6f; z += 0.54f)
                {
                    var p = new Vector2(x + R() * 0.05f, z + R() * 0.05f);
                    if (Side(p) > -CHAN - 0.55f || R() < 0.08f) continue;
                    if (Vector2.Dot(p - P0, walkSide) > -0.9f && Vector2.Dot(p - P0, WalkDir) < 0.2f && Vector2.Dot(p - P0, walkSide) < 0.9f) continue; // the walk strip already has tiles
                    Tile(p, 0f, Quaternion.identity);
                }
            Take(new Vector2(-1.2f, -3.8f), 1.9f); Take(new Vector2(-3.0f, -3.4f), 1.0f); Take(new Vector2(0.6f, -4.2f), 1.0f);

            // ---- cabin on the plateau (centre-left), door toward the viewer ----
            Vector2 cabinAt = new Vector2(0.3f, 2.8f), front = new Vector2(-0.7071f, -0.7071f), frontRight = new Vector2(0.7071f, -0.7071f);
            {
                Cabin(V3(cabinAt, HIGH), mWood, mTrunk, mLamp, world);
                var cabin = world.Find("Cabin");
                cabin.rotation = Quaternion.Euler(0, 45f, 0);
                cabin.localScale = Vector3.one * 1.1f;
                Take(cabinAt, 2.0f); subjects.Add(cabinAt + front * 1.6f); subjects.Add(cabinAt + front * 1.6f + frontRight * 0.9f); subjects.Add(cabinAt + front * 1.6f - frontRight * 0.9f);
                Vector2 door = cabinAt + front * 1.6f;
                for (float t = 0.15f; t < 0.95f; t += 0.17f) for (int k = 0; k <= 1; k++)
                    Tile(Vector2.Lerp(door, P1 + WalkDir * 1.6f, t) + frontRight * (k - 0.5f) * 0.5f, HIGH, Quaternion.Euler(0, 45f, 0));
                Take(Vector2.Lerp(door, P1 + WalkDir * 1.6f, 0.3f), 0.8f); Take(Vector2.Lerp(door, P1 + WalkDir * 1.6f, 0.65f), 0.8f);
                // stone lanterns: two flanking the cabin front, one before the bridge
                foreach (int sgn in new[] { 1, -1 })
                {
                    Vector2 lp = door + frontRight * sgn * 1.35f + front * 0.15f;
                    Lantern(V3(lp, HIGH), mStone, mLamp, world); Take(lp, 0.45f);
                }
                Vector2 l3 = P0 - WalkDir * 0.45f - walkSide * 1.2f;
                Lantern(V3(l3, 0f), mStone, mLamp, world); Take(l3, 0.45f);
            }

            // ---- stall + merchant with a "!" bubble, right of the cabin ----
            Vector2 npcAt = P1 + WalkDir * 2.6f + walkSide * 1.2f;
            Vector2 stallAt = npcAt - front * 1.1f + frontRight * 0.2f;
            {
                var stall = new GameObject("Stall").transform; stall.SetParent(world); stall.position = V3(stallAt, HIGH);
                Vector3 sp = stall.position;
                foreach (float px in new[] { -0.8f, 0.8f }) foreach (float pz in new[] { -0.4f, 0.4f })
                    ClayKit.Obj("Post", ClayKit.RoundedBox(new Vector3(0.11f, 1.75f, 0.11f), 0.04f, 3, 0.01f, 60), mWood, sp + new Vector3(px, 0.87f, pz), Vector3.one, null, stall);
                ClayKit.Obj("Counter", ClayKit.RoundedBox(new Vector3(1.9f, 0.12f, 1.0f), 0.05f, 3, 0.02f, 61), mWood, sp + new Vector3(0, 0.82f, 0), Vector3.one, null, stall);
                ClayKit.Obj("Apron", ClayKit.RoundedBox(new Vector3(1.8f, 0.5f, 0.06f), 0.03f, 3, 0.02f, 62), mCloth, sp + new Vector3(0, 0.55f, -0.48f), Vector3.one, null, stall);
                ClayKit.Obj("Roof", ClayKit.RoundedBox(new Vector3(2.2f, 0.1f, 1.35f), 0.05f, 3, 0.02f, 63), mTrunk, sp + new Vector3(0, 1.78f, -0.05f), Vector3.one, Quaternion.Euler(-12f, 0, 0), stall);
                ClayKit.Obj("Griddle", ClayKit.RoundedBox(new Vector3(0.8f, 0.07f, 0.55f), 0.03f, 3, 0f, 0), mPan, sp + new Vector3(-0.35f, 0.92f, 0), Vector3.one, null, stall);
                for (int i = 0; i < 5; i++)
                    ClayKit.Obj("Pancake", lump(70 + i, 0.08f), i % 2 == 0 ? mAcorn : mYellow, sp + new Vector3(-0.6f + (i % 3) * 0.25f, 0.98f, -0.12f + (i / 3) * 0.26f), new Vector3(0.2f, 0.05f, 0.2f), null, stall);
                for (int i = 0; i < 3; i++)
                    ClayKit.Obj("Jar", lump(80 + i, 0.05f), i == 1 ? mRed : mOrange, sp + new Vector3(0.35f + i * 0.22f, 1.0f, 0.1f), new Vector3(0.18f, 0.24f, 0.18f), null, stall);
                stall.rotation = Quaternion.Euler(0, 45f, 0);
                Take(stallAt, 1.3f); Take(npcAt, 0.7f); subjects.Add(npcAt); subjects.Add(stallAt);

                var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Characters/Sunja/sunja_idle.glb");
                float npcTop = 1.9f;
                if (npcPrefab != null)
                {
                    var npc = (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab);
                    PrefabUtility.UnpackPrefabInstance(npc, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                    npc.name = "Merchant";
                    npc.transform.SetParent(world);
                    npc.transform.position = V3(npcAt, HIGH);
                    npc.transform.rotation = Quaternion.Euler(0, 225f, 0); // face the viewer
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Game/Characters/Sunja/sunja_idle.glb"))
                        if (o is AnimationClip clip) { clip.SampleAnimation(npc, 0f); break; }
                    npc.transform.position = V3(npcAt, HIGH); npc.transform.rotation = Quaternion.Euler(0, 225f, 0);
                    var an = npc.GetComponent<Animator>(); if (an != null) Object.DestroyImmediate(an);
                    var bounds = new Bounds(npc.transform.position, Vector3.zero);
                    foreach (var r in npc.GetComponentsInChildren<Renderer>()) { bounds.Encapsulate(r.bounds); r.shadowCastingMode = ShadowCastingMode.On; }
                    npcTop = bounds.max.y - HIGH;
                }
                // yellow round speech bubble with "!" above her head, turned to the camera
                var bub = new GameObject("Bubble").transform; bub.SetParent(world);
                bub.position = V3(npcAt, HIGH + npcTop + 0.62f) + new Vector3(0.25f, 0, -0.25f);
                Vector3 bp = bub.position;
                ClayKit.Obj("Disc", lump(3, 0.03f), mBubble, bp, new Vector3(0.78f, 0.78f, 0.2f), null, bub);
                ClayKit.Obj("Tail", lump(4, 0.05f), mBubble, bp + new Vector3(-0.2f, -0.4f, 0), new Vector3(0.22f, 0.22f, 0.12f), null, bub);
                ClayKit.Obj("BangBar", ClayKit.RoundedBox(new Vector3(0.11f, 0.3f, 0.08f), 0.04f, 3, 0f, 0), mBang, bp + new Vector3(0, 0.07f, -0.1f), Vector3.one, null, bub);
                ClayKit.Obj("BangDot", lump(5, 0.03f), mBang, bp + new Vector3(0, -0.2f, -0.1f), Vector3.one * 0.12f, null, bub);
                bub.rotation = Quaternion.Euler(18f, 45f, 0);
            }

            // ---- two big mossy boulders on the stream bank right of the bridge, with an acorn on top ----
            {
                Vector2 r1 = StreamA + d * 8.2f + nrm * (CHAN + 0.95f), r2 = StreamA + d * 9.6f + nrm * (CHAN + 0.9f);
                MossRock(V3(r1, HIGH), 1.4f, mRock, mMoss, world, 90); Take(r1, 1.0f); subjects.Add(r1);
                MossRock(V3(r2, HIGH), 1.1f, mRock, mMoss, world, 93); Take(r2, 0.8f);
                Vector3 ap = V3(r1, HIGH + 1.4f * 0.83f + 0.16f);
                ClayKit.Obj("Acorn", lump(21, 0.04f), mAcorn, ap, new Vector3(0.42f, 0.46f, 0.42f), Quaternion.Euler(8f, 0, 12f), world);
                ClayKit.Obj("AcornCap", ClayKit.MossCap(3), mAcornCap, ap + Vector3.up * 0.03f, new Vector3(0.48f, 0.44f, 0.48f), Quaternion.Euler(8f, 0, 12f), world);
                ClayKit.Obj("AcornStem", ClayKit.RoundedBox(new Vector3(0.05f, 0.12f, 0.05f), 0.02f, 2, 0f, 0), mAcornCap, ap + new Vector3(-0.04f, 0.27f, 0.02f), Vector3.one, Quaternion.Euler(8f, 0, 12f), world);
                // rocks in and beside the water
                for (int i = 0; i < 9; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    Vector2 q = StreamA + d * (0.8f + i * 1.15f) + nrm * side * (CHAN - 0.15f - R() * 0.25f);
                    if ((q - BridgeMid).magnitude < 1.5f || Mathf.Abs(q.x) > HALF - 0.4f || Mathf.Abs(q.y) > HALF - 0.4f) continue;
                    MossRock(V3(q, -0.5f), 0.45f + R() * 0.35f, mRock, mMoss, world, 130 + i);
                }
            }

            // ---- signpost on the front ground, left ----
            {
                Vector2 sp = new Vector2(-4.35f, -0.45f);
                Signpost(V3(sp, 0f), mWood, world);
                world.Find("Signpost").rotation = Quaternion.Euler(0, 45f, 0);
                Take(sp, 0.6f);
            }

            // ---- trees: dark pines behind and left of the cabin, round maples around; then rocks, bushes, leaves ----
            Vector2[] pines = { new Vector2(2.3f, 4.4f), new Vector2(3.6f, 3.7f), new Vector2(-1.5f, 4.4f), new Vector2(-2.9f, 4.2f), new Vector2(-4.2f, 4.4f), new Vector2(-3.3f, 3.0f), new Vector2(4.5f, 4.4f), new Vector2(0.5f, 4.75f) };
            int seedN = 0;
            foreach (var p in pines) { float h = 2.6f + R() * 1.0f; Pine(V3(p, GroundAt(p)), h, mPine, mTrunk, world); Take(p, h * 0.24f); }
            Vector2[] maples = { new Vector2(4.4f, -2.3f), new Vector2(4.55f, -0.7f), new Vector2(-4.3f, 3.3f), new Vector2(2.6f, 3.2f), new Vector2(4.5f, 2.9f) };
            foreach (var p in maples)
            {
                if (Mathf.Abs(Side(p)) < CHAN + 0.7f) continue;
                float h = 2.4f + R() * 0.8f; Maple(V3(p, GroundAt(p)), h, leafMats, mTrunk, world, seedN++, R); Take(p, h * 0.3f);
            }
            int placed = 0;
            for (int tries = 0; tries < 4000 && placed < 5; tries++)
            {
                var p = new Vector2((R() - 0.5f) * HALF * 2, (R() - 0.5f) * HALF * 2);
                float h = 1.9f + R() * 1.0f, r = h * 0.3f;
                if (Side(p) < 0 || !Free(p, r) || Hides(p, r)) continue; // trees only on the plateau, never in front of the action
                Take(p, r);
                if (p.x + p.y > 4f && placed % 2 == 0) Pine(V3(p, GroundAt(p)), h + 0.4f, mPine, mTrunk, world);
                else Maple(V3(p, GroundAt(p)), h, leafMats, mTrunk, world, seedN++, R);
                placed++;
            }
            for (int tries = 0, n = 0; tries < 3000 && n < 12; tries++)
            {
                var p = new Vector2((R() - 0.5f) * HALF * 2, (R() - 0.5f) * HALF * 2);
                float s = 0.4f + R() * 0.6f;
                if (!Free(p, s * 0.6f)) continue;
                Take(p, s * 0.6f); MossRock(V3(p, GroundAt(p)), s, mRock, mMoss, world, 150 + n); n++;
            }
            for (int tries = 0, n = 0; tries < 4000 && n < 36; tries++)
            {
                var p = new Vector2((R() - 0.5f) * HALF * 2, (R() - 0.5f) * HALF * 2);
                float s = 0.28f + R() * 0.3f;
                if (!Free(p, s * 0.4f)) continue;
                Take(p, s * 0.4f);
                var m = n % 5 == 0 ? mOrange : (n % 2 == 0 ? mGrass : mMoss);
                ClayKit.Obj("Bush", lump(n % 8, 0.3f), m, V3(p, GroundAt(p) + s * 0.25f), new Vector3(s * 1.2f, s * 0.8f, s), Quaternion.Euler(0, R() * 360, 0), world);
                n++;
            }
            for (int i = 0; i < 110; i++)
            {
                var p = new Vector2((R() - 0.5f) * (HALF * 2 - 0.6f), (R() - 0.5f) * (HALF * 2 - 0.6f));
                if (Mathf.Abs(Side(p)) < CHAN + 0.25f) continue;
                ClayKit.Obj("Leaf", lump(50 + i % 5, 0.2f), i % 3 == 0 ? mYellow : (i % 3 == 1 ? mRed : mOrange), V3(p, GroundAt(p) + 0.03f), new Vector3(0.16f, 0.03f, 0.12f), Quaternion.Euler(0, R() * 360, 0), world);
            }

            // ---- hero on the front ground ----
            var climberGo = new GameObject("Climber");
            var climber = climberGo.AddComponent<Climber>();
            climber.bridge = bridge;
            climber.flatEnds = true; climber.startY = 0f; climber.endY = HIGH;
            climber.minX = -1.4f; climber.maxX = bridge.length + 2.4f;
            climber.x = -1.2f; climber.checkpoint = -1.2f;
            var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeroDir + "/hero_walk.glb");
            if (heroPrefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                model.name = "HeroModel";
                model.transform.SetParent(climberGo.transform, false);
                model.transform.localRotation = Quaternion.Euler(0, 90f, 0);
                var anim = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                anim.runtimeAnimatorController = HeroController();
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                climber.anim = anim; climber.model = model.transform;
                Transform F(string nm) => FindDeep(model.transform, nm);
                climber.armL = F("LeftArm"); climber.foreArmL = F("LeftForeArm"); climber.handBoneL = F("LeftHand");
                climber.armR = F("RightArm"); climber.foreArmR = F("RightForeArm"); climber.handBoneR = F("RightHand");
                foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            }
            var mSkin = ClayKit.Mat("Skin", new Color(0.98f, 0.80f, 0.66f), 0.35f, 0.3f);
            climber.handL = ClayKit.Obj("HandL", lump(10, 0.05f), mSkin, Vector3.zero, Vector3.one * 0.16f).transform;
            climber.handR = ClayKit.Obj("HandR", lump(11, 0.05f), mSkin, Vector3.zero, Vector3.one * 0.16f).transform;
            var hudGo = new GameObject("Hud");
            var hud = hudGo.AddComponent<BridgeHud>();
            hud.climber = climber; hud.showHearts = false;
            climber.ApplyVisual();

            // ---- post processing (no depth of field: the whole diorama stays sharp) ----
            var volGo = new GameObject("PostFX");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = ClayKit.PostProfile("ClayPostDiorama", false);

            // ---- camera: quarter view, low FOV, whole island in frame with a margin ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 1f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.96f, 0.89f, 0.74f);
            cam.allowMSAA = true;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();
            camGo.transform.rotation = Quaternion.Euler(33f, 45f, 0f);
            camGo.transform.position = new Vector3(0, 0.1f, 0) - camGo.transform.forward * 28f;
            camGo.AddComponent<DioramaCamera>().climber = climber;

            // ---- UI: five red hearts, top left ----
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

            EditorSceneManager.SaveScene(scene, DioramaPath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(DioramaPath, true), new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ClayClimb] Diorama built: " + DioramaPath);
        }

        static void DioramaShot(string name, System.Action<Climber> setup, int w = 1920, int h = 1080)
        {
            EditorSceneManager.OpenScene(DioramaPath);
            var c = Object.FindFirstObjectByType<Climber>();
            setup(c);
            c.bridge.loadX = c.x; c.bridge.loadAmount = c.bridge.OnBridge(c.x) ? 1f : 0f;
            c.bridge.Apply();
            c.ApplyVisual();
            PoseForShot(c, shotClip == "idle" ? 0f : 0.3f);
            var cam = Camera.main;
            Canvas.ForceUpdateCanvases();
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(DioramaOut, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt);
        }

        [MenuItem("ClayClimb/6. Capture start diorama")]
        public static void CaptureDiorama()
        {
            Directory.CreateDirectory(DioramaOut);
            shotClip = "idle";
            DioramaShot("diorama_01_start", c => { c.x = -1.2f; });
            shotClip = "walk";
            DioramaShot("diorama_02_on_bridge", c => { c.x = 2.0f; });
            DioramaShot("diorama_03_arrived", c => { c.x = c.bridge.length + 2.2f; });
            Debug.Log("[ClayClimb] Diorama screenshots saved to " + DioramaOut);
        }

        public static void TestDiorama()
        {
            EditorSceneManager.OpenScene(DioramaPath);
            var c = Object.FindFirstObjectByType<Climber>();
            c.useKeyboard = false;
            var m = new Memo();
            const float dt = 1f / 60f;
            for (int f = 0; f < 60 * 60 && !c.finished; f++) c.Step(dt, Careful(c, null, m));
            string res = $"[diorama careful] finished={c.finished} time={c.playTime:0.0}s falls={c.falls} hearts={c.hearts} x={c.x:0.0}";
            Directory.CreateDirectory(DioramaOut);
            File.WriteAllText(Path.Combine(DioramaOut, "autotest.txt"), res);
            Debug.Log("[ClayClimb] " + res);
        }

        public static void BuildDioramaAll()
        {
            BuildDiorama();
            TestDiorama();
            CaptureDiorama();
        }
    }
}
