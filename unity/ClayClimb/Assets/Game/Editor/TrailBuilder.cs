using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Builds the side-path scenes between the rock walls: the stair race, the log over the stream, the stepping stones,
    /// and the shelters that stand on their own screen. The rules live in TrailGame; the order of the way in Journey.
    /// </summary>
    public static partial class BridgeSceneBuilder
    {
        public static void BuildTrails()
        {
            foreach (var pl in Journey.Places) if (IsTrail(pl) && !pl.after) BuildTrailScene(pl);
            TrailLook();
        }
        static bool IsTrail(Journey.Place pl) => pl.kind == "stairs" || pl.kind == "log" || pl.kind == "stones" || pl.kind == "shelter";

        /// <summary>A body with the hero's motions on it (all the figures share one skeleton).</summary>
        static Transform SpawnBody(Transform root, CharacterParts heroParts, string glb, string name, out CharacterParts parts)
        {
            parts = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
            if (prefab == null) { Debug.LogError("[ClayClimb] body not found: " + glb); return null; }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            model.name = name; model.transform.SetParent(root, true);
            foreach (var legacy in model.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            foreach (var an in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(an);
            parts = model.AddComponent<CharacterParts>(); parts.characterId = name;
            if (heroParts != null) foreach (var mo in heroParts.motions) parts.motions.Add(new CharacterParts.Motion { action = mo.action, clip = mo.clip, start = mo.start, speed = mo.speed, loop = mo.loop });
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            return model.transform;
        }

        static void BuildTrailScene(Journey.Place pl)
        {
            string scenePath = "Assets/Scenes/" + pl.scene + ".unity";
            Directory.CreateDirectory(MatDir);
            ClayKit.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rnd = new System.Random(pl.scene.GetHashCode() & 0xffff);
            float R() => (float)rnd.NextDouble();
            Mesh lump(int s, float l = 0.18f) => ClayKit.Lump(l, s);

            var mCliff = ClayKit.Mat("CliffRock", new Color(0.58f, 0.48f, 0.40f));
            var mTop = ClayKit.Mat("ClimbTop", new Color(0.88f, 0.655f, 0.29f), 0.28f, 0.7f, null, 6f);
            var mGrass = ClayKit.Mat("Grass", new Color(0.42f, 0.60f, 0.22f));
            var mRock = ClayKit.Mat("Rock", new Color(0.62f, 0.61f, 0.60f), 0.3f, 0.35f);
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f);
            var mRiver = ClayKit.WaterMat("River", new Color(0.12f, 0.60f, 0.74f, 0.86f));
            var mWood = ClayKit.Mat("Wood", new Color(0.52f, 0.32f, 0.18f));
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f));
            var mRed = ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f);
            var mOrange = ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f);
            var mYellow = ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f);
            var mPine = ClayKit.Mat("Pine", new Color(0.26f, 0.55f, 0.27f), 0.38f, 0.4f);
            var mStone = ClayKit.Mat("Stone", new Color(0.66f, 0.66f, 0.68f), 0.22f);
            var mLamp = ClayKit.Mat("LanternGlow", new Color(1f, 0.85f, 0.55f), 0.4f, 0f, new Color(2.6f, 1.6f, 0.6f));
            var mFire = ClayKit.Mat("Campfire", new Color(1f, 0.55f, 0.15f), 0.4f, 0f, new Color(3.2f, 1.3f, 0.3f));
            var leafMats = new[] { mRed, mOrange, mYellow };

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.91f, 0.78f); sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.8f;
            sun.transform.rotation = Quaternion.Euler(40f, 28f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.76f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.56f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.26f, 0.22f);
            MountainHaze(); RenderSettings.skybox = CreamSky();

            var root = new GameObject("Trail"); var world = new GameObject("World").transform;
            var tg = root.AddComponent<TrailGame>(); tg.difficulty = pl.difficulty; tg.title = pl.title ?? "";

            // far hills: the Meshy mountain ring, made with the ground of each kind below (TrailTerrain)
            Extra("bg_cloud_a", new Vector3(-6, 7.5f, 30), 8f, 180, world); Extra("bg_cloud_a", new Vector3(13, 9.5f, 38), 11f, 170, world);

            // pieces shared by the kinds
            GameObject Block(string name, float x1, float x2, float yTop, float z0, float z1, Material m, int seed, float depth = 5f) =>
                ClayKit.Obj(name, ClayKit.RoundedBox(new Vector3(x2 - x1, depth, z1 - z0), 0.2f, 4, 0.03f, seed), m, new Vector3((x1 + x2) / 2, yTop - depth / 2, (z0 + z1) / 2), Vector3.one, null, world);
            void Trees(float x1, float x2, float y, float z0, float z1, int count, int seed)
            {
                for (int i = 0; i < count; i++)
                {
                    var p = new Vector3(Mathf.Lerp(x1, x2, (i + 0.5f) / count) + (R() - 0.5f) * 1.2f, y, Mathf.Lerp(z0, z1, R()));
                    if ((i + seed) % 3 == 0) Pine(p, 2.2f + R() * 1.6f, mPine, mTrunk, world); else Maple(p, 2.0f + R() * 1.4f, leafMats, mTrunk, world, seed * 7 + i, R);
                }
            }
            void Greens(float x1, float x2, float y, float z0, float z1, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    var p = new Vector3(Mathf.Lerp(x1, x2, R()), y, Mathf.Lerp(z0, z1, R()));
                    if (Extra(i % 2 == 0 ? "bg_bush_a" : "bg_grass_tuft", p, i % 2 == 0 ? 0.8f : 0.5f, R() * 360, world) == null)
                        ClayKit.Obj("Bush", lump(40 + i, 0.25f), i % 3 == 0 ? mMoss : mGrass, p + Vector3.up * 0.15f, new Vector3(0.6f + R() * 0.4f, 0.35f, 0.5f), null, world);
                }
            }
            void Rocks(float x1, float x2, float y, float z0, float z1, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float s = 0.3f + R() * 0.5f;
                    ClayKit.Obj("Rock", lump(60 + i, 0.2f), mRock, new Vector3(Mathf.Lerp(x1, x2, R()), y + s * 0.25f, Mathf.Lerp(z0, z1, R())), new Vector3(s * 1.3f, s * 0.8f, s), Quaternion.Euler(0, R() * 360, 0), world);
                }
            }
            void Stream(float x1, float x2)
            {   // the bed, the water and a few stones in it
                Block("StreamBed", x1 - 1, x2 + 1, -1.5f, -9, 16, mCliff, 21, 4f);
                var w = ClayKit.Obj("Water", ClayKit.RoundedBox(new Vector3(x2 - x1 + 1.5f, 0.3f, 25f), 0.02f, 2, 0f, 0), mRiver, new Vector3((x1 + x2) / 2, -0.95f, 3.5f), Vector3.one, null, world);
                w.AddComponent<WaterFlow>().speed = new Vector2(0f, 0.35f);
                w.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                for (int i = 0; i < 9; i++)
                {
                    float s = 0.4f + R() * 0.5f;
                    ClayKit.Obj("StreamRock", lump(80 + i, 0.2f), i % 3 == 0 ? mMoss : mRock, new Vector3(Mathf.Lerp(x1 + 0.4f, x2 - 0.4f, R()), -0.9f, i % 2 == 0 ? 2.2f + R() * 9 : -2.2f - R() * 4), new Vector3(s * 1.3f, s * 0.7f, s), Quaternion.Euler(0, R() * 360, 0), world);
                }
                Extra("bg_waterfall", new Vector3((x1 + x2) / 2, -0.9f, 13.5f), 8f, 180, world);
            }

            // ---- hero
            var hero = HeroKit.SpawnModel(out var heroParts);
            if (hero != null) { hero.transform.SetParent(root.transform, true); tg.hero = hero.transform; tg.heroParts = heroParts; }

            switch (pl.kind)
            {
                case "stairs":
                {
                    int n = pl.difficulty > 1.2f ? 44 : 36; float run = 0.46f, rise = 0.21f, x0 = 0f;
                    Block("Trailhead", -12, x0 + 0.2f, 0, -4, 14, mTop, 1);
                    var steps = new Vector3[n + 1]; steps[0] = new Vector3(x0 - 0.3f, 0, 0);
                    bool stoneStairs = pl.difficulty > 1.2f;
                    for (int i = 1; i <= n; i++)
                    {
                        float x = x0 + (i - 1) * run, y = i * rise;
                        // a tread the two racers share, and the mountainside it is cut into
                        ClayKit.Obj("Step", ClayKit.RoundedBox(new Vector3(run + 0.06f, 0.5f, 3.6f), 0.07f, 3, 0.02f, 300 + i), stoneStairs ? mStone : (i % 2 == 0 ? mWood : mTrunk), new Vector3(x + run / 2, y - 0.25f, 0.5f), Vector3.one, null, world);
                        steps[i] = new Vector3(x + run / 2, y, 0);
                    }
                    float len = n * run, top = n * rise;
                    // the slope under and behind the stairs: one long tilted mass
                    float ang = Mathf.Atan2(top, len) * Mathf.Rad2Deg, hyp = Mathf.Sqrt(len * len + top * top);
                    ClayKit.Obj("Slope", ClayKit.RoundedBox(new Vector3(hyp + 1.5f, 6f, 18f), 0.2f, 4, 0.03f, 5), mCliff, new Vector3(x0 + len / 2, top / 2, 5f) + Quaternion.Euler(0, 0, ang) * new Vector3(0, -3.28f, 0), Vector3.one, Quaternion.Euler(0, 0, ang), world);
                    Block("TopLanding", x0 + len - 0.1f, x0 + len + 12, top, -4, 14, mTop, 2, 12f);
                    for (int i = 0; i < 9; i++)
                    {   // trees stepping up the slope behind the stairs
                        float u = (i + 0.5f) / 9f; var p = new Vector3(x0 + u * len + (R() - 0.5f), u * top - 0.1f, 3.2f + R() * 4.5f);
                        if (i % 3 == 0) Pine(p, 2.4f + R() * 1.4f, mPine, mTrunk, world); else Maple(p, 2.0f + R() * 1.4f, leafMats, mTrunk, world, 11 * i, R);
                    }
                    Trees(-10, -1, 0, 3, 8, 4, 3); Trees(x0 + len + 2, x0 + len + 11, top, 3, 8, 4, 5);
                    // the mountain the stairs are cut into goes on behind and above
                    Crag(world, new Vector3(-7f, 0, 12.5f), 9f, 7f, 6f, 21, R); Crag(world, new Vector3(len * 0.35f, top * 0.35f, 13.5f), 11f, 9f, 7f, 22, R);
                    Crag(world, new Vector3(len * 0.8f, top * 0.8f, 14f), 10f, 9f, 7f, 23, R); Crag(world, new Vector3(len + 8f, top, 12.5f), 9f, 8f, 6f, 24, R); Crag(world, new Vector3(len + 16f, top, 8f), 8f, 13f, 8f, 25, R, false);
                    Greens(-9, -1, 0, 2, 5, 5); Rocks(-9, -1, 0, -3, -1.6f, 4);
                    // a rope rail on posts along the front edge
                    var mRope = ClayKit.Mat("Rope", new Color(0.84f, 0.67f, 0.42f), 0.2f, 0f);
                    for (int i = 0; i <= n; i += 6)
                    {
                        var p = new Vector3(x0 + i * run, i * rise, -1.25f);
                        ClayKit.Obj("RailPost", ClayKit.RoundedBox(new Vector3(0.1f, 0.9f, 0.1f), 0.04f, 3, 0.02f, 40 + i), mTrunk, p + Vector3.up * 0.4f, Vector3.one, null, world);
                        if (i + 6 <= n)
                        {
                            Vector3 a = p + Vector3.up * 0.8f, b = new Vector3(x0 + (i + 6) * run, (i + 6) * rise + 0.8f, -1.25f);
                            ClayKit.Obj("Rail", ClayKit.RoundedBox(new Vector3((b - a).magnitude, 0.045f, 0.045f), 0.02f, 2, 0f, 0), mRope, (a + b) / 2 + Vector3.down * 0.06f, Vector3.one, Quaternion.FromToRotation(Vector3.right, b - a), world);
                        }
                    }
                    Signpost(new Vector3(-2.2f, 0, 1.6f), mWood, world);
                    // the finish flag
                    ClayKit.Obj("FlagPole", ClayKit.RoundedBox(new Vector3(0.07f, 1.7f, 0.07f), 0.03f, 3, 0.01f, 9), mTrunk, new Vector3(x0 + len + 0.9f, top + 0.85f, 1.9f), Vector3.one, null, world);
                    ClayKit.Obj("Flag", ClayKit.RoundedBox(new Vector3(0.6f, 0.34f, 0.03f), 0.02f, 2, 0.02f, 10), ClayKit.Mat("ClimbFlag", new Color(0.91f, 0.36f, 0.16f)), new Vector3(x0 + len + 1.22f, top + 1.48f, 1.9f), Vector3.one, null, world);
                    tg.kind = TrailGame.Kind.Stairs; tg.steps = steps; tg.startAt = steps[0]; tg.endAt = new Vector3(x0 + len + 4.5f, top, 0);
                    tg.rivalName = pl.rival; tg.intro = pl.lines != null && pl.lines.Length > 0 ? pl.lines[0] : "";
                    tg.rival = SpawnBody(root.transform, heroParts, Body(pl.rivalBody), "Rival", out var rp); tg.rivalParts = rp;
                    tg.camOffset = new Vector3(-0.6f, 2.3f, -10.5f); tg.camLook = 1.0f;
                    {   // the slope the stairs are cut into: it climbs with them, drops toward the camera and goes on up behind
                        float L = len, T = top;
                        float Al(float x) => Mathf.Clamp01(x / L) * T;
                        float H(float x, float z)
                        {
                            float a = Al(x), h = Mathf.Max(z < -4.5f ? a - 0.4f - (-4.5f - z) * 0.5f : a - 0.4f, z > 13f ? a + Mathf.Min((z - 13f) * 0.6f, 14f) : -99f);
                            float d = BoxDist(x, z, -12.5f, L + 12.5f, -4.2f, 14f);
                            h = Layered(h) + TNoise(x, z) * 0.8f * Mathf.Clamp01(d / 2.5f);
                            return Mathf.Min(h, a - 0.35f + d * 0.9f);
                        }
                        TrailTerrain(world, "stairs_" + pl.scene, H, (x, z) => BoxDist(x, z, -13f, L + 13f, -4.6f, 14.6f) < 0.01f || (z > -17f && z < -4f && x > -15f && x < L + 15f), -12f, L + 12f, 501);
                    }
                    break;
                }
                case "log":
                {
                    float gap = 7.4f;
                    Block("BankL", -12, 0, 0, -4, 14, mTop, 1); Block("BankR", gap, gap + 12, 0, -4, 14, mTop, 2);
                    Stream(0, gap);
                    var lg = ClayKit.Obj("Log", ClayKit.RoundedBox(new Vector3(gap + 1.0f, 0.5f, 0.5f), 0.24f, 6, 0.03f, 7), mTrunk, new Vector3(gap / 2, 0.02f, 0), Vector3.one, null, world);
                    ClayKit.Obj("LogMoss", lump(31, 0.2f), mMoss, new Vector3(gap * 0.3f, 0.25f, 0.1f), new Vector3(0.9f, 0.08f, 0.3f), null, lg.transform);
                    ClayKit.Obj("LogKnot", lump(32, 0.2f), mWood, new Vector3(gap * 0.7f, 0.1f, -0.24f), new Vector3(0.18f, 0.18f, 0.1f), null, lg.transform);
                    // it really turns: a body on a hinge along its length, sprung back to rest
                    var rb = lg.AddComponent<Rigidbody>(); rb.mass = 30f; rb.angularDamping = 1.2f; rb.useGravity = false;
                    var hj = lg.AddComponent<HingeJoint>(); hj.axis = Vector3.right; hj.anchor = Vector3.zero;
                    hj.useSpring = true; hj.spring = new JointSpring { spring = 55f, damper = 6f, targetPosition = 0 };
                    hj.useLimits = true; hj.limits = new JointLimits { min = -40, max = 40 };
                    tg.kind = TrailGame.Kind.Log; tg.log = rb; tg.logA = new Vector3(0.1f, 0.27f, 0); tg.logB = new Vector3(gap - 0.1f, 0.27f, 0);
                    tg.startAt = new Vector3(-4.5f, 0, 0); tg.endAt = new Vector3(gap + 4.5f, 0, 0);
                    Trees(-11, -2, 0, 3, 8, 4, 2); Trees(gap + 2, gap + 11, 0, 3, 8, 4, 4);
                    Crag(world, new Vector3(-8f, 0, 12.8f), 9f, 9f, 6f, 31, R); Crag(world, new Vector3(gap / 2, -1f, 16.5f), 13f, 13f, 6f, 32, R, false); Crag(world, new Vector3(gap + 8f, 0, 12.8f), 9f, 8f, 6f, 33, R); Crag(world, new Vector3(gap + 16f, 0, 8f), 8f, 13f, 8f, 34, R, false);
                    Greens(-9, -0.8f, 0, 1.5f, 4, 5); Greens(gap + 0.8f, gap + 9, 0, 1.5f, 4, 5); Rocks(-3, -0.3f, 0, -3, -1.2f, 3); Rocks(gap + 0.3f, gap + 3, 0, -3, -1.2f, 3);
                    Signpost(new Vector3(-2.4f, 0, 1.6f), mWood, world);
                    if (pl.difficulty > 1.2f)
                    {   // the windy one: streamers on poles at both ends
                        var mFlag = ClayKit.Mat("ClimbFlag", new Color(0.91f, 0.36f, 0.16f));
                        foreach (float fx in new[] { -1.2f, gap + 1.2f })
                        {
                            ClayKit.Obj("WindPole", ClayKit.RoundedBox(new Vector3(0.07f, 2.2f, 0.07f), 0.03f, 3, 0.01f, 9), mTrunk, new Vector3(fx, 1.1f, 1.4f), Vector3.one, null, world);
                            ClayKit.Obj("Streamer", ClayKit.RoundedBox(new Vector3(1.1f, 0.16f, 0.03f), 0.02f, 2, 0.04f, 10), mFlag, new Vector3(fx + 0.6f, 2.05f, 1.4f), Vector3.one, Quaternion.Euler(0, 0, -8), world);
                        }
                    }
                    tg.camOffset = new Vector3(-0.8f, 2.4f, -11f); tg.camLook = 0.7f;
                    StreamTerrain(world, pl.scene, gap, 502);
                    break;
                }
                case "stones":
                {
                    bool hard = pl.difficulty > 1.2f;
                    int[] kinds = hard ? new[] { 0, 1, 2, 1, 0, 2, 2, 1, 0 } : new[] { 0, 0, 1, 0, 2, 0, 1 };
                    int n = kinds.Length; float d = 1.55f, x0 = -0.25f, gap = x0 + d * (n + 1) + 0.25f;
                    Block("BankL", -12, 0, 0, -4, 14, mTop, 1); Block("BankR", gap, gap + 12, 0, -4, 14, mTop, 2);
                    Stream(0, gap);
                    var mSink = ClayKit.Mat("StoneSink", new Color(0.40f, 0.50f, 0.24f), 0.4f, 0.5f);
                    var mDrift = ClayKit.Mat("StoneDrift", new Color(0.92f, 0.90f, 0.84f), 0.3f, 0.3f);
                    var steps = new Vector3[n + 2]; var bodies = new Rigidbody[n + 2]; var sk = new int[n + 2];
                    steps[0] = new Vector3(x0, 0, 0); steps[n + 1] = new Vector3(x0 + d * (n + 1), 0, 0);
                    for (int i = 1; i <= n; i++)
                    {
                        int k = kinds[i - 1]; float topY = -0.12f;
                        var st = ClayKit.Obj("Stone" + i, lump(90 + i, 0.16f), k == 1 ? mSink : k == 2 ? mDrift : mRock, new Vector3(x0 + d * i, topY - 0.3f, 0), new Vector3(k == 2 ? 0.85f : 1.0f, 0.6f, k == 2 ? 0.85f : 1.0f), Quaternion.Euler(0, R() * 360, 0), world);
                        var rb = st.AddComponent<Rigidbody>(); rb.useGravity = false; rb.mass = 1f; rb.linearDamping = 0.2f;
                        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationY;
                        steps[i] = new Vector3(x0 + d * i, topY, 0); bodies[i] = rb; sk[i] = k;
                    }
                    tg.kind = TrailGame.Kind.Stones; tg.steps = steps; tg.stones = bodies; tg.stoneKind = sk;
                    tg.startAt = steps[0]; tg.endAt = new Vector3(gap + 4.5f, 0, 0);
                    Trees(-11, -2, 0, 3, 8, 4, 6); Trees(gap + 2, gap + 11, 0, 3, 8, 4, 8);
                    Crag(world, new Vector3(-8f, 0, 12.8f), 9f, 8f, 6f, 41, R); Crag(world, new Vector3(gap / 2, -1f, 16.5f), 14f, 12f, 6f, 42, R, false); Crag(world, new Vector3(gap + 8f, 0, 12.8f), 9f, 9f, 6f, 43, R); Crag(world, new Vector3(gap + 16f, 0, 8f), 8f, 13f, 8f, 44, R, false);
                    Greens(-9, -0.8f, 0, 1.5f, 4, 5); Greens(gap + 0.8f, gap + 9, 0, 1.5f, 4, 5); Rocks(-3, -0.3f, 0, -3, -1.2f, 3); Rocks(gap + 0.3f, gap + 3, 0, -3, -1.2f, 3);
                    Signpost(new Vector3(-2.4f, 0, 1.6f), mWood, world);
                    tg.camOffset = new Vector3(-0.6f, 2.8f, -11.5f); tg.camLook = 0.6f;
                    StreamTerrain(world, pl.scene, gap, 503);
                    break;
                }
                default:
                {   // a shelter on its own screen: the path comes in from the left, the keeper waits in front of the house
                    // a terrace on the mountainside: the cliff just climbed drops away on the left, the rock goes on up behind, and the next wall rises on the right
                    // packed earth, not the tiled path clay: big soft dents only, with moss worked into it toward the edges
                    var mYard = ClayKit.Mat("YardEarth", new Color(0.70f, 0.55f, 0.36f), 0.26f, 0.35f, null, 0.9f);
                    Block("Yard", -10.5f, 13.5f, 0, -3, 12, mYard, 1, 0.6f);
                    for (int i = 0; i < 16; i++)
                    {
                        float mx = Mathf.Lerp(-10f, 13f, R()), mz = R() < 0.5f ? -2.6f + R() * 1.6f : 5.5f + R() * 6f;
                        if (mx > 2.5f && mx < 8f && mz > 3f) continue;   // not under the house
                        ClayKit.Obj("YardMoss", lump(185 + i % 5, 0.3f), R() < 0.65f ? mMoss : mGrass, new Vector3(mx, -0.02f, mz), new Vector3(1.2f + R() * 1.6f, 0.07f, 0.8f + R() * 1.0f), Quaternion.Euler(0, R() * 360, 0), world);
                    }
                    Block("YardRock", -10.3f, 13.3f, -0.3f, -2.8f, 11.8f, mCliff, 3, 16f);
                    Crag(world, new Vector3(-8f, 0, 12.6f), 9f, 9f, 6f, 11, R); Crag(world, new Vector3(-0.5f, 0, 13.6f), 11f, 13f, 7f, 12, R); Crag(world, new Vector3(7.5f, 0, 13f), 9f, 8f, 6f, 13, R);
                    Crag(world, new Vector3(17f, 0, 6.5f), 9f, 17f, 9f, 14, R, false); Crag(world, new Vector3(14.6f, 0, 10f), 6f, 9f, 6f, 15, R);
                    Crag(world, new Vector3(-13.5f, -11f, 5f), 6f, 9.5f, 9f, 16, R); Crag(world, new Vector3(-17f, -14f, 9f), 8f, 9f, 8f, 17, R);
                    {   // where the climb came up: the flag at the cliff's edge, and the rope left coiled beside it
                        var mFlag = ClayKit.Mat("ClimbFlag", new Color(0.91f, 0.36f, 0.16f)); var mRope = ClayKit.Mat("Rope", new Color(0.84f, 0.67f, 0.42f), 0.2f, 0f);
                        ClayKit.Obj("FlagPole", ClayKit.RoundedBox(new Vector3(0.07f, 1.7f, 0.07f), 0.03f, 3, 0.01f, 9), mTrunk, new Vector3(-9.7f, 0.85f, 1.5f), Vector3.one, null, world);
                        ClayKit.Obj("Flag", ClayKit.RoundedBox(new Vector3(0.6f, 0.34f, 0.03f), 0.02f, 2, 0.02f, 10), mFlag, new Vector3(-9.38f, 1.48f, 1.5f), Vector3.one, null, world);
                        for (int i = 0; i < 3; i++) ClayKit.Obj("RopeCoil", lump(70 + i, 0.1f), mRope, new Vector3(-9.2f, 0.05f + i * 0.07f, 0.9f), new Vector3(0.5f - i * 0.06f, 0.09f, 0.5f - i * 0.06f), null, world);
                        bool meshyRim = HasPiece(PBoulders);
                        if (!meshyRim) Rocks(-10.3f, -9.2f, 0, -2.5f, 3.5f, 5);
                        // the rim of the terrace is broken rock and grass, not a straight edge (Meshy granite boulders where we have them)
                        void RimRock(Vector3 at, float s)
                        {
                            if (meshyRim) { var rb = TerrainPiece(PBoulders, at + Vector3.down * s * 0.25f, new Vector3(s * 1.5f, s * 0.6f, s * 1.1f), R() * 360f, world, "RimRock", R() < 0.5f, true, new[] { 0.12f, 0.04f, 0.004f }); return; }
                            ClayKit.Obj("RimRock", lump(170 + (int)(R() * 9), 0.22f), R() < 0.5f ? mCliff : mRock, at, new Vector3(s * 1.4f, s * 0.8f, s), Quaternion.Euler(0, R() * 360, 0), world);
                        }
                        for (float ex = -10.2f; ex < 13.4f; ex += (meshyRim ? 1.6f : 0.9f) + R() * 1.1f)
                        {
                            float s = 0.5f + R() * 0.7f;
                            RimRock(new Vector3(ex, -0.12f - R() * 0.15f, -3f + (R() - 0.5f) * 0.5f), s);
                            if (R() < 0.5f) ClayKit.Obj("RimGrass", lump(180 + (int)(R() * 5), 0.25f), R() < 0.5f ? mGrass : mMoss, new Vector3(ex + 0.4f, 0.03f, -2.6f + R() * 0.4f), new Vector3(0.7f + R() * 0.5f, 0.16f, 0.5f), null, world);
                        }
                        for (float ez = -2.6f; ez < 9f; ez += 1.2f + R())
                            RimRock(new Vector3(-10.5f + (R() - 0.5f) * 0.4f, -0.15f, ez), 0.6f + R() * 0.35f);
                    }
                    string who = pl.look ?? pl.npcBody ?? "";
                    bool pavilion = who == "fairy" || who == "manager_kang" || who == "goblin";
                    Cabin(new Vector3(5.2f, 0, 5.2f), mWood, mTrunk, mLamp, world);
                    var house = world.Find("Cabin").gameObject;
                    if (pavilion) house = SwapWith("Assets/Game/Props/Env/env_pavilion.glb", house);
                    else { house = Swap("place_shelter_lodge", house); if (Has("place_shelter_lodge")) Tone(house, new Color(0.62f, 0.72f, 0.86f)); }
                    ShelterSign(pl.shelter, new Vector3(-1.6f, 0, 2.6f), mWood, world);
                    foreach (int sgn in new[] { 1, -1 })
                    {
                        Vector3 lp = new Vector3(5.2f + sgn * 2.6f, 0, 3.0f);
                        Lantern(lp, mStone, mLamp, world);
                        if (Has("place_shelter_lantern"))
                        {
                            var lgo = Swap("place_shelter_lantern", world.GetChild(world.childCount - 1).gameObject);
                            var ll = new GameObject("Light").AddComponent<Light>(); ll.transform.SetParent(lgo.transform); ll.transform.position = lp + Vector3.up * 0.64f;
                            ll.type = LightType.Point; ll.color = new Color(1f, 0.72f, 0.4f); ll.range = 2.5f; ll.intensity = 0.9f; ll.shadows = LightShadows.None;
                        }
                    }
                    var fire = new GameObject("CampfireGroup").transform; fire.SetParent(world); Vector3 fp = new Vector3(7.6f, 0, 1.6f); fire.position = fp;
                    for (int i = 0; i < 6; i++) ClayKit.Obj("FireStone", lump(120 + i, 0.2f), mRock, fp + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 0.3f + Vector3.up * 0.05f, Vector3.one * 0.17f, null, fire);
                    for (int i = 0; i < 3; i++) ClayKit.Obj("FireLog", ClayKit.RoundedBox(new Vector3(0.42f, 0.09f, 0.09f), 0.04f, 3, 0.02f, 130 + i), mTrunk, fp + Vector3.up * 0.1f, Vector3.one, Quaternion.Euler(0, i * 60, 12), fire);
                    ClayKit.Obj("Flame", lump(126, 0.3f), mFire, fp + Vector3.up * 0.3f, new Vector3(0.24f, 0.42f, 0.24f), null, fire);
                    Swap("place_shelter_campfire", fire.gameObject);
                    var bench = ClayKit.Obj("Bench", ClayKit.RoundedBox(new Vector3(1.1f, 0.22f, 0.3f), 0.1f, 4, 0.03f, 81), mWood, new Vector3(8.6f, 0.2f, 2.9f), Vector3.one, Quaternion.Euler(0, -25, 0), world);
                    bench = Swap("place_summit_bench", bench);
                    Extra("bg_bird", BoundsOf(bench).center + Vector3.up * (BoundsOf(bench).extents.y - 0.02f), 0.22f, 200, world);
                    // what makes each shelter its own
                    if (who == "deokman" || who == "bongsoon") Swap("place_shelter_stall", Stall(new Vector3(1.6f, 0, 3.4f), world, 0.9f).gameObject);
                    if (who == "deokman") Extra("place_water_spring", new Vector3(-4.4f, 0, 3.4f), 1.6f, 200, world);
                    else Extra("place_shelter_table", new Vector3(-4.2f, 0, 3.0f), 1.4f, 190, world);
                    if (who == "woodcutter")
                    {   // his woodpile and the ropes he ties
                        for (int i = 0; i < 7; i++) ClayKit.Obj("Firewood", ClayKit.RoundedBox(new Vector3(0.8f, 0.17f, 0.17f), 0.08f, 4, 0.02f, 140 + i), i % 2 == 0 ? mTrunk : mWood, new Vector3(1.4f + (i % 4) * 0.19f - (i / 4) * 0.1f, 0.09f + (i / 4) * 0.17f, 3.3f), Vector3.one, Quaternion.Euler(0, 88 + R() * 6, 0), world);
                        Extra("place_rope_anchor", new Vector3(-0.2f, 0, 3.6f), 1.1f, 180, world);
                    }
                    if (who == "goblin") { Extra("rock_boulder_moss_a", new Vector3(1.5f, 0, 4.2f), 1.8f, 40, world); Extra("rock_cairn", new Vector3(9.8f, 0, 2.2f), 1.0f, 0, world); }
                    if (who == "fairy") { Extra("bg_cloud_a", new Vector3(0.5f, 0.05f, 5.4f), 3.2f, 180, world); Extra("bg_cloud_a", new Vector3(10.5f, 0.05f, 4.6f), 2.6f, 200, world); }
                    if (who == "manager_kang") Extra("place_summit_flag", new Vector3(9.8f, 0, 3.6f), 1.8f, 180, world);
                    Trees(-9.5f, -6, 0, 3.5f, 9, 3, 2); Trees(9.5f, 12.5f, 0, 4.5f, 9, 2, 4); Trees(-2, 2, 0, 7, 10, 2, 9);
                    Greens(-9.5f, 12.5f, 0, 2.2f, 4.2f, 9);
                    if (HasPiece(PBoulders))
                        for (int i = 0; i < 4; i++) { float s = 0.3f + R() * 0.25f; TerrainPiece(PBoulders, new Vector3(Mathf.Lerp(-9.5f, 12.5f, R()), -0.05f, Mathf.Lerp(-2.6f, -1.6f, R())), new Vector3(s * 1.5f, s * 0.55f, s * 1.1f), R() * 360f, world, "Rock", R() < 0.5f, true, new[] { 0.12f, 0.04f, 0.004f }); }
                    else Rocks(-9.5f, 12.5f, 0, -2.6f, -1.4f, 6);
                    tg.kind = TrailGame.Kind.Shelter; tg.startAt = new Vector3(-8f, 0, 0); tg.endAt = new Vector3(2.0f, 0, 0);
                    // the keeper
                    CharacterParts np = null; var body = SpawnBody(root.transform, heroParts, Body(pl.npcBody), "NpcModel", out np);
                    var go = new GameObject("NpcSpot"); go.transform.SetParent(root.transform); go.transform.position = new Vector3(3.1f, 0, 0.35f);
                    var spot = go.AddComponent<NpcSpot>(); spot.trail = tg; spot.model = body; spot.parts = np; spot.npcName = pl.npc; spot.lines = pl.lines; spot.refill = true; spot.talkRange = 1.6f;
                    spot.bubble = SpeechBubble(go.transform, new Vector3(-0.55f, 2.6f, 0f), 1f, spot);
                    tg.npc = spot;
                    tg.camOffset = new Vector3(0.6f, 2.7f, -12f); tg.camLook = 1.45f;
                    {   // the terrace is cut into the mountain at the top of the cliff just climbed: granite drops away in front and to the left,
                        // the mountain climbs on behind and to the right toward the next wall
                        MakeStatic(CliffFace(world, "YardCliff", -10.4f, 13.4f, -16.2f, x => -0.36f, -2.95f, 1e9f, -1e9f, 77, 1.0f));
                        {   // and down the left side, where the climb came up: the same granite, built facing -z along the side then turned to face -x
                            var side = CliffFace(world, "YardCliffLeft", -12f, 3.1f, -16.2f, x => -0.36f, -10.45f, 1e9f, -1e9f, 78, 1.0f);
                            side.rotation = Quaternion.Euler(0, 90, 0); MakeStatic(side);
                        }
                        if (HasPiece(PLedge))
                        {   // the lip of the terrace: Meshy cliff-top ledges along the front edge, their tops just under the yard so only the broken rim shows
                            var lip = new GameObject("TerraceLip").transform; lip.SetParent(world); int li = 0;
                            for (float lx = -10.6f; lx < 13.4f; li++)
                            {
                                float lw = 5.2f + R() * 1.6f; if (13.6f - (lx + lw) < 2f) lw = 13.6f - lx;
                                var tl = TerrainPiece(PLedge, Vector3.zero, new Vector3(lw * 1.08f, lw * 0.6f, 2.4f), 180f + (R() - 0.5f) * 6f, lip, "TerraceLedge", li % 2 == 1);
                                var lb = BoundsOf(tl); tl.transform.position += new Vector3(lx + lw * 0.5f - lb.center.x, -0.06f - lb.max.y, -3.25f - lb.min.z);
                                lx += lw;
                            }
                            MakeStatic(lip);
                        }
                        float H(float x, float z)
                        {
                            float h = Mathf.Max(z < -2.5f ? -15.6f - (-2.5f - z) * 0.35f : -0.4f, z > 12.5f ? Mathf.Min((z - 12.5f) * 0.7f, 16f) : -99f);
                            h = Mathf.Max(h, x > 14f ? (x - 14f) * 1.1f * Mathf.Clamp01((z + 6f) / 6f) - 0.4f : -99f);
                            if (x < -9.6f) h = Mathf.Min(h, Mathf.Max(-15.6f + Mathf.Max(0f, z - 12f) * 0.8f, -0.4f - (-9.6f - x) * 30f));   // the valley floor rises gently behind, no wall at z = 12   // a sheer drop: the granite side cliff shows, not a slope
                            float d = BoxDist(x, z, -10.6f, 13.6f, -2.5f, 12f);
                            h = Layered(h) + TNoise(x, z) * 0.8f * Mathf.Clamp01(d / 2.5f);
                            return Mathf.Min(h, -0.35f + d * 0.9f);
                        }
                        TrailTerrain(world, "shelter_" + pl.scene, H, (x, z) => BoxDist(x, z, -11f, 14f, -3.2f, 12.5f) < 0.01f || (z > -18f && z < -2.5f && x > -14f && x < 17f), -10.5f, 13.5f, 504);
                    }
                    break;
                }
            }

            // ---- post processing and camera
            var volGo = new GameObject("PostFX");
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ClayKit.Dir + "/ClayPostStage.asset") ?? ClayKit.PostProfile("ClayPostStage", false);
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f; cam.nearClipPlane = 1f; cam.farClipPlane = 700f;
            cam.clearFlags = CameraClearFlags.Skybox; cam.backgroundColor = new Color(0.961f, 0.902f, 0.784f);
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.None; cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            tg.cam = camGo.transform;
            tg.Preview(0f); if (tg.npc != null) tg.npc.Pose(0f);

            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ClayClimb] Trail scene built: {scenePath} kind={pl.kind} heroHeight={(hero != null ? BoundsOf(hero).size.y : 0f):0.00}");
        }

        /// <summary>The ground around a stream crossing: banks at 0, the stream in a gully that comes down the mountain behind and runs out toward the camera.</summary>
        static void StreamTerrain(Transform world, string scene, float gap, int seed)
        {
            float Bed(float z) => z > 16f ? -1.6f + (z - 16f) * 0.55f : z < -9f ? -1.6f - (-9f - z) * 0.5f : -1.6f;
            float H(float x, float z)
            {
                float h = Mathf.Max(z < -4.5f ? -0.4f - (-4.5f - z) * 0.5f : -0.4f, z > 13f ? Mathf.Min((z - 13f) * 0.6f, 14f) : -99f);
                float d = BoxDist(x, z, -12.5f, gap + 12.5f, -4.2f, 14f);
                h = Layered(h) + TNoise(x, z) * 0.8f * Mathf.Clamp01(d / 2.5f);
                h = Mathf.Min(h, -0.35f + d * 0.9f);
                float g = Mathf.Abs(x - gap * 0.5f) - gap * 0.5f - 0.6f;      // the gully
                return Mathf.Min(h, Bed(z) + Mathf.Max(0f, g) * 1.2f);
            }
            TrailTerrain(world, "stream_" + scene, H, (x, z) => BoxDist(x, z, -13f, gap + 13f, -4.6f, 14.6f) < 0.01f || (z > -17f && z < -4f && x > -15f && x < gap + 15f)
                                                         || Mathf.Abs(x - gap * 0.5f) < gap * 0.5f + 1.2f, -12f, gap + 12f, seed);
        }

        /// <summary>Stills of every side-path scene, each at a moment in the middle of its game.</summary>
        public static void TrailLook()
        {
            Directory.CreateDirectory(ClimbOut);
            for (int i = 0; i < Journey.Places.Length; i++)
            {
                var pl = Journey.Places[i]; if (!IsTrail(pl) || pl.after) continue;
                EditorSceneManager.OpenScene("Assets/Scenes/" + pl.scene + ".unity");
                var tg = Object.FindFirstObjectByType<TrailGame>(); if (tg == null) continue;
                tg.Preview(pl.kind == "shelter" ? 1f : 0.45f);
                if (tg.npc != null) tg.npc.Pose(0f);
                var cam = tg.cam.GetComponent<Camera>(); const int w = 1600, h = 900;
                var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(ClimbOut, $"trail_{i:00}_{pl.kind}.png"), tex.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            }
            Debug.Log("[ClayClimb] TRAILLOOK done");
        }
    }
}
