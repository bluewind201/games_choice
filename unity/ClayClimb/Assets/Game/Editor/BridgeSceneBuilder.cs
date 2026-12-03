using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Builds the gray-box rope bridge scene, takes screenshots and runs an auto test.
    /// Menu: ClayClimb/...   Batch: -executeMethod ClayClimb.EditorTools.BridgeSceneBuilder.BuildAll
    /// </summary>
    public static class BridgeSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/RopeBridge_Greybox.unity";
        const string MatDir = "Assets/Game/Materials";
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../art/unity-greybox-2026-12-03"));

        [MenuItem("ClayClimb/1. Build rope bridge scene")]
        public static void BuildScene()
        {
            Directory.CreateDirectory(MatDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var mCliff = Mat("Cliff", new Color(0.62f, 0.58f, 0.52f));
            var mGrass = Mat("Grass", new Color(0.55f, 0.66f, 0.45f));
            var mValley = Mat("Valley", new Color(0.42f, 0.52f, 0.40f));
            var mRiver = Mat("River", new Color(0.45f, 0.65f, 0.75f));
            var mPlank = Mat("Plank", new Color(0.72f, 0.60f, 0.45f));
            var mRotten = Mat("PlankRotten", new Color(0.64f, 0.55f, 0.42f));
            var mRottenKnown = Mat("PlankRottenKnown", new Color(0.75f, 0.30f, 0.22f));
            var mRope = Mat("Rope", new Color(0.85f, 0.78f, 0.62f));
            var mPost = Mat("Post", new Color(0.50f, 0.40f, 0.30f));
            var mHero = Mat("Hero", new Color(0.95f, 0.55f, 0.30f));
            var mHand = Mat("Hand", new Color(0.98f, 0.82f, 0.68f));
            var mTree = Mat("Tree", new Color(0.85f, 0.45f, 0.25f));
            var mTree2 = Mat("Tree2", new Color(0.90f, 0.70f, 0.30f));
            var mTrunk = Mat("Trunk", new Color(0.45f, 0.35f, 0.28f));
            var mRock = Mat("Rock", new Color(0.70f, 0.70f, 0.68f));
            var mFar = Mat("FarMountain", new Color(0.60f, 0.68f, 0.78f));

            // --- light & atmosphere ---
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.82f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.70f, 0.68f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.40f, 0.36f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.85f, 0.92f);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 110f;

            // --- terrain blocks ---
            const float L = 30f;
            Box("CliffLeft", new Vector3(-6f, -15f, 0f), new Vector3(12f, 30f, 16f), mCliff);
            Box("CliffRight", new Vector3(L + 6f, -15f, 0f), new Vector3(12f, 30f, 16f), mCliff);
            Box("GrassLeft", new Vector3(-6f, -0.1f, 0f), new Vector3(12f, 0.2f, 16f), mGrass);
            Box("GrassRight", new Vector3(L + 6f, -0.1f, 0f), new Vector3(12f, 0.2f, 16f), mGrass);
            Box("ValleyFloor", new Vector3(L / 2, -28f, 0f), new Vector3(140f, 1f, 120f), mValley);
            Box("River", new Vector3(L / 2, -27.4f, 0f), new Vector3(6f, 0.2f, 120f), mRiver);
            // trail on each cliff
            var mTrail = Mat("Trail", new Color(0.80f, 0.72f, 0.58f));
            Box("TrailLeft", new Vector3(-6f, 0.01f, 0f), new Vector3(12f, 0.04f, 1.6f), mTrail);
            Box("TrailRight", new Vector3(L + 6f, 0.01f, 0f), new Vector3(12f, 0.04f, 1.6f), mTrail);

            var rnd = new System.Random(3);
            for (int i = 0; i < 14; i++)
            {
                bool left = i % 2 == 0;
                float x = left ? -1.5f - (float)rnd.NextDouble() * 10f : L + 1.5f + (float)rnd.NextDouble() * 10f;
                float z = ((float)rnd.NextDouble() < 0.5f ? -1 : 1) * (2f + (float)rnd.NextDouble() * 5f);
                Tree(new Vector3(x, 0f, z), 1.5f + (float)rnd.NextDouble() * 1.5f, i % 3 == 0 ? mTree2 : mTree, mTrunk);
            }
            for (int i = 0; i < 10; i++)
            {
                float x = -12f + (float)rnd.NextDouble() * (L + 24f);
                if (x > 0 && x < L) continue;
                float z = ((float)rnd.NextDouble() < 0.5f ? -1 : 1) * (1.4f + (float)rnd.NextDouble() * 6f);
                float s = 0.5f + (float)rnd.NextDouble() * 1.2f;
                Blob("Rock", new Vector3(x, s * 0.3f, z), new Vector3(s * 1.3f, s * 0.8f, s), mRock);
            }
            // valley trees and far mountains for depth
            for (int i = 0; i < 30; i++)
            {
                float x = -20f + (float)rnd.NextDouble() * (L + 40f);
                float z = -40f + (float)rnd.NextDouble() * 80f;
                if (Mathf.Abs(x - L / 2) < 4f) continue;
                Tree(new Vector3(x, -27.5f, z), 3f + (float)rnd.NextDouble() * 3f, i % 3 == 0 ? mTree2 : mTree, mTrunk);
            }
            for (int i = 0; i < 5; i++)
                Blob("FarMountain", new Vector3(-30f + i * 22f, -20f, 70f + (i % 2) * 15f), new Vector3(40f, 55f + i % 3 * 12f, 30f), mFar);

            // --- bridge ---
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
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(p.GetComponent<Collider>());
                p.name = "Plank_" + i;
                p.transform.SetParent(bridgeGo.transform, false);
                // slightly uneven planks
                p.transform.localScale = new Vector3(0.40f, 0.07f, bridge.width * (0.96f + 0.08f * (float)rnd.NextDouble()));
                p.GetComponent<Renderer>().sharedMaterial = bridge.states[i] == RopeBridge.PlankState.Rotten ? mRotten : mPlank;
                bridge.planks[i] = p.transform;
            }
            bridge.leftRail = Line("RailL", bridgeGo.transform, mRope, 0.06f);
            bridge.rightRail = Line("RailR", bridgeGo.transform, mRope, 0.06f);
            bridge.leftDeckRope = Line("DeckRopeL", bridgeGo.transform, mRope, 0.05f);
            bridge.rightDeckRope = Line("DeckRopeR", bridgeGo.transform, mRope, 0.05f);
            bridge.hangers = new LineRenderer[24];
            for (int i = 0; i < bridge.hangers.Length; i++) bridge.hangers[i] = Line("Hanger" + i, bridgeGo.transform, mRope, 0.03f);
            foreach (float px in new[] { -0.2f, L + 0.2f })
                foreach (int side in new[] { 1, -1 })
                    Cyl("Post", new Vector3(px, 0.65f, side * bridge.width * 0.58f), new Vector3(0.16f, 0.65f, 0.16f), mPost);
            bridge.Apply();

            // --- climber ---
            var climberGo = new GameObject("Climber");
            var climber = climberGo.AddComponent<Climber>();
            climber.bridge = bridge;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.name = "Body";
            body.transform.SetParent(climberGo.transform, false);
            body.GetComponent<Renderer>().sharedMaterial = mHero;
            climber.body = body.transform;
            var head = Blob("Head", Vector3.zero, Vector3.one * 0.42f, mHand);
            head.transform.SetParent(climberGo.transform, false);
            head.transform.localPosition = new Vector3(0, 1.75f, 0);
            var pack = Box("Backpack", Vector3.zero, new Vector3(0.25f, 0.5f, 0.4f), mPost);
            pack.transform.SetParent(climberGo.transform, false);
            pack.transform.localPosition = new Vector3(-0.3f, 1.05f, 0);
            climber.handL = Blob("HandL", Vector3.zero, Vector3.one * 0.15f, mHand).transform;
            climber.handR = Blob("HandR", Vector3.zero, Vector3.one * 0.15f, mHand).transform;

            var windGo = new GameObject("Wind");
            var wind = windGo.AddComponent<WindGusts>();
            wind.climber = climber;
            climber.wind = wind;
            var hud = windGo.AddComponent<BridgeHud>();
            hud.climber = climber; hud.wind = wind;
            climber.ApplyVisual();

            // --- camera ---
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.72f, 0.82f, 0.94f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<FollowCamera>();
            follow.target = climberGo.transform;
            follow.climber = climber;
            follow.Snap(0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ClayClimb] Scene built: " + ScenePath);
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
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            if (camOffset.HasValue) follow.offset = camOffset.Value;
            follow.Snap(0f);
            var cam = follow.GetComponent<Camera>();
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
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
            bool windy = w.Warning || Mathf.Abs(w.Force) > 0.5f;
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

        public static void BuildAll()
        {
            BuildScene();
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
