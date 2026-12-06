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
    /// Builds the climbing course scene: the layout of the tested browser grey box (walls, ropes, swing,
    /// rappel cliff, rope traverse, overhang wall) dressed in clay. The rules live in ClimbSim.
    /// </summary>
    public static partial class BridgeSceneBuilder
    {
        const string ClimbScene = "Assets/Scenes/ClimbCourse.unity";
        static string ClimbOut => Path.GetFullPath(Path.Combine(Application.dataPath, "../../../art/unity-climb-2026-12-04"));
        const float CS = ClimbCourse.S;
        static Vector3 CW(float x, float y, float z) => ClimbCourse.W(x, y, z);

        static GameObject CBox(string name, float x1, float yTop, float x2, float yBot, float z0, float z1, Material m, Transform parent, float rad = 0.22f, float wob = 0.035f, int seed = 0)
        {
            Vector3 a = CW(x1, yBot, z0), b = CW(x2, yTop, z1);
            return ClayKit.Obj(name, ClayKit.RoundedBox(b - a, Mathf.Min(rad, Mathf.Min(b.x - a.x, Mathf.Min(b.y - a.y, b.z - a.z)) * 0.45f), 5, wob, seed), m, (a + b) * 0.5f, Vector3.one, null, parent);
        }
        static Transform CRope(string name, Material m, Transform parent)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent); g.GetComponent<Renderer>().sharedMaterial = m; return g.transform;
        }
        static void CSeg(Transform t, Vector3 a, Vector3 b, float w)
        {
            Vector3 d = b - a; float l = d.magnitude;
            t.position = (a + b) * 0.5f; t.rotation = Quaternion.FromToRotation(Vector3.up, d / l); t.localScale = new Vector3(w, l * 0.5f, w);
        }

        [MenuItem("ClayClimb/5. Build climb course scene")]
        public static void BuildClimb() => BuildQuestScene(null, ClimbScene);

        public static string WallScene(int level) => $"Assets/Scenes/Wall_L{level}.unity";
        /// <summary>Three rock wall quests of rising difficulty, made from numbers (ClimbSim.WallSpec).</summary>
        [MenuItem("ClayClimb/8. Build wall quests (3 levels)")]
        public static void BuildWalls() { for (int i = 1; i <= 3; i++) BuildQuestScene(ClimbSim.WallSpec.Level(i), WallScene(i)); }

        public static string StageScene(int n) => $"Assets/Scenes/Wall_S{n}.unity";
        /// <summary>The nine wall stages of a mountain (easy, normal, hard rock x low, middle, high wall).</summary>
        [MenuItem("ClayClimb/10. Build nine wall stages")]
        public static void BuildStages() { for (int i = 1; i <= 9; i++) BuildQuestScene(ClimbSim.WallSpec.Stage(i), StageScene(i)); StageLook(); }
        /// <summary>One still of the whole wall for each of the nine stages (to compare them side by side).</summary>
        public static void StageLook()
        {
            for (int i = 1; i <= 9; i++)
            {
                EditorSceneManager.OpenScene(StageScene(i));
                var cc = Object.FindFirstObjectByType<ClimbCourse>(); var spec = ClimbSim.WallSpec.Stage(i);
                cc.sim = new ClimbSim(spec); cc.Pose(0f);
                var cam = cc.cam.GetComponent<Camera>(); float hM = ClimbSim.WallSpec.StageHeights[2] * ClimbCourse.S;   // same scale for all nine: the frame fits the highest wall
                Vector3 mid = ClimbCourse.W(585, 1300 - ClimbSim.WallSpec.StageHeights[2] * 0.5f, 0);
                cam.transform.position = mid + new Vector3(-3f, 2f, -(hM * 1.12f * 0.5f) / Mathf.Tan(15f * Mathf.Deg2Rad));
                cam.transform.rotation = Quaternion.LookRotation(mid - cam.transform.position, Vector3.up);
                const int w = 560, h = 1000;
                var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                Directory.CreateDirectory(ClimbOut); File.WriteAllBytes(Path.Combine(ClimbOut, $"stage_{i}.png"), tex.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            }
            Debug.Log("[ClayClimb] STAGELOOK done");
        }

        public static string RaceScene(int level) => $"Assets/Scenes/Race_L{level}.unity";
        /// <summary>The easy wall with a second climber (the merchant grandmother) racing the hero up it.</summary>
        [MenuItem("ClayClimb/9. Build wall races (grandmother, easy and normal wall)")]
        public static void BuildRace() { for (int i = 1; i <= 2; i++) BuildQuestScene(ClimbSim.WallSpec.Level(i), RaceScene(i), true); }

        /// <summary>A computer climber: another body driven by the same pose code, with the hero's motions.</summary>
        /// <summary>An NPC who stands at a place on the mountain (same body and motions as the rival, but on its feet, with a speech sign over its head).</summary>
        const string SunjaGlb = "Assets/Game/Characters/Sunja/sunja_idle.glb", MaleGlb = "Assets/Game/Characters/Hero/male/hero_idle.glb";   // MaleGlb stands in for the NPCs that have no body yet
        // ------------------------------------------------------------------ bodies from Meshy take the place of the stand-ins
        const string MeshyDir = "Assets/Game/Props/Meshy";
        static string InboxDir => System.Environment.GetEnvironmentVariable("LETSGO_INBOX") ?? "D:/Dev_project/Let's_Go_MiniGame/art/meshy-inbox";
        /// <summary>Copies every .glb from the inbox folder into the project. A stand-in whose name has a file there is replaced when the scenes are built.</summary>
        public static void ImportInbox()
        {
            if (!Directory.Exists(InboxDir)) { Debug.Log("[ClayClimb] inbox not found: " + InboxDir); return; }
            Directory.CreateDirectory(MeshyDir); int n = 0, all = 0;
            foreach (var f in Directory.GetFiles(InboxDir, "*.glb", SearchOption.AllDirectories))
            {
                if (f.Replace('\\', '/').Contains("/정리/")) continue;   // the drop folder: sorted copies with game names live beside it
                string to = MeshyDir + "/" + Path.GetFileName(f).ToLowerInvariant(); all++;
                if (File.Exists(to) && File.GetLastWriteTimeUtc(f) <= File.GetLastWriteTimeUtc(to)) continue;
                File.Copy(f, to, true); n++;
            }
            if (n > 0) AssetDatabase.Refresh();
            Debug.Log($"[ClayClimb] INBOX {all} models in the inbox, {n} new or changed");
        }
        /// <summary>The body of someone met on the way ("sunja", "junpyo", ...): the models made earlier, brought over from the first prototype.</summary>
        static string Body(string key) => string.IsNullOrEmpty(key) || key == "sunja" ? SunjaGlb : $"Assets/Game/Characters/Npc/npc_{key}.glb";
        /// <summary>A board on a post with the shelter's name.</summary>
        static void ShelterSign(string name, Vector3 at, Material wood, Transform parent)
        {
            if (string.IsNullOrEmpty(name)) return;
            // a weathered plank hung by two ropes from a log frame, the name cut into the wood and filled with pale paint
            var mPlank = ClayKit.Mat("SignPlank", new Color(0.50f, 0.33f, 0.19f), 0.25f, 0.9f);
            var mPost = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f));
            var mRopeS = ClayKit.Mat("Rope", new Color(0.84f, 0.67f, 0.42f), 0.2f, 0f);
            var mMossS = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f);
            var g = new GameObject("ShelterSign").transform; g.SetParent(parent); g.position = at;
            foreach (float sx in new[] { -0.95f, 0.95f })
                ClayKit.Obj("SignPost", ClayKit.RoundedBox(new Vector3(0.16f, 2.0f, 0.16f), 0.07f, 4, 0.03f, 170 + (int)(sx * 3)), mPost, at + new Vector3(sx, 1.0f, 0), Vector3.one, Quaternion.Euler(0, 0, sx * 2.5f), g);
            ClayKit.Obj("SignBeam", ClayKit.RoundedBox(new Vector3(2.3f, 0.15f, 0.15f), 0.07f, 4, 0.03f, 173), mPost, at + Vector3.up * 1.95f, Vector3.one, Quaternion.Euler(0, 0, 1.5f), g);
            ClayKit.Obj("SignMoss", ClayKit.Lump(0.2f, 31), mMossS, at + new Vector3(-0.6f, 2.04f, 0), new Vector3(0.55f, 0.1f, 0.22f), null, g);
            foreach (float sx in new[] { -0.6f, 0.6f })
                ClayKit.Obj("SignRope", ClayKit.RoundedBox(new Vector3(0.035f, 0.3f, 0.035f), 0.015f, 2, 0f, 0), mRopeS, at + new Vector3(sx, 1.75f, 0), Vector3.one, null, g);
            var board = ClayKit.Obj("SignBoard", ClayKit.RoundedBox(new Vector3(1.62f, 0.5f, 0.09f), 0.05f, 4, 0.035f, 171), mPlank, at + Vector3.up * 1.38f, Vector3.one, Quaternion.Euler(0, 0, -1.5f), g);
            var tg = new GameObject("SignWords"); tg.transform.SetParent(board.transform, false); tg.transform.localPosition = new Vector3(0, 0, -0.06f);
            var tm = tg.AddComponent<TextMesh>(); tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 60; tm.characterSize = 0.036f; tm.color = new Color(0.98f, 0.93f, 0.80f); tm.fontStyle = FontStyle.Bold; tm.text = name;
            tm.font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 60); tg.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }
        static bool Has(string asset) => AssetDatabase.LoadAssetAtPath<GameObject>($"{MeshyDir}/{asset}.glb") != null;
        /// <summary>rock_hold_jug → rock_hold_jug_a / _b / _c by turns when those exist, else the plain name.</summary>
        static string Pick(string name, int i)
        {
            int n = 0; while (n < 6 && Has(name + "_" + (char)('a' + n))) n++;
            return n > 0 ? name + "_" + (char)('a' + i % n) : name;
        }
        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }
        /// <summary>If a model with this name came from Meshy it takes the stand-in's place: same spot, same size (fitted to the stand-in's largest side), standing on the same ground.</summary>
        static GameObject Swap(string asset, GameObject standIn, bool onGround = true) => SwapWith($"{MeshyDir}/{asset}.glb", standIn, onGround);
        static GameObject SwapWith(string path, GameObject standIn, bool onGround = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || standIn == null) return standIn;
            Bounds pb = BoundsOf(standIn);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            go.name = standIn.name; go.transform.SetParent(standIn.transform.parent, true);
            Bounds gb = BoundsOf(go); float gs = Mathf.Max(gb.size.x, Mathf.Max(gb.size.y, gb.size.z)), ps = Mathf.Max(pb.size.x, Mathf.Max(pb.size.y, pb.size.z));
            if (gs > 1e-5f) go.transform.localScale *= ps / gs;
            gb = BoundsOf(go); Vector3 shift = pb.center - gb.center; if (onGround) shift.y = pb.min.y - gb.min.y;
            go.transform.position += shift;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            Object.DestroyImmediate(standIn);
            return go;
        }
        /// <summary>Pulls a model's colours toward the scene's soft clay tones (some come out of the generator far too vivid).</summary>
        static void Tone(GameObject go, Color mul)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterial; if (src == null) continue;
                string path = $"Assets/Game/Clay/Tone_{go.name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); } else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
                foreach (var prop in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (m.HasProperty(prop)) m.SetColor(prop, mul);
                EditorUtility.SetDirty(m); r.sharedMaterial = m;
            }
        }
        /// <summary>A model with no stand-in: it appears only once its file is in the inbox. Sized by its longest side, standing on "at".</summary>
        static GameObject Extra(string asset, Vector3 at, float size, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{MeshyDir}/{asset}.glb"); if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            go.name = asset; go.transform.SetParent(parent, true); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Bounds b = BoundsOf(go); float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); if (m > 1e-5f) go.transform.localScale *= size / m;
            b = BoundsOf(go); go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
            return go;
        }
        /// <summary>Someone who only stands there and cheers (the summit).</summary>
        static void Bystander(GameObject root, CharacterParts heroParts, string glb, string name, Vector3 at, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glb); if (prefab == null) return;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            model.name = "Bystander_" + name; model.transform.SetParent(root.transform, true);
            foreach (var legacy in model.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            foreach (var an in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(an);
            var mo = heroParts != null ? heroParts.Get("cheer") : null;
            if (mo != null && mo.clip != null) mo.clip.SampleAnimation(model, mo.start + 0.4f);
            model.transform.position = at; model.transform.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        }
        static void SpawnNpcSpot(GameObject root, ClimbCourse cc, CharacterParts heroParts, string glb, string name, Vector3 at, string[] lines, bool refill = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
            if (prefab == null) { Debug.LogError("[ClayClimb] npc body not found: " + glb); return; }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            model.name = "NpcModel"; model.transform.SetParent(root.transform, true);
            foreach (var legacy in model.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            foreach (var an in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(an);
            var parts = model.AddComponent<CharacterParts>(); parts.characterId = name;
            if (heroParts != null) foreach (var mo in heroParts.motions) parts.motions.Add(new CharacterParts.Motion { action = mo.action, clip = mo.clip, start = mo.start, speed = mo.speed, loop = mo.loop });
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            var go = new GameObject("NpcSpot"); go.transform.SetParent(root.transform); go.transform.position = at;
            var spot = go.AddComponent<NpcSpot>(); spot.course = cc; spot.model = model.transform; spot.parts = parts; spot.npcName = name; cc.npc = spot;
            spot.lines = lines; spot.refill = refill;
            spot.bubble = SpeechBubble(go.transform, new Vector3(-0.55f, 2.55f, 0f), 1f, spot);
        }
        /// <summary>A round clay speech bubble with a tail: who is speaking on top, the words in the middle, the key that goes on at the bottom.</summary>
        static Transform SpeechBubble(Transform parent, Vector3 localPos, float scale, NpcSpot spot)
        {
            // a white, square-cornered talk window with a thin brown frame, a name tab on its top left and a small pointer down to the speaker
            string wPath = ClayKit.Dir + "/TalkWhiteUnlit.mat";
            var mB = AssetDatabase.LoadAssetAtPath<Material>(wPath);
            if (mB == null) { mB = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mB.SetColor("_BaseColor", Color.white); AssetDatabase.CreateAsset(mB, wPath); }
            var mF = ClayKit.Mat("TalkFrame", new Color(0.36f, 0.24f, 0.15f), 0.2f, 0.2f);
            var b = new GameObject("Speech").transform; b.SetParent(parent, false); b.localPosition = localPos;
            ClayKit.Obj("Frame", ClayKit.RoundedBox(new Vector3(4.52f, 1.72f, 0.06f), 0.07f, 3, 0f, 0), mF, b.position + new Vector3(0, 0, 0.03f), Vector3.one, null, b);
            ClayKit.Obj("Body", ClayKit.RoundedBox(new Vector3(4.4f, 1.6f, 0.06f), 0.05f, 3, 0f, 0), mB, b.position, Vector3.one, null, b);
            ClayKit.Obj("NameTab", ClayKit.RoundedBox(new Vector3(1.7f, 0.42f, 0.06f), 0.05f, 3, 0f, 0), mF, b.position + new Vector3(-1.25f, 1.02f, 0.02f), Vector3.one, null, b);
            ClayKit.Obj("Tail", ClayKit.RoundedBox(new Vector3(0.3f, 0.3f, 0.05f), 0.02f, 2, 0f, 0), mF, b.position + new Vector3(0.75f, -0.83f, 0.035f), Vector3.one, Quaternion.Euler(0, 0, 45), b);
            var font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 60);
            TextMesh T(string n, Vector3 at, float size, Color c, FontStyle st)
            {
                var tg = new GameObject(n); tg.transform.SetParent(b, false); tg.transform.localPosition = at;
                var tm = tg.AddComponent<TextMesh>(); tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 60; tm.characterSize = size; tm.color = c; tm.fontStyle = st;
                tm.font = font; tg.GetComponent<MeshRenderer>().sharedMaterial = font.material; return tm;
            }
            spot.nameText = T("Name", new Vector3(-1.25f, 1.02f, -0.08f), 0.03f, Color.white, FontStyle.Bold);
            spot.bubbleText = T("Words", new Vector3(0, 0.05f, -0.05f), 0.041f, new Color(0.16f, 0.1f, 0.05f), FontStyle.Normal);
            spot.hintText = T("Hint", new Vector3(1.55f, -0.6f, -0.05f), 0.026f, new Color(0.45f, 0.4f, 0.34f), FontStyle.Normal);
            b.localScale = Vector3.one * scale;
            return b;
        }
        /// <summary>The lodge at the far end of the rope bridge: Sunja stands at her stall; once the hero has crossed she speaks and sends them up to the first wall.</summary>
        static void LodgeTalk()
        {
            var merchant = GameObject.Find("Merchant"); var climber = Object.FindFirstObjectByType<Climber>();
            if (merchant == null || climber == null) { Debug.LogError("[ClayClimb] lodge talk: no merchant or climber in the bridge scene"); return; }
            var old = GameObject.Find("LodgeTalk"); if (old != null) Object.DestroyImmediate(old);
            var go = new GameObject("LodgeTalk"); go.transform.SetParent(merchant.transform.parent); go.transform.position = merchant.transform.position;
            var spot = go.AddComponent<NpcSpot>(); spot.climber = climber; spot.npcName = "순자 할머니";
            spot.lines = Journey.Places[1].lines; spot.refill = true;
            var mark = merchant.transform.parent.Find("Bubble"); spot.idleMark = mark;
            spot.bubble = SpeechBubble(go.transform, new Vector3(0f, 3.3f, 0f), 1.6f, spot);
            spot.Pose(0f);
        }
        /// <summary>Only the talk at the lodge again (after changing its words or its bubble), and a still of it.</summary>
        public static void LodgeLink() { var sc = EditorSceneManager.OpenScene(ScenePath); LodgeTalk(); EditorSceneManager.SaveScene(sc); Shot("journey_01_lodge_talk", c => { c.x = 32.5f; c.finished = true; }); }
        /// <summary>Plays the whole way by itself in the editor's play mode and writes what happened to D:/Unity/journey_play.log (run without -quit).</summary>
        public static void JourneyPlayTest() => JourneyPlay.Begin();
        static string RaceStage(int n) => $"Assets/Scenes/Race_S{n}.unity";
        /// <summary>Everything the way up needs: models from the inbox, the rope course, the nine walls, the three races, Sunja's talk at the lodge, and the list of scenes in order.</summary>
        public static void BuildJourney()
        {
            ImportInbox();
            // scenes of an older order of the way are not part of it any more
            var keep = new HashSet<string>(); foreach (var pl in Journey.Places) keep.Add(pl.scene);
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(path);
                if (name.Length > 4 && name[0] == 'K' && char.IsDigit(name[1]) && char.IsDigit(name[2]) && name[3] == '_' && !keep.Contains(name)) AssetDatabase.DeleteAsset(path);
            }
            foreach (var pl in Journey.Places)
            {
                if (pl.after) continue;                      // the second visit to a shelter is the same scene
                if (IsTrail(pl)) { BuildTrailScene(pl); continue; }
                if (pl.scene == "ClimbCourse") BuildQuestScene(null, ClimbScene, false, pl);
                else if (pl.stage > 0 || pl.tall > 0) BuildQuestScene(Journey.Spec(pl), "Assets/Scenes/" + pl.scene + ".unity", pl.rival != null, pl);
            }
            var sc = EditorSceneManager.OpenScene(ScenePath); LodgeTalk(); EditorSceneManager.SaveScene(sc);
            var list = new List<EditorBuildSettingsScene>();
            foreach (var pl in Journey.Places) if (!pl.after) list.Add(new EditorBuildSettingsScene("Assets/Scenes/" + pl.scene + ".unity", true));
            EditorBuildSettings.scenes = list.ToArray(); AssetDatabase.SaveAssets();
            JourneyLook(); TrailLook(); OutfitLook();
        }
        /// <summary>A quick look while changing how places are dressed: one big wall and one shelter only, with their stills.</summary>
        public static void JourneySample()
        {
            Journey.Place wall = null, sh = null; int wi = 0, si = 0;
            for (int i = 0; i < Journey.Places.Length; i++) { var pl = Journey.Places[i]; if (wall == null && pl.tall > 0) { wall = pl; wi = i; } if (sh == null && pl.kind == "shelter") { sh = pl; si = i; } }
            BuildQuestScene(Journey.Spec(wall), "Assets/Scenes/" + wall.scene + ".unity", false, wall); BuildTrailScene(sh);
            EditorSceneManager.OpenScene("Assets/Scenes/" + wall.scene + ".unity");
            var cc = Object.FindFirstObjectByType<ClimbCourse>(); cc.sim = new ClimbSim(Journey.Spec(wall));
            var keep = cc.camOffset; float hgt = cc.sim.wallSpec.height * CS;
            cc.sim.Warp(cc.sim.ledgePl >= 0 ? cc.sim.ledgePl : 0, (cc.sim.WALLS[0].x1 + cc.sim.WALLS[0].x2) / 2);
            cc.camOffset = new Vector3(1.5f, 0.5f, -(hgt * 2.4f + 14f)); ClimbShot(cc, "sample_wall_whole", 1200, 1200);
            cc.camOffset = keep; ClimbShot(cc, "sample_wall_ledge"); cc.sim.Warp(0, cc.sim.startX + 60); ClimbShot(cc, "sample_wall_foot");
            cc.sim.Warp(cc.sim.goalPl, cc.sim.goalX + 70); ClimbShot(cc, "sample_wall_top");
            EditorSceneManager.OpenScene("Assets/Scenes/" + sh.scene + ".unity");
            var tg = Object.FindFirstObjectByType<TrailGame>(); var cam = tg.cam.GetComponent<Camera>(); const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int i = 0; i < 2; i++)
            {
                tg.Preview(1f); if (i == 0) { tg.hero.position = tg.startAt; tg.cam.position = tg.startAt + tg.camOffset; tg.cam.rotation = Quaternion.LookRotation(tg.startAt + Vector3.up * tg.camLook - tg.cam.position); }
                if (tg.npc != null) tg.npc.Pose(0f);
                cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(ClimbOut, $"sample_shelter_{i}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            OutfitLook();
            Debug.Log("[ClayClimb] SAMPLE done");
        }
        /// <summary>A still of the hero wearing every prize at once, front and back (to check where they sit).</summary>
        public static void OutfitLook()
        {
            Journey.Place sh = null; foreach (var pl in Journey.Places) if (pl.kind == "shelter") { sh = pl; break; }
            EditorSceneManager.OpenScene("Assets/Scenes/" + sh.scene + ".unity");
            var tg = Object.FindFirstObjectByType<TrailGame>(); var outfit = Object.FindFirstObjectByType<HeroOutfit>(); if (tg == null || outfit == null) return;
            outfit.ShowAll(true);
            var cam = tg.cam.GetComponent<Camera>(); const int w = 900, h = 900;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Directory.CreateDirectory(ClimbOut);
            for (int i = 0; i < 3; i++)
            {
                tg.Preview(0f); tg.hero.position = new Vector3(-5f, 0, 0); tg.hero.rotation = Quaternion.Euler(0, i == 0 ? 160 : i == 1 ? 20 : 90, 0);
                cam.transform.position = tg.hero.position + new Vector3(0.2f, 1.3f, -4.6f); cam.transform.rotation = Quaternion.LookRotation(tg.hero.position + Vector3.up * 0.85f - cam.transform.position);
                cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(ClimbOut, $"outfit_{i}.png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            outfit.ShowAll(false);
            Debug.Log("[ClayClimb] OUTFITLOOK done");
        }
        /// <summary>
        /// A mass of mountain rock: a tall lump standing on "foot" and reaching about h above it, with moss on its head and
        /// (if asked) a tree. Walls, shelters and paths get these around them so they sit in a mountain, not on a stage.
        /// </summary>
        static void Crag(Transform world, Vector3 foot, float w, float h, float d, int seed, System.Func<float> R, bool tree = true)
        {
            var mA = ClayKit.Mat("CliffRock", new Color(0.58f, 0.48f, 0.40f)); var mB = ClayKit.Mat("ClimbCliffDark", new Color(0.47f, 0.38f, 0.32f));
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f); var mGrass = ClayKit.Mat("Grass", new Color(0.42f, 0.60f, 0.22f));
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f)); var mPine = ClayKit.Mat("Pine", new Color(0.26f, 0.55f, 0.27f), 0.38f, 0.4f);
            var leaf = new[] { ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f), ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f) };
            // the body: its middle a third of the way up, so it stands like a tooth with its root in the ground
            ClayKit.Obj("Crag", ClayKit.Lump(0.2f, 500 + seed % 9), seed % 2 == 0 ? mA : mB, foot + Vector3.up * (h * 0.3f), new Vector3(w, h * 1.4f, d), Quaternion.Euler(0, seed * 37, (seed % 5 - 2) * 3), world);
            // a shoulder against it, lower, so the outline is not one egg
            ClayKit.Obj("CragShoulder", ClayKit.Lump(0.2f, 510 + seed % 7), seed % 2 == 0 ? mB : mA, foot + new Vector3((seed % 2 == 0 ? 1 : -1) * w * 0.42f, h * 0.12f, -d * 0.12f), new Vector3(w * 0.7f, h * 0.9f, d * 0.8f), Quaternion.Euler(0, seed * 53, 0), world);
            Vector3 top = foot + Vector3.up * (h * 0.97f);
            ClayKit.Obj("CragMoss", ClayKit.Lump(0.25f, 520 + seed % 7), seed % 3 == 0 ? mGrass : mMoss, top, new Vector3(w * 0.5f, Mathf.Min(0.7f, h * 0.08f), d * 0.5f), Quaternion.Euler(0, seed * 71, 0), world);
            if (!tree) return;
            float th = Mathf.Clamp(w * 0.45f, 1.6f, 3.6f);
            if (seed % 3 == 0) Maple(top - Vector3.up * 0.15f, th, leaf, mTrunk, world, seed * 5, R); else Pine(top - Vector3.up * 0.15f, th, mPine, mTrunk, world);
        }
        /// <summary>Stills of the three places where Sunja speaks.</summary>
        public static void JourneyLook()
        {
            Shot("journey_01_lodge_talk", c => { c.x = 32.5f; c.finished = true; });
            for (int i = 0; i < Journey.Places.Length; i++)
            {
                var pl = Journey.Places[i]; if (pl.kind == "bridge" || IsTrail(pl)) continue;
                bool wall = pl.stage > 0 || pl.tall > 0;
                EditorSceneManager.OpenScene("Assets/Scenes/" + pl.scene + ".unity");
                ClimbCourse cc = null; foreach (var c in Object.FindObjectsByType<ClimbCourse>(FindObjectsSortMode.None)) if (c.rivalOf == null) cc = c;
                cc.sim = wall ? new ClimbSim(Journey.Spec(pl)) : new ClimbSim();
                if (wall)
                {   // the whole wall in its mountain, from far back; then the foot and the top
                    var keep = cc.camOffset; float hgt = cc.sim.wallSpec.height * CS;
                    cc.sim.Warp(cc.sim.ledgePl >= 0 ? cc.sim.ledgePl : 0, (cc.sim.WALLS[0].x1 + cc.sim.WALLS[0].x2) / 2);
                    cc.camOffset = new Vector3(1.5f, 0.5f, -(hgt * 2.4f + 14f)); ClimbShot(cc, $"journey_place{i:00}_whole", 1200, 1200);
                    cc.camOffset = keep; cc.sim.Warp(0, cc.sim.startX + 60); ClimbShot(cc, $"journey_place{i:00}_foot");
                }
                cc.sim.Warp(wall ? cc.sim.goalPl : 6, cc.sim.goalX + (wall ? 70 : 20)); ClimbShot(cc, $"journey_place{i:00}");
            }
            Debug.Log("[ClayClimb] JOURNEYLOOK done");
        }
        static void SpawnRival(GameObject root, ClimbCourse cc, CharacterParts heroParts, string glb, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
            if (prefab == null) { Debug.LogError("[ClayClimb] rival body not found: " + glb); return; }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            model.name = "RivalModel"; model.transform.SetParent(root.transform, true);
            foreach (var legacy in model.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            foreach (var an in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(an);
            var parts = model.AddComponent<CharacterParts>(); parts.characterId = name;
            if (heroParts != null) foreach (var mo in heroParts.motions) parts.motions.Add(new CharacterParts.Motion { action = mo.action, clip = mo.clip, start = mo.start, speed = mo.speed, loop = mo.loop });
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            var go = new GameObject("Rival"); go.transform.SetParent(root.transform);
            var rc = go.AddComponent<ClimbCourse>();
            rc.wallMode = true; rc.wall = cc.wall; rc.tuning = cc.tuning; rc.useKeyboard = false; rc.rivalOf = cc; rc.climberName = name; cc.rival = rc;
            rc.model = model.transform; rc.parts = parts;
            Transform F(string n) => HeroKit.Find(model.transform, n);
            rc.hips = F("Hips");
            rc.armL = F("LeftArm"); rc.foreL = F("LeftForeArm"); rc.handL = F("LeftHand");
            rc.armR = F("RightArm"); rc.foreR = F("RightForeArm"); rc.handR = F("RightHand");
            rc.upLegL = F("LeftUpLeg"); rc.legL = F("LeftLeg"); rc.footL = F("LeftFoot");
            rc.upLegR = F("RightUpLeg"); rc.legR = F("RightLeg"); rc.footR = F("RightFoot");
        }

        static void BuildQuestScene(ClimbSim.WallSpec spec, string scenePath, bool race = false, Journey.Place place = null)
        {
            bool classicScene = spec == null;
            Directory.CreateDirectory(MatDir);
            ClayKit.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rnd = new System.Random(5);
            float R() => (float)rnd.NextDouble();
            Mesh lump(int s, float l = 0.18f) => ClayKit.Lump(l, s);

            var mCliff = ClayKit.Mat("CliffRock", new Color(0.58f, 0.48f, 0.40f));
            var mCliff2 = ClayKit.Mat("ClimbCliffDark", new Color(0.47f, 0.38f, 0.32f));
            var mPanel = ClayKit.Mat("ClimbPanel", new Color(0.72f, 0.64f, 0.55f));
            var mOver = ClayKit.Mat("ClimbOverhang", new Color(0.50f, 0.44f, 0.40f));
            var mTop = ClayKit.Mat("ClimbTop", new Color(0.88f, 0.655f, 0.29f), 0.28f, 0.7f, null, 6f);
            var mGrass = ClayKit.Mat("Grass", new Color(0.42f, 0.60f, 0.22f));
            var mRock = ClayKit.Mat("Rock", new Color(0.62f, 0.61f, 0.60f), 0.3f, 0.35f);
            var mMoss = ClayKit.Mat("Moss", new Color(0.44f, 0.56f, 0.18f), 0.45f, 0.4f);
            var mRiver = ClayKit.WaterMat("River", new Color(0.12f, 0.60f, 0.74f, 0.86f));
            var mRope = ClayKit.Mat("Rope", new Color(0.84f, 0.67f, 0.42f), 0.2f, 0f);
            var mWood = ClayKit.Mat("Wood", new Color(0.52f, 0.32f, 0.18f));
            var mTrunk = ClayKit.Mat("Trunk", new Color(0.42f, 0.28f, 0.18f));
            var mRed = ClayKit.Mat("MapleRed", new Color(0.80f, 0.22f, 0.13f), 0.38f, 0.45f);
            var mOrange = ClayKit.Mat("MapleOrange", new Color(0.94f, 0.45f, 0.13f), 0.38f, 0.45f);
            var mYellow = ClayKit.Mat("MapleYellow", new Color(0.96f, 0.62f, 0.18f), 0.38f, 0.45f);
            var mPine = ClayKit.Mat("Pine", new Color(0.26f, 0.55f, 0.27f), 0.38f, 0.4f);
            var leafMats = new[] { mRed, mOrange, mYellow };
            // holds: colour tells the kind, like the test version
            var mJug = ClayKit.Mat("HoldJug", new Color(0.50f, 0.32f, 0.19f));
            var mCrimp = ClayKit.Mat("HoldCrimp", new Color(0.80f, 0.27f, 0.21f));
            var mSloper = ClayKit.Mat("HoldSloper", new Color(0.55f, 0.42f, 0.70f));
            var mRest = ClayKit.Mat("HoldRest", new Color(0.44f, 0.72f, 0.30f));
            var mCrumble = ClayKit.Mat("HoldCrumble", new Color(0.74f, 0.62f, 0.44f));
            var mCrack = ClayKit.Mat("HoldCrack", new Color(0.20f, 0.14f, 0.09f));
            var mFoot = ClayKit.Mat("HoldFoot", new Color(0.50f, 0.44f, 0.39f));
            var mFlag = ClayKit.Mat("ClimbFlag", new Color(0.91f, 0.36f, 0.16f));

            // ---- light: from the camera's left shoulder so the wall faces are lit and holds throw small shadows
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.91f, 0.78f); sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.8f;
            sun.transform.rotation = Quaternion.Euler(40f, 28f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.76f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.56f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.26f, 0.22f);
            RenderSettings.fog = false;
            RenderSettings.skybox = CreamSky();

            var world = new GameObject("World").transform;
            float G = ClimbCourse.WallGap, ZF = -1.3f, ZB = 9f, ZP = 0.9f;

            // ---- far hills (matte, pale) so the gaps open onto something
            ClayKit.Coat = 0f;
            var mHillA = ClayKit.Mat("ClimbHillA", new Color(0.62f, 0.66f, 0.42f));
            var mHillB = ClayKit.Mat("ClimbHillB", new Color(0.78f, 0.76f, 0.58f));
            var mHillC = ClayKit.Mat("ClimbHillC", new Color(0.88f, 0.82f, 0.68f));
            for (int i = 0; i < 16; i++)
            {
                int layer = i % 3; float z = 24 + layer * 16 + R() * 6;
                float w = 16 + R() * 14 + layer * 8, h = 8 + R() * 9 + layer * 5;
                ClayKit.Obj("Hill", lump(700 + i % 6, 0.12f), layer == 0 ? mHillA : layer == 1 ? mHillB : mHillC,
                    new Vector3(-14 + i * 4.2f + R() * 5, -4 + layer * 1.5f, z), new Vector3(w, h, 12 + layer * 4), Quaternion.Euler(0, R() * 360, 0), world);
            }
            ClayKit.Coat = 0.2f;

            // ---- rock masses (same outline as the tested layout, pushed back and forth in depth)
            if (classicScene)
            {
            CBox("Ground", -700, 1300, 1010, 1750, -7f, G, mCliff, world, 0.25f, 0.03f, 1);
            CBox("GroundBack", -700, 1300, 400, 1750, G, ZB, mCliff, world, 0.25f, 0.03f, 10);
            CBox("Block1", 400, 700, 1010, 1750, G, ZB, mCliff, world, 0.3f, 0.04f, 2);
            CBox("Block2", 1010, 300, 1300, 1750, ZF, ZB, mCliff, world, 0.3f, 0.04f, 3);
            CBox("Block3", 1820, 330, 2080, 1750, ZF, ZB, mCliff, world, 0.3f, 0.04f, 4);
            CBox("Block4", 2080, 1150, 2230, 1750, ZF, ZB, mCliff, world, 0.25f, 0.04f, 5);
            CBox("Block5", 2740, 1150, 3500, 1750, ZF, ZB, mCliff, world, 0.3f, 0.04f, 6);
            CBox("Block6", 2820, 650, 3500, 1160, ZP + G, ZB, mCliff, world, 0.3f, 0.04f, 7);
            CBox("Bed1", 1280, 1420, 1840, 1750, ZF - 4, ZB, mCliff2, world, 0.1f, 0.02f, 8);
            CBox("Bed2", 2210, 1300, 2760, 1750, ZF - 4, ZB, mCliff2, world, 0.1f, 0.02f, 9);
            }
            // strata bands: thin darker layers wrapped around each mass
            void Band(float x1, float x2, float y, float z0, int seed) =>
                CBox("Strata", x1 - 3, y, x2 + 3, y + 16, z0 - 0.04f, ZB, mCliff2, world, 0.08f, 0.03f, seed);
            if (classicScene)
            {
            for (int y = 840; y < 1300; y += 170) Band(1010, 1300, y - 320 + (y % 3) * 20, ZF, y);
            for (int y = 520; y < 1300; y += 190) { Band(1010, 1300, y, ZF, y + 1); Band(1820, 2080, y + 40, ZF, y + 2); }
            Band(2740, 3500, 1230, ZF, 31); Band(2080, 2230, 1240, ZF, 32); Band(400, 1010, 1420, G, 33);
            }
            // tops: ochre soil caps with grass tufts and trees set back from the path
            void Cap(float x1, float x2, float y, float z0, float z1, int seed, float pathZ, bool plants = true, float treeX2 = 1e9f)
            {
                Vector3 a = CW(x1, y, z0), b = CW(x2, y, z1);
                ClayKit.Obj("Cap", ClayKit.RoundedBox(new Vector3(b.x - a.x + 0.12f, 0.2f, b.z - a.z + 0.12f), 0.09f, 4, 0.03f, seed), mTop, new Vector3((a.x + b.x) / 2, a.y - 0.1f, (a.z + b.z) / 2), Vector3.one, null, world);
                if (!plants) return;
                int trees = Mathf.Max(1, Mathf.RoundToInt((b.x - a.x) * 0.45f));
                // nothing may stand in the lane the hero moves in: trees stay well behind it, bushes behind or in front
                float tLo = Mathf.Max(z0 + 0.6f, pathZ + 2.3f), tHi = z1 - 0.8f, txHi = Mathf.Min(b.x - 0.6f, treeX2 * CS);
                if (txHi <= a.x + 0.6f) tHi = tLo;
                float bLo = Mathf.Max(z0 + 0.3f, pathZ + 1.0f), bHi = z1 - 0.5f;
                if (bHi <= bLo) { bLo = z0 + 0.3f; bHi = pathZ - 0.9f; }
                for (int i = 0; i < trees && tHi > tLo; i++)
                {
                    var p = new Vector3(Mathf.Lerp(a.x + 0.6f, txHi, R()), a.y, Mathf.Lerp(tLo, tHi, R()));
                    if (i % 3 == 0) Pine(p, 2.2f + R() * 1.6f, mPine, mTrunk, world); else Maple(p, 2.0f + R() * 1.4f, leafMats, mTrunk, world, seed * 7 + i, R);
                }
                for (int i = 0; i < trees * 3 && bHi > bLo; i++)
                {
                    var p = new Vector3(Mathf.Lerp(a.x + 0.3f, b.x - 0.3f, R()), a.y + 0.05f, Mathf.Lerp(bLo, bHi, R()));
                    if (i % 4 == 0) MossRock(p, 0.3f + R() * 0.35f, mRock, mMoss, world, seed + i);
                    else ClayKit.Obj("Bush", lump(60 + i % 5, 0.25f), i % 2 == 0 ? mGrass : mMoss, p + Vector3.up * 0.12f, new Vector3(0.5f + R() * 0.4f, 0.3f + R() * 0.2f, 0.5f + R() * 0.3f), Quaternion.Euler(0, R() * 360, 0), world);
                }
            }
            if (classicScene)
            {
            Cap(-700, 1010, 1300, -7f, G, 11, 0f, false); Cap(-700, 400, 1300, G, ZB, 18, 0f);
            Cap(400, 1010, 700, G, ZB, 12, ZP, true, 870); Cap(1010, 1300, 300, ZF, ZB, 13, ZP); Cap(1820, 2080, 330, ZF, ZB, 14, ZP);
            Cap(2080, 2230, 1150, ZF, ZB, 15, ZP, true, 0); Cap(2740, 3500, 1150, ZF, ZP + G, 16, ZP); Cap(2820, 3500, 650, ZP + G, ZB, 17, 1.8f);
            }
            // water in the two gaps
            void Water(float x1, float x2, float y, int seed)
            {
                Vector3 a = CW(x1, y, ZF - 4), b = CW(x2, y, ZB);
                var w = ClayKit.Obj("Water", ClayKit.WaterSheet(seed), mRiver, (a + b) * 0.5f, new Vector3(b.x - a.x, 1f, b.z - a.z), null, world);
                w.AddComponent<WaterFlow>().speed = new Vector2(0.01f, -0.08f);
            }
            if (classicScene)
            {
            Water(1290, 1830, 1380, 1); Water(2220, 2750, 1260, 2);
            }

            // ---- climbing faces
            if (classicScene)
            {
            CBox("WallA", 410, 696, 760, 1292, G - 0.05f, G + 0.2f, mPanel, world, 0.05f, 0.02f, 21);
            CBox("WallB", 2820, 646, 3060, 1142, ZP + G - 0.05f, ZP + G + 0.2f, mPanel, world, 0.05f, 0.02f, 22);
            CBox("Overhang", 2816, 770, 3064, 935, ZP + G - 0.11f, ZP + G + 0.2f, mOver, world, 0.05f, 0.04f, 23);
            }

            // ---- the course object
            var root = new GameObject("ClimbCourse");
            var cc = root.AddComponent<ClimbCourse>();
            var sim = classicScene ? new ClimbSim() : new ClimbSim(spec);
            cc.wallMode = !classicScene; cc.wall = spec;
            var windList = new List<Rigidbody>();
            void Col(string n, float x1, float yTop, float x2, float yBot, float z0, float z1)
            {
                Vector3 a = CW(x1, yBot, z0), b = CW(x2, yTop, z1); var go = new GameObject(n); go.transform.SetParent(world); go.transform.position = (a + b) * 0.5f; go.AddComponent<BoxCollider>().size = b - a;
            }
            if (!classicScene)
            {   // one wall: ground in front, the rock mass with the climbing panel, the top with the flag
                float wx1 = sim.WALLS[0].x1, wx2 = sim.WALLS[0].x2, topY = sim.WALLS[0].y1, gx = sim.goalX;
                CBox("Ground", -700, 1300, wx2 + 560, 1750, -7f, G, mCliff, world, 0.25f, 0.03f, 1);
                CBox("GroundBack", -700, 1300, wx1 - 10, 1750, G, ZB, mCliff, world, 0.25f, 0.03f, 10);
                CBox("Block1", wx1 - 10, topY, wx2 + 560, 1750, G, ZB, mCliff, world, 0.3f, 0.04f, 2);
                for (float y = topY + 150; y < 1300; y += 180) Band(wx2 + 6, wx2 + 560, y, G, (int)y);   // beside the climbing panel, never across it
                Cap(-700, wx2 + 560, 1300, -7f, G, 11, 0f, false); Cap(-700, wx1 - 10, 1300, G, ZB, 18, 0f);
                Cap(wx1 - 10, wx2 + 560, topY, G, ZB, 12, ZP, true, wx2 + 60);
                CBox("WallA", wx1, topY - 4, wx2, 1292, G - 0.05f, G + 0.2f, mPanel, world, 0.05f, 0.02f, 21);
                {   // ---- the mountain around the wall: the face is one stretch of a bigger rock, with more of it to the left, to the right, behind and above
                    float hgt = (1300 - topY) * CS, xl = wx1 * CS, xr = (wx2 + 560) * CS;
                    var rr = new System.Random(spec.seed * 31 + 7); float Q() => (float)rr.NextDouble();
                    Crag(world, new Vector3(xl - 2.6f, 0, 5.2f), 6.5f, hgt * 0.78f, 6f, 1, R);
                    Crag(world, new Vector3(xl - 7.5f, 0, 7.4f), 7.5f, hgt * 0.52f, 6.5f, 2, R);
                    Crag(world, new Vector3(xl - 12.5f, 0, 8.8f), 8f, hgt * 0.34f, 7f, 3, R);
                    Crag(world, new Vector3(xl - 5f, 0, 14f), 15f, hgt * 1.1f, 9f, 4, R, false);
                    Crag(world, new Vector3(xr + 3.5f, 0, 6.5f), 9f, hgt * 0.85f, 8f, 5, R);
                    Crag(world, new Vector3(xr + 10f, 0, 9.5f), 10f, hgt * 0.6f, 8f, 6, R);
                    Crag(world, new Vector3(xr - 2.5f, hgt, 9.8f), 8f, 6.5f, 5f, 7, R);
                    Crag(world, new Vector3(xr - 9f, hgt, 11f), 9f, 4.2f, 5f, 8, R);
                    Crag(world, new Vector3(xr + 3f, hgt * 0.5f, 15f), 16f, hgt * 0.95f, 9f, 9, R, false);
                    // boulders break up the straight edges of the climbing face
                    for (float y = topY + 40; y < 1290; y += 95 + Q() * 60)
                        foreach (int side in new[] { 0, 1 })
                        {
                            float ex = side == 0 ? wx1 - 26 - Q() * 14 : wx2 + 26 + Q() * 14, s = 0.55f + Q() * 0.6f;
                            ClayKit.Obj("EdgeRock", lump(540 + (int)(Q() * 8), 0.22f), Q() < 0.5f ? mCliff : mCliff2, CW(ex, y + Q() * 40, G - 0.02f), new Vector3(s, s * (0.9f + Q() * 0.8f), 0.5f), Quaternion.Euler(0, 0, Q() * 360), world);
                        }
                    // the bare face beside it: outcrops, moss and small pines growing out of the cracks
                    int nOut = Mathf.RoundToInt(hgt * 1.3f);
                    for (int i = 0; i < nOut; i++)
                    {
                        float ox = wx2 + 80 + Q() * 460, oy = topY + 70 + Q() * (1300 - topY - 150), s = 0.7f + Q() * 1.3f;
                        var at = CW(ox, oy, G);
                        ClayKit.Obj("Outcrop", lump(550 + i % 9, 0.22f), i % 2 == 0 ? mCliff2 : mCliff, at, new Vector3(s * 1.5f, s, 0.7f), Quaternion.Euler(0, 0, Q() * 40 - 20), world);
                        if (i % 4 == 0) ClayKit.Obj("OutcropMoss", lump(560 + i % 5, 0.25f), mMoss, at + new Vector3(0, s * 0.42f, -0.1f), new Vector3(s * 1.1f, 0.22f, 0.6f), null, world);
                        if (i % 4 == 1) Pine(at + new Vector3(0, s * 0.4f, -0.2f), 1.1f + Q() * 0.8f, mPine, mTrunk, world);
                    }
                }
                if (sim.WALLS[0].hasOver)   // the band that leans out: a darker bulge on the face
                {   // slabs that step further out the higher they are, so the rock hangs over the climber
                    float o0 = sim.WALLS[0].over0, o1 = sim.WALLS[0].over1, sh = (o1 - o0) / 5f;
                    for (int i = 0; i < 5; i++)
                        CBox("Overhang", wx1 - 6 - i, o1 - (i + 1) * sh - 3, wx2 + 6 + i, o1 - i * sh + 3, G - ClimbCourse.OverOut(sim, o1 - (i + 0.5f) * sh), G + 0.2f, mOver, world, 0.07f, 0.04f, 23 + i);
                }
                if (sim.ledgePl >= 0)
                {   // the shelf half way up: a slab of rock sticking out of the face, wide enough to stand on
                    var lp = sim.PL[sim.ledgePl];
                    CBox("Ledge", lp.a - 14, lp.y, lp.b + 14, lp.y + 24, ClimbCourse.LedgeFront, G + 0.1f, mCliff2, world, 0.09f, 0.03f, 71);
                    CBox("LedgeMoss", lp.a - 8, lp.y - 3, lp.b + 8, lp.y + 3, -0.14f, G + 0.05f, mGrass, world, 0.03f, 0.02f, 72);
                }
                CBox("FlagPole", gx + 46, topY - 110, gx + 53, topY, ZP + 0.3f, ZP + 0.38f, mWood, world, 0.03f, 0f, 61);
                // the flag is three strips hinged to the pole and to each other: the physics engine lets the wind fly it
                Rigidbody prev = null; Vector3 f0 = CW(gx + 53, topY - 84, ZP + 0.34f);
                for (int i = 0; i < 3; i++)
                {
                    var seg = ClayKit.Obj("FlagStrip", ClayKit.RoundedBox(new Vector3(0.2f, 0.36f - i * 0.05f, 0.035f), 0.012f, 2, 0.01f, 62 + i), mFlag, f0 + Vector3.right * (0.1f + i * 0.2f), Vector3.one, null, world);
                    seg.AddComponent<BoxCollider>();
                    var rb = seg.AddComponent<Rigidbody>(); rb.mass = 0.04f; rb.useGravity = false; rb.angularDamping = 1.2f; rb.linearDamping = 0.4f;
                    var hj = seg.AddComponent<HingeJoint>(); hj.axis = Vector3.up; hj.anchor = new Vector3(-0.1f, 0, 0); hj.connectedBody = prev; prev = rb;
                    windList.Add(rb);
                }
                // solid ground for whatever falls or rolls: the foot of the wall, its face, the top, the shelf
                Col("ColGround", -700, 1300, wx2 + 560, 1420, -7f, G);
                Col("ColFace", wx1 - 10, topY + 6, wx2 + 560, 1300, G, G + 0.6f);
                Col("ColTop", wx1 - 10, topY, wx2 + 560, topY + 80, G, ZB);
                if (sim.ledgePl >= 0)
                {
                    var lp = sim.PL[sim.ledgePl]; Col("ColLedge", lp.a - 14, lp.y, lp.b + 14, lp.y + 24, ClimbCourse.LedgeFront, G + 0.1f);
                    // pebbles lying on the shelf: the hero kicks them off the edge
                    for (int i = 0; i < 4; i++)
                    {
                        float px = Mathf.Lerp(lp.a + 30, lp.b - 30, (i + 0.5f) / 4f);
                        var pb = ClayKit.Obj("LoosePebble", lump(140 + i, 0.2f), mRock, CW(px, lp.y, -0.02f + (i % 2) * 0.12f) + Vector3.up * 0.06f, new Vector3(0.11f, 0.08f, 0.1f) * (1f + (i % 3) * 0.25f), null, world);
                        pb.AddComponent<SphereCollider>(); pb.AddComponent<Rigidbody>().mass = 0.2f;
                    }
                }
            }
            var holdRoot = new GameObject("Holds").transform; holdRoot.SetParent(world);
            cc.holds = new Transform[sim.HOLDS.Count];
            for (int i = 0; i < sim.HOLDS.Count; i++)
            {
                var h = sim.HOLDS[i]; float fz = (h.x < 1500 ? G : ZP + G) - (h.x > 2800 && h.y > 770 && h.y < 935 ? 0.11f : 0.05f);
                if (!classicScene) fz -= ClimbCourse.OverOut(sim, h.y);
                if (sim.ledgePl >= 0 && h.t == ClimbSim.HT.Top && Mathf.Abs(h.y - sim.PL[sim.ledgePl].y) < 20) fz = ClimbCourse.LedgeFront - 0.02f;   // on the lip of the shelf
                float r = h.t == ClimbSim.HT.Crimp ? 6 : h.t == ClimbSim.HT.Rest ? 11 : h.t == ClimbSim.HT.Sloper ? 12 : 9;
                Material mm = h.t == ClimbSim.HT.Crimp ? mCrimp : h.t == ClimbSim.HT.Rest ? mRest : h.t == ClimbSim.HT.Sloper ? mSloper : h.t == ClimbSim.HT.Crumble ? mCrumble : h.t == ClimbSim.HT.Top ? mGrass : h.t == ClimbSim.HT.Foot ? mFoot : mJug;
                Vector3 sc = h.t == ClimbSim.HT.Foot ? new Vector3(16 * CS, 8 * CS, 0.1f) : new Vector3(2 * (r + 3) * CS, 2 * (h.t == ClimbSim.HT.Sloper ? 7 : r) * CS, h.t == ClimbSim.HT.Crimp ? 0.1f : 0.17f);
                var go = ClayKit.Obj("Hold_" + h.t, lump(300 + i % 7, 0.14f), mm, CW(h.x, h.y, fz), sc, Quaternion.Euler(0, 0, (i * 37 % 40) - 20), holdRoot);
                if (h.t == ClimbSim.HT.Crumble)
                    ClayKit.Obj("Crack", ClayKit.RoundedBox(new Vector3(0.02f, 0.14f, 0.02f), 0.008f, 2, 0f, 0), mCrack, CW(h.x, h.y, fz - 0.085f), Vector3.one, Quaternion.Euler(0, 0, 35), null).transform.SetParent(go.transform, true);
                go = Swap(Pick("rock_hold_" + h.t.ToString().ToLowerInvariant(), i), go, false);
                cc.holds[i] = go.transform;
            }

            // ---- ropes and what they hang from
            if (classicScene)
            {
            cc.rope0 = CRope("Rope0", mRope, world); cc.rope1 = CRope("SwingRope", mRope, world);
            Transform[] Pieces(string name, int count) { var arr = new Transform[count]; for (int i = 0; i < count; i++) arr[i] = CRope(name, mRope, world); return arr; }
            cc.rope0Segs = Pieces("Rope0Piece", 16); cc.rope1Segs = Pieces("SwingRopePiece", 18); cc.rapSegs = Pieces("RappelRopePiece", 40);
            }
            const string tunePath = "Assets/Game/ClimbTuning.asset";
            var tune = AssetDatabase.LoadAssetAtPath<ClimbTuning>(tunePath);
            if (tune == null) { tune = ScriptableObject.CreateInstance<ClimbTuning>(); AssetDatabase.CreateAsset(tune, tunePath); }
            cc.tuning = tune;
            if (classicScene)
            {
            cc.rapTop = CRope("RappelRopeTop", mRope, world); cc.rapBottom = CRope("RappelRopeBottom", mRope, world);
            // beam for the wind-blown rope
            CBox("Beam", 950, 280, 1030, 292, ZP - 0.07f, ZP + 0.07f, mWood, world, 0.04f, 0.01f, 41);
            // leaning tree over the swing gap: trunk up from the cliff top, bough out to the rope
            {
                Vector3 p0 = CW(1270, 300, 2.3f), p1 = CW(1300, 150, 2.0f), p2 = CW(1420, 14, 1.65f), p3 = CW(1590, 26, 1.55f);
                Vector3 prev = p0;
                for (int i = 1; i <= 10; i++)
                {
                    float t = i / 10f; Vector3 q = t < 0.35f ? Vector3.Lerp(p0, p1, t / 0.35f) : Bez(p1, p2, p3, (t - 0.35f) / 0.65f);
                    CSeg(CRope("Bough", mTrunk, world), prev, q, Mathf.Lerp(0.42f, 0.2f, t)); prev = q;
                }
                for (int i = 0; i < 16; i++)
                {
                    Vector3 c = Vector3.Lerp(p2, p3, R()) + new Vector3((R() - 0.5f) * 2.2f, 0.5f + R() * 1.1f, 1.3f + R() * 1.5f);
                    ClayKit.Obj("Leaf", lump(80 + i % 6, 0.3f), leafMats[i % 3], c, Vector3.one * (0.9f + R() * 0.9f), Quaternion.Euler(R() * 360, R() * 360, 0), world);
                }
                // the bough passes behind the hero's lane; a short side branch carries the rope out to it
                CSeg(CRope("BoughArm", mTrunk, world), CW(1500, 18, 1.6f), CW(1500, 38, ZP - 0.05f), 0.16f);
                ClayKit.Obj("Knot", lump(3, 0.1f), mRope, CW(1500, 40, ZP), Vector3.one * 0.16f, null, world);
            }
            // rappel: anchor tree and the rocks sticking out of the face
            Maple(CW(2040, 330, 3.1f), 2.7f, leafMats, mTrunk, world, 91, R);
            ClayKit.Obj("Sling", lump(4, 0.1f), mRope, CW(ClimbSim.RAP_X - 6, ClimbSim.RAP_Y1 - 6, ZP), Vector3.one * 0.16f, null, world);
            foreach (var rk in sim.ROCKS)
                ClayKit.Obj("RappelRock", lump(210 + (int)rk.p % 5, 0.16f), mRock, CW(ClimbSim.RAP_X + rk.p * 0.42f, rk.y, ZP), new Vector3(rk.p * CS * 1.2f, rk.h * 2 * CS, 1.5f), Quaternion.Euler(0, 0, -12), world);
            // traverse rope with a post at each end
            {
                Vector3 prev = CW(ClimbSim.TR_X1, ClimbSim.RopeY(ClimbSim.TR_X1), ZP);
                cc.travSegs = new Transform[26];
                for (int i = 1; i <= 26; i++) { float x = Mathf.Lerp(ClimbSim.TR_X1, ClimbSim.TR_X2, i / 26f); var q = CW(x, ClimbSim.RopeY(x), ZP); cc.travSegs[i - 1] = CRope("TravRope", mRope, world); CSeg(cc.travSegs[i - 1], prev, q, 0.07f); prev = q; }
                CBox("PostA", 2226, 1026, 2242, 1150, ZP + 0.1f, ZP + 0.26f, mWood, world, 0.05f, 0.01f, 51);
                CBox("PostB", 2738, 1026, 2754, 1150, ZP + 0.1f, ZP + 0.26f, mWood, world, 0.05f, 0.01f, 52);
            }
            // summit flag
            CBox("FlagPole", 3196, 540, 3203, 650, 1.8f + 0.3f, 1.8f + 0.38f, mWood, world, 0.03f, 0f, 61);
            ClayKit.Obj("Flag", ClayKit.RoundedBox(new Vector3(0.6f, 0.36f, 0.04f), 0.015f, 2, 0.02f, 62), mFlag, CW(3230, 566, 2.14f), Vector3.one, Quaternion.Euler(0, 0, -4), world);
            }
            // start sign
            Signpost(CW(60, 1300, -0.9f), mWood, world);

            // ---- hero
            var model = HeroKit.SpawnModel(out var parts);
            if (model != null)
            {
                model.transform.SetParent(root.transform, true);
                cc.model = model.transform; cc.parts = parts;
                Transform F(string n) => HeroKit.Find(model.transform, n);
                cc.hips = F("Hips");
                cc.armL = F("LeftArm"); cc.foreL = F("LeftForeArm"); cc.handL = F("LeftHand");
                cc.armR = F("RightArm"); cc.foreR = F("RightForeArm"); cc.handR = F("RightHand");
                cc.upLegL = F("LeftUpLeg"); cc.legL = F("LeftLeg"); cc.footL = F("LeftFoot");
                cc.upLegR = F("RightUpLeg"); cc.legR = F("RightLeg"); cc.footR = F("RightFoot");
            }

            // ---- hand markers
            string lmPath = ClayKit.Dir + "/ClimbMarker.mat";
            var lineMat = AssetDatabase.LoadAssetAtPath<Material>(lmPath);
            if (lineMat == null) { lineMat = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(lineMat, lmPath); }
            LineRenderer Ring(string name)
            {
                var g = new GameObject(name); g.transform.SetParent(root.transform);
                var lr = g.AddComponent<LineRenderer>(); lr.sharedMaterial = lineMat; lr.positionCount = 25; lr.useWorldSpace = true;
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.widthMultiplier = 0.03f; lr.numCapVertices = 2; return lr;
            }
            cc.cursorL = Ring("CursorL"); cc.cursorR = Ring("CursorR");

            // ---- post processing and camera (side view, a little above and to the left for depth)
            var volGo = new GameObject("PostFX");
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ClayKit.Dir + "/ClayPostStage.asset") ?? ClayKit.PostProfile("ClayPostStage", false);
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f; cam.nearClipPlane = 1f; cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.Skybox; cam.backgroundColor = new Color(0.961f, 0.902f, 0.784f);
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.None; cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            cc.cam = camGo.transform;
            cc.sim = sim;
            if (race) { SpawnRival(root, cc, parts, Body(place != null ? place.rivalBody : null), place != null && place.rival != null ? place.rival : "순자 할머니"); cc.rival.Pose(0f); }
            else if (classicScene && place != null && place.npc != null)
            {   // the end of the rope course: whoever keeps the shelter there
                SpawnNpcSpot(root, cc, parts, Body(place.npcBody), place.npc, CW(3232, 650, ZP + G + 1.0f), place.lines, place.shelter != null);
                ShelterSign(place.shelter, CW(3100, 650, ZP + G + 1.7f), mWood, world);
                cc.npc.Pose(0f);
            }
            else if (spec != null && spec.stage > 0)
            {   // the top of a wall is a place to stop: someone waits there, and where the difficulty changes there is a shelter
                float ty = sim.PL[sim.goalPl].y, nx = sim.goalX + 170;
                bool shelter = place != null && place.shelter != null, summit = place != null && place.summit;
                if (place != null && place.npc != null) SpawnNpcSpot(root, cc, parts, Body(place.npcBody), place.npc, CW(nx, ty, ZP + 0.15f), place.lines, shelter);
                // a log to sit on
                var bench = ClayKit.Obj("Bench", ClayKit.RoundedBox(new Vector3(1.1f, 0.22f, 0.3f), 0.1f, 4, 0.03f, 81), mWood, CW(nx + 150, ty, ZP + 1.3f) + Vector3.up * 0.2f, Vector3.one, Quaternion.Euler(0, 12, 0), world);
                foreach (float bx in new[] { -0.4f, 0.4f }) ClayKit.Obj("BenchLeg", ClayKit.RoundedBox(new Vector3(0.14f, 0.2f, 0.24f), 0.05f, 3, 0.02f, 82), mWood, new Vector3(bx, -0.12f, 0), Vector3.one, null, null).transform.SetParent(bench.transform, false);
                bench = Swap("place_summit_bench", bench);
                // things that only exist as finished models: they show up when their files arrive
                Extra("bg_bird", BoundsOf(bench).center + Vector3.up * (BoundsOf(bench).extents.y - 0.02f) + Vector3.right * 0.3f, 0.22f, 200, world);
                if (!shelter && !summit) Extra("place_summit_sign", CW(nx - 300, ty, ZP + 2.2f), 1.5f, 160, world);
                for (int i = 0; i < 4; i++) Extra(i % 2 == 0 ? "bg_bush_a" : "bg_grass_tuft", CW(nx - 210 + i * 150, ty, ZP + 3.6f + (i % 3) * 0.5f), i % 2 == 0 ? 0.8f : 0.5f, i * 70, world);
                float gy = 1300;   // the valley floor
                Extra("bg_peak_rocky", CW(1500, gy, 60), 46f, 200, world);
                Extra("bg_hill_forest", CW(-250, gy, 34), 24f, 30, world);
                Tone(Extra("bg_ridge_far", CW(700, gy, 95), 120f, 180, world), new Color(0.70f, 0.78f, 0.95f));
                Extra("bg_waterfall", CW(1050, gy, 20), 11f, 200, world);
                Extra("bg_cloud_a", CW(250, ty - 260, 40), 9f, 180, world); Extra("bg_cloud_a", CW(1250, ty - 120, 55), 12f, 170, world);
                // a pile of wishing stones right in the hero's way: each stone is a loose body, so walking into it knocks it over
                Vector3 cairnAt = CW(sim.goalX - 78, ty, ZP + 0.02f);
                if (Has("rock_cairn"))
                {
                    var ph = ClayKit.Obj("Cairn", lump(90, 0.2f), mRock, cairnAt + Vector3.up * 0.36f, new Vector3(0.42f, 0.72f, 0.36f), null, world);
                    var cg = Swap("rock_cairn", ph); cg.AddComponent<BoxCollider>(); cg.AddComponent<Rigidbody>().mass = 1.2f;
                }
                else for (int i = 0; i < 5; i++)
                {
                    var st = ClayKit.Obj("Cairn", lump(90 + i, 0.2f), mRock, cairnAt + Vector3.up * (0.085f + i * 0.145f), new Vector3(0.42f - i * 0.065f, 0.16f, 0.36f - i * 0.055f), Quaternion.Euler(0, i * 47, 0), world);
                    st.AddComponent<BoxCollider>().size = new Vector3(0.8f, 0.8f, 0.8f);
                    var rb = st.AddComponent<Rigidbody>(); rb.mass = 0.5f - i * 0.07f; rb.angularDamping = 0.6f;
                }
                if (shelter)
                {   // the big shelter: a lodge with lit windows, stone lanterns and a fire. Out of hearts brings the climber back here.
                    var mStone = ClayKit.Mat("Stone", new Color(0.66f, 0.66f, 0.68f), 0.22f);
                    var mLamp = ClayKit.Mat("LanternGlow", new Color(1f, 0.85f, 0.55f), 0.4f, 0f, new Color(2.6f, 1.6f, 0.6f));
                    var mFire = ClayKit.Mat("Campfire", new Color(1f, 0.55f, 0.15f), 0.4f, 0f, new Color(3.2f, 1.3f, 0.3f));
                    // every shelter looks a little different: a lodge or an open pavilion, and a stall where the keeper sells something
                    bool pavilion = place.npcBody == "fairy" || place.npcBody == "manager_kang" || place.npcBody == "goblin";
                    Cabin(CW(nx + 110, ty, ZP + 4.2f), mWood, mTrunk, mLamp, world);
                    var lodge = world.Find("Cabin").gameObject;
                    if (pavilion) lodge = SwapWith("Assets/Game/Props/Env/env_pavilion.glb", lodge);
                    lodge = Swap(pavilion ? "place_shelter_pavilion" : "place_shelter_lodge", lodge);
                    if (!pavilion && Has("place_shelter_lodge")) Tone(lodge, new Color(0.62f, 0.72f, 0.86f));
                    if (place.npcBody == "deokman" || place.npcBody == "bongsoon") Swap("place_shelter_stall", Stall(CW(nx + 20, ty, ZP + 2.0f), world, 0.9f).gameObject);
                    if (place.npcBody == "deokman") Extra("place_water_spring", CW(nx - 170, ty, ZP + 2.5f), 1.3f, 200, world);
                    else Extra("place_shelter_table", CW(nx - 170, ty, ZP + 2.5f), 1.3f, 190, world);
                    ShelterSign(place.shelter, CW(nx - 330, ty, ZP + 2.3f), mWood, world);
                    foreach (int sgn in new[] { 1, -1 })
                    {
                        Vector3 lp = CW(nx + 110, ty, ZP + 2.6f) + Vector3.right * sgn * 1.3f;
                        Lantern(lp, mStone, mLamp, world);
                        if (Has("place_shelter_lantern"))
                        {
                            var lg = Swap("place_shelter_lantern", world.GetChild(world.childCount - 1).gameObject);
                            var ll = new GameObject("Light").AddComponent<Light>(); ll.transform.SetParent(lg.transform); ll.transform.position = lp + Vector3.up * 0.64f;
                            ll.type = LightType.Point; ll.color = new Color(1f, 0.72f, 0.4f); ll.range = 2.5f; ll.intensity = 0.9f; ll.shadows = LightShadows.None;
                        }
                    }
                    var fire = new GameObject("CampfireGroup").transform; fire.SetParent(world); Vector3 fp = CW(nx + 270, ty, ZP + 2.2f); fire.position = fp;
                    for (int i = 0; i < 6; i++) ClayKit.Obj("FireStone", lump(120 + i, 0.2f), mRock, fp + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 0.3f + Vector3.up * 0.05f, Vector3.one * 0.17f, null, fire);
                    for (int i = 0; i < 3; i++) ClayKit.Obj("FireLog", ClayKit.RoundedBox(new Vector3(0.42f, 0.09f, 0.09f), 0.04f, 3, 0.02f, 130 + i), mTrunk, fp + Vector3.up * 0.1f, Vector3.one, Quaternion.Euler(0, i * 60, 12), fire);
                    ClayKit.Obj("Flame", lump(126, 0.3f), mFire, fp + Vector3.up * 0.3f, new Vector3(0.24f, 0.42f, 0.24f), null, fire);
                    ClayKit.Obj("Flame", lump(127, 0.3f), mFire, fp + new Vector3(0.07f, 0.2f, -0.05f), new Vector3(0.16f, 0.26f, 0.16f), null, fire);
                    Swap("place_shelter_campfire", fire.gameObject);
                    // a lantern hanging from a post on a short chain: it swings by itself when the wind comes
                    Vector3 post = CW(nx - 250, ty, ZP + 1.7f);
                    ClayKit.Obj("LampPost", ClayKit.RoundedBox(new Vector3(0.1f, 1.9f, 0.1f), 0.04f, 3, 0.02f, 150), mWood, post + Vector3.up * 0.95f, Vector3.one, null, world);
                    ClayKit.Obj("LampArm", ClayKit.RoundedBox(new Vector3(0.6f, 0.08f, 0.08f), 0.03f, 3, 0.02f, 151), mWood, post + new Vector3(0.25f, 1.85f, 0), Vector3.one, null, world);
                    Rigidbody up = null; Vector3 hp = post + new Vector3(0.5f, 1.8f, 0);
                    for (int i = 0; i < 2; i++)
                    {
                        var link = i == 0 ? ClayKit.Obj("LampChain", ClayKit.RoundedBox(new Vector3(0.03f, 0.3f, 0.03f), 0.012f, 2, 0f, 152), mTrunk, hp + Vector3.down * 0.15f, Vector3.one, null, world)
                                          : ClayKit.Obj("HangingLamp", ClayKit.RoundedBox(new Vector3(0.24f, 0.3f, 0.24f), 0.07f, 4, 0.02f, 153), mLamp, hp + Vector3.down * 0.45f, Vector3.one, null, world);
                        link.AddComponent<BoxCollider>();
                        var rb = link.AddComponent<Rigidbody>(); rb.mass = i == 0 ? 0.05f : 0.3f; rb.angularDamping = 0.3f; rb.linearDamping = 0.1f;
                        var hj = link.AddComponent<HingeJoint>(); hj.axis = Vector3.forward; hj.anchor = new Vector3(0, 0.15f, 0); hj.connectedBody = up; up = rb;
                        if (i == 1) { ClayKit.Obj("LampRoof", ClayKit.RoundedBox(new Vector3(0.32f, 0.07f, 0.32f), 0.03f, 3, 0.02f, 154), mTrunk, new Vector3(0, 0.17f, 0), Vector3.one, null, null).transform.SetParent(link.transform, false); windList.Add(rb); }
                    }
                }
                if (summit)
                {   // the summit: a tall stone to stand by, and the people met on the way come up to cheer
                    var mStone = ClayKit.Mat("Stone", new Color(0.66f, 0.66f, 0.68f), 0.22f);
                    var stone = ClayKit.Obj("SummitStone", ClayKit.RoundedBox(new Vector3(0.7f, 1.7f, 0.4f), 0.18f, 5, 0.05f, 160), mStone, CW(nx + 10, ty, ZP + 2.7f) + Vector3.up * 0.85f, Vector3.one, Quaternion.Euler(0, 0, 3), world);
                    ClayKit.Obj("SummitStoneFoot", lump(161, 0.2f), mRock, CW(nx + 10, ty, ZP + 2.7f) + Vector3.up * 0.1f, new Vector3(1.1f, 0.3f, 0.8f), null, world);
                    Swap("place_summit_stone", stone);
                    string[] crowd = { "sunja", "junpyo", "rescue_kang", "bongsoon", "doto" };
                    for (int i = 0; i < crowd.Length; i++) Bystander(root, parts, Body(crowd[i]), crowd[i], CW(nx + 70 + i * 42, ty, ZP + 0.5f + (i % 2) * 0.9f), 205f + i * 6f);
                }
                if (cc.npc != null) cc.npc.Pose(0f);
            }
            cc.windBodies = windList.ToArray();
            cc.Pose(0f);
            cc.ClearRopes();      // the rope physics bodies are made when the scene runs, not saved in it

            EditorSceneManager.SaveScene(scene, scenePath);
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == scenePath)) list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[ClayClimb] Climb course built: {scenePath} holds={sim.HOLDS.Count}");
        }

        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, float t) => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

        [MenuItem("ClayClimb/6. Open climb course")]
        public static void OpenClimb() => EditorSceneManager.OpenScene(ClimbScene);

        static void ClimbShot(ClimbCourse cc, string name, int w = 1600, int h = 900)
        {
            Directory.CreateDirectory(ClimbOut);
            cc.Pose(0f);
            var cam = cc.cam.GetComponent<Camera>();
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(ClimbOut, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        /// <summary>The test player runs the whole course with the seven keys; the log says where it lost hearts.</summary>
        [MenuItem("ClayClimb/7. Run climb auto test")]
        public static void ClimbTest()
        {
            Directory.CreateDirectory(ClimbOut);
            var sb = new System.Text.StringBuilder();
            float[] xs = { 0, 500, 1100, 1900, 2100, 2800 };
            string[] names = { "전체 (출발→정상)", "밧줄", "그네", "하강", "줄 건너기", "오버행 암벽" };
            for (int i = 0; i < 6; i++)
            {
                var m = new ClimbSim(); if (i > 0) m.Warp(i, xs[i]);
                var bot = new ClimbBot(m); const float dt = 1f / 120f; string last = ""; var log = new System.Text.StringBuilder();
                for (int f = 0; f < 120 * (i == 0 ? 600 : 150) && !m.done; f++)
                {
                    m.Step(dt, bot.Keys(dt));
                    if (m.msg != last) { last = m.msg; log.AppendLine($"    {m.t,6:0.0}s x={m.B.x,5:0} y={m.B.y,5:0} hearts={m.hearts} | {m.msg}"); }
                    if (i > 0 && m.s == ClimbSim.S.Ground && m.pl > i) break;
                }
                bool ok = i == 0 ? m.done : m.pl > i || m.done;
                sb.AppendLine($"[{names[i]}] passed={ok} time={m.t:0.0}s heartsLeft={m.hearts} hurts={m.hurts} restarts={m.restarts} grabs={m.grabs} misses={m.misses}");
                if (i == 0) sb.Append(log);
            }
            File.WriteAllText(Path.Combine(ClimbOut, "climb_autotest.txt"), sb.ToString());
            Debug.Log("[ClayClimb] CLIMBTEST " + sb.ToString().Split((char)10)[0]);
        }

        /// <summary>Plays the test run in the scene and renders it (30 fps frames + a still per section).</summary>
        public static void ClimbRecord()
        {
            string dir = "D:/Unity/video_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir); Directory.CreateDirectory(ClimbOut);
            // CLIMB_LEVEL=1..3 records that wall quest instead of the full course
            int level; int.TryParse(System.Environment.GetEnvironmentVariable("CLIMB_LEVEL"), out level);
            // CLIMB_RACE=1 records the race on that level's wall
            bool race = System.Environment.GetEnvironmentVariable("CLIMB_RACE") == "1"; if (race && level == 0) level = 1;
            // CLIMB_STAGE=1..9 records that wall stage
            int stage; int.TryParse(System.Environment.GetEnvironmentVariable("CLIMB_STAGE"), out stage);
            EditorSceneManager.OpenScene(stage > 0 ? StageScene(stage) : race ? RaceScene(level) : level > 0 ? WallScene(level) : ClimbScene);
            ClimbCourse cc = null; foreach (var c in Object.FindObjectsByType<ClimbCourse>(FindObjectsSortMode.None)) if (c.rivalOf == null) cc = c;
            var m = cc.sim = stage > 0 ? new ClimbSim(ClimbSim.WallSpec.Stage(stage)) : level > 0 ? new ClimbSim(ClimbSim.WallSpec.Level(level)) : new ClimbSim();
            var rv = race ? cc.rival : null; ClimbSim rm = null;
            if (rv != null) { rv.sim = null; rm = rv.Sim; }
            // CLIMB_FROM=1..5 records from that section only (quick looks while tuning)
            int from; int.TryParse(System.Environment.GetEnvironmentVariable("CLIMB_FROM"), out from);
            if (from > 0) m.Warp(from, new float[] { 0, 500, 1100, 1900, 2100, 2800 }[from]);
            var bot = new ClimbBot(m); if (race) bot.laneX = 620;
            var cam = cc.cam.GetComponent<Camera>();
            var waters = Object.FindObjectsByType<WaterFlow>(FindObjectsSortMode.None);
            const float dt = 1f / 120f; const int W = 1280, H = 720;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var stills = new System.Collections.Generic.HashSet<string>();
            void Still(string name) { if (!stills.Add(name)) return; cam.targetTexture = null; ClimbShot(cc, name); }
            int frame = 0, endHold = 0; cc.Pose(0f); if (rv != null) rv.Pose(0f);
            for (int f = 0; f < 120 * 240 && endHold < 60; f++)
            {
                m.Step(dt, bot.Keys(dt));
                if (rm != null) { if (!rm.done) rm.Step(dt, rv.BrainKeys(dt)); if (cc.raceWinner == 0) { cc.raceWinner = m.done ? 1 : rm.done ? 2 : 0; if (cc.raceWinner == 2) m.LoseRace(rv.climberName); } }
                if (rm != null ? m.done && rm.done : m.done) endHold++;
                if (from > 0 && m.s == ClimbSim.S.Ground && m.pl > from) endHold++;
                if (f % 4 != 3) continue;
                cc.Pose(1f / 30f); if (rv != null) rv.Pose(1f / 30f);
                foreach (var wf in waters) wf.GetComponent<Renderer>().sharedMaterial.SetTextureOffset("_BaseMap", wf.speed * m.t);
                cam.targetTexture = rt; cam.Render(); if (frame == 0) cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                File.WriteAllBytes($"{dir}/f_{frame:00000}.jpg", tex.EncodeToJPG(90)); frame++;
                int n = m.NGrab();
                if (m.s == ClimbSim.S.Climb)
                {
                    if (m.B.x < 800 && n == 2 && m.B.y < 1080 && m.feet.Count > 0) Still("play_01_wall");
                    if (m.B.x < 800 && n == 1 && m.B.y < 950) Still("play_02_wall_reach");
                    if (m.HeldRope(0) && m.B.y < 560) Still("play_03_wind_rope");
                    if (m.HeldRope(1) && m.B.x > 1600 && m.v.x > 0) Still("play_04_swing");
                    if (m.OnRopeKind() == ClimbSim.GK.Trav && m.B.x > 2450 && n == 2) Still("play_06_traverse");
                    if (m.B.x > 2800 && n == 2 && m.B.y < 1060) Still("play_07_wall_b");
                    if (m.B.x > 2800 && n == 0 && m.B.y < 900) Still("play_08_jump");
                }
                if (m.s == ClimbSim.S.Rappel && m.rap.out_ > 40) Still("play_05_rappel");
                if (m.done && endHold > 30) Still("play_09_summit");
            }
            foreach (var wf in waters) wf.GetComponent<Renderer>().sharedMaterial.SetTextureOffset("_BaseMap", Vector2.zero);
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Debug.Log($"[ClayClimb] CLIMBVIDEO frames={frame} done={m.done} time={m.t:0.0} hearts={m.hearts}" + (rm != null ? $" rival done={rm.done} time={rm.t:0.0} hurts={rm.hurts} winner={cc.raceWinner}" : ""));
        }

        /// <summary>Stills of the empty course from a few spots (no play), to check the look.</summary>
        public static void ClimbLook()
        {
            EditorSceneManager.OpenScene(ClimbScene);
            var cc = Object.FindFirstObjectByType<ClimbCourse>();
            cc.sim = new ClimbSim();
            ClimbShot(cc, "look_01_start");
            var keep = cc.camOffset;
            foreach (var (pl, x, n) in new[] { (1, 900f, "look_02_rope"), (2, 1280f, "look_03_swing"), (3, 2050f, "look_04_rappel"), (4, 2200f, "look_05_traverse"), (5, 2940f, "look_06_overhang"), (6, 3100f, "look_07_summit") })
            { cc.sim.Warp(pl, x); ClimbShot(cc, n); }
            cc.sim.Warp(3, 1900f); cc.camOffset = new Vector3(-3f, -2f, -62f); ClimbShot(cc, "look_00_whole", 2400, 900);
            cc.camOffset = keep;
            Debug.Log("[ClayClimb] climb look shots saved to " + ClimbOut);
        }
        /// <summary>A still of the place at the top of stage 1 with the hero walking up to whoever waits there.</summary>
        public static void NpcLook()
        {
            EditorSceneManager.OpenScene(StageScene(1));
            var cc = Object.FindFirstObjectByType<ClimbCourse>(); cc.sim = new ClimbSim(ClimbSim.WallSpec.Stage(1));
            cc.sim.Warp(cc.sim.goalPl, cc.sim.goalX + 70); ClimbShot(cc, "npc_spot_top");
            Debug.Log("[ClayClimb] NPCLOOK done");
        }
    }
}
