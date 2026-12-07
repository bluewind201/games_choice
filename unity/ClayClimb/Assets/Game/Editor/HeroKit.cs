using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Assembles a character from its parts as listed in a manifest (hero_female.json):
    /// Body (mesh + skeleton), Motions (one clip per game action) and Equipment (props on slots).
    /// To change a motion or add equipment, edit the manifest and rebuild; nothing else changes.
    /// </summary>
    public static class HeroKit
    {
        public const string FemaleRoot = "Assets/Game/Characters/HeroFemale";
        public static string Root = FemaleRoot;
        static string ManifestPath => Root + "/" + Path.GetFileName(Root).Replace("HeroFemale", "hero_female") + ".json";

        [System.Serializable] public class MotionDef { public string action, source, clip, note, legs; public bool loop, inPlace; public float speed = 1f, start; }
        [System.Serializable] public class SlotDef { public string slot, bone; }
        [System.Serializable] public class EquipDef { public string id, slot, prefab; public float[] pos, rot; public float scale = 0.3f; public bool equipped; }
        [System.Serializable] public class Manifest { public string id, body, defaultAction; public MotionDef[] motions; public SlotDef[] slots; public EquipDef[] equipment; }

        public static Manifest Load() => JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));

        static string Key(string s) => new string((s ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

        public static string ClipPath(string action) => $"{Root}/Motions/{action}.anim";
        public static AnimationClip Clip(string action) => AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(action));

        /// <summary>Copies each motion out of its source GLB as its own .anim and builds one state per action.</summary>
        static readonly System.Collections.Generic.Dictionary<string, AnimatorController> built = new System.Collections.Generic.Dictionary<string, AnimatorController>();

        public static AnimatorController BuildMotions(Manifest man)
        {
            string cpath = $"{Root}/Motions/{man.id}.controller";
            // once per editor session: every scene built in this run shares the same clips
            if (built.TryGetValue(cpath, out var done) && done != null) return done;
            AssetDatabase.DeleteAsset(cpath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(cpath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var m in man.motions)
            {
                var clips = AssetDatabase.LoadAllAssetsAtPath($"{Root}/{m.source}").OfType<AnimationClip>().ToArray();
                var src = string.IsNullOrEmpty(m.clip) ? clips.FirstOrDefault() : clips.FirstOrDefault(c => Key(c.name) == Key(m.clip));
                if (src == null) { Debug.LogWarning($"[HeroKit] motion '{m.action}': clip '{m.clip}' not found in {m.source} ({string.Join(", ", clips.Select(c => c.name))})"); continue; }
                var clip = Object.Instantiate(src);
                clip.name = m.action;
                var st = AnimationUtility.GetAnimationClipSettings(clip);
                st.loopTime = m.loop;
                AnimationUtility.SetAnimationClipSettings(clip, st);
                if (m.inPlace) KeepInPlace(clip);
                if (!string.IsNullOrEmpty(m.legs) && Clip(m.legs) != null) LegsFrom(clip, Clip(m.legs));
                // the .anim files are build outputs (not in git): overwrite in place so their ids stay the same
                var old = Clip(m.action);
                if (old != null) { EditorUtility.CopySerialized(clip, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(clip); clip = old; }
                else AssetDatabase.CreateAsset(clip, ClipPath(m.action));
                var state = sm.AddState(m.action);
                state.motion = clip;
                state.speed = m.speed;
                if (m.action == man.defaultAction) sm.defaultState = state;
            }
            AssetDatabase.SaveAssets();
            built[cpath] = ctrl;
            return ctrl;
        }

        /// <summary>
        /// Keeps the upper body of a motion but walks with the legs of another one (repeated to fill its length), so a slow
        /// balancing motion still steps in time with the ground going by.
        /// </summary>
        static void LegsFrom(AnimationClip clip, AnimationClip legs)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(clip.length / legs.length));
            float k = clip.length / (n * legs.length);
            foreach (var b in AnimationUtility.GetCurveBindings(legs))
            {
                string leaf = b.path.Substring(b.path.LastIndexOf('/') + 1);
                if (!(leaf == "Hips" || leaf.Contains("Leg") || leaf.Contains("Foot") || leaf.Contains("Toe"))) continue;
                var src = AnimationUtility.GetEditorCurve(legs, b).keys;
                var keys = new System.Collections.Generic.List<Keyframe>();
                for (int i = 0; i < n; i++)
                    for (int j = i == 0 ? 0 : 1; j < src.Length; j++)
                    {
                        var q = src[j]; q.time = (q.time + i * legs.length) * k; q.inTangent /= k; q.outTangent /= k; keys.Add(q);
                    }
                AnimationUtility.SetEditorCurve(clip, b, new AnimationCurve(keys.ToArray()));
            }
        }

        /// <summary>The game moves the character itself, so take the forward/sideways travel out of the hips.</summary>
        static void KeepInPlace(AnimationClip clip)
        {
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                if (!b.path.EndsWith("Hips")) continue;
                if (b.propertyName != "m_LocalPosition.x" && b.propertyName != "m_LocalPosition.z") continue;
                var curve = AnimationUtility.GetEditorCurve(clip, b);
                var keys = curve.keys;
                if (keys.Length < 2) continue;
                float t0 = keys[0].time, t1 = keys[keys.Length - 1].time, drift = keys[keys.Length - 1].value - keys[0].value;
                float slope = drift / Mathf.Max(1e-5f, t1 - t0);
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].value -= slope * (keys[i].time - t0);
                    keys[i].inTangent -= slope; keys[i].outTangent -= slope;
                }
                AnimationUtility.SetEditorCurve(clip, b, new AnimationCurve(keys));
            }
        }

        /// <summary>Body + motions + slots (+ equipment), parented under the climber and wired to it.</summary>
        public static GameObject Spawn(Climber climber, params string[] equip)
        {
            var man = Load();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/{man.body}");
            if (prefab == null) { Debug.LogError("[HeroKit] body not found: " + man.body); return null; }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            model.name = "HeroModel";
            model.transform.SetParent(climber.transform, false);
            model.transform.localRotation = Quaternion.Euler(0, 90f, 0); // model faces +Z, climber faces +X
            foreach (var legacy in model.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            var ctrl = BuildMotions(man);
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var parts = model.AddComponent<CharacterParts>();
            parts.characterId = man.id; parts.animator = anim;
            foreach (var m in man.motions)
            {
                var clip = Clip(m.action);
                if (clip != null) parts.motions.Add(new CharacterParts.Motion { action = m.action, clip = clip, start = m.start, speed = m.speed, loop = m.loop });
            }
            foreach (var s in man.slots) parts.slots.Add(new CharacterParts.Slot { name = s.slot, bone = Find(model.transform, s.bone) });

            climber.anim = anim; climber.model = model.transform; climber.parts = parts;
            climber.armL = Find(model.transform, "LeftArm"); climber.foreArmL = Find(model.transform, "LeftForeArm"); climber.handBoneL = Find(model.transform, "LeftHand");
            climber.armR = Find(model.transform, "RightArm"); climber.foreArmR = Find(model.transform, "RightForeArm"); climber.handBoneR = Find(model.transform, "RightHand");

            // stand pose first, so equipment is fitted to the standing body
            var stand = Clip(man.defaultAction);
            if (stand != null) stand.SampleAnimation(model, 0f);
            foreach (var e in man.equipment ?? new EquipDef[0])
                if (e.equipped || equip.Contains(e.id)) Equip(model, parts, e);
            Outfit(model);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            return model;
        }

        /// <summary>Body + motions + slots without a bridge Climber (used by the climbing course).</summary>
        public static GameObject SpawnModel(out CharacterParts parts)
        {
            parts = null;
            var man = Load();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/{man.body}");
            if (prefab == null) { Debug.LogError("[HeroKit] body not found: " + man.body); return null; }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            model.name = "HeroModel";
            foreach (var legacy in model.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(legacy);
            foreach (var an in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(an); // the course samples the clips itself
            BuildMotions(man);
            parts = model.AddComponent<CharacterParts>();
            parts.characterId = man.id;
            foreach (var m in man.motions)
            {
                var clip = Clip(m.action);
                if (clip != null) parts.motions.Add(new CharacterParts.Motion { action = m.action, clip = clip, start = m.start, speed = m.speed, loop = m.loop });
            }
            foreach (var s in man.slots) parts.slots.Add(new CharacterParts.Slot { name = s.slot, bone = Find(model.transform, s.bone) });
            var stand = Clip(man.defaultAction);
            if (stand != null) stand.SampleAnimation(model, 0f);
            foreach (var e in man.equipment ?? new EquipDef[0]) if (e.equipped) Equip(model, parts, e);
            Outfit(model);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            return model;
        }

        /// <summary>
        /// The prizes of the bets, made of clay and hung on the standing body, all switched off: HeroOutfit shows the ones that have been won.
        /// Offsets are in the character's own space (x right, y up, z forward), in metres, from the named bone.
        /// </summary>
        public static void Outfit(GameObject model)
        {
            var o = model.AddComponent<HeroOutfit>();
            var ids = new System.Collections.Generic.List<string>(); var gos = new System.Collections.Generic.List<GameObject>();
            Vector3 M(float x, float y, float z) => model.transform.TransformVector(new Vector3(x, y, z));
            GameObject cur = null;
            void Item(string id, string bone)
            {
                var b = Find(model.transform, bone); cur = new GameObject("Item_" + id);
                cur.transform.position = b != null ? b.position : model.transform.position; cur.transform.rotation = model.transform.rotation;
                cur.transform.SetParent(b != null ? b : model.transform, true); ids.Add(id); gos.Add(cur);
            }
            void Piece(Mesh mesh, Material mat, Vector3 at, Vector3 size, Vector3 euler = default)
            {
                var g = ClayKit.Obj("Piece", mesh, mat, cur.transform.position + M(at.x, at.y, at.z), size, model.transform.rotation * Quaternion.Euler(euler), null);
                g.transform.SetParent(cur.transform, true);
            }
            Mesh Box(float x, float y, float z, float r, int seed) => ClayKit.RoundedBox(new Vector3(x, y, z), r, 4, 0.02f, seed);
            Mesh Ball(int seed) => ClayKit.Lump(0.12f, seed);
            var mTowel = ClayKit.Mat("PrizeTowel", new Color(0.93f, 0.95f, 0.98f), 0.3f, 0.6f);
            var mStripe = ClayKit.Mat("PrizeStripe", new Color(0.25f, 0.50f, 0.85f), 0.3f, 0.6f);
            var mVisor = ClayKit.Mat("PrizeVisor", new Color(0.95f, 0.45f, 0.62f), 0.35f, 0.5f);
            var mFlower = ClayKit.Mat("PrizeFlower", new Color(1f, 0.88f, 0.25f), 0.35f, 0.5f);
            var mBasket = ClayKit.Mat("PrizeBasket", new Color(0.72f, 0.52f, 0.28f), 0.25f, 0.8f, null, 3f);
            var mHerb = ClayKit.Mat("PrizeHerb", new Color(0.36f, 0.62f, 0.25f), 0.4f, 0.5f);
            var mGourd = ClayKit.Mat("PrizeGourd", new Color(0.88f, 0.74f, 0.42f), 0.4f, 0.4f);
            var mLid = ClayKit.Mat("PrizeLid", new Color(0.96f, 0.80f, 0.28f), 0.75f, 0.2f);
            var mKnob = ClayKit.Mat("PrizeKnob", new Color(0.15f, 0.13f, 0.12f), 0.4f, 0.3f);
            var mStamp = ClayKit.Mat("PrizeStamp", new Color(0.82f, 0.16f, 0.14f), 0.4f, 0.4f);
            var mCord = ClayKit.Mat("PrizeCord", new Color(0.30f, 0.22f, 0.16f), 0.3f, 0.5f);
            var mWing = ClayKit.Mat("PrizeWing", new Color(1f, 0.80f, 0.90f), 0.5f, 0.3f);
            var mHorn = ClayKit.Mat("PrizeHorn", new Color(0.98f, 0.86f, 0.40f), 0.45f, 0.3f);

            // the uncle's sweat towel: round the neck, both ends down the chest
            Item("towel", "neck");
            Piece(Box(0.40f, 0.09f, 0.34f, 0.04f, 1), mTowel, new Vector3(0, 0.03f, -0.01f), Vector3.one);
            foreach (int s in new[] { -1, 1 })
            {
                Piece(Box(0.11f, 0.26f, 0.05f, 0.02f, 2), mTowel, new Vector3(s * 0.11f, -0.10f, 0.16f), Vector3.one, new Vector3(-8, 0, s * 6));
                Piece(Box(0.115f, 0.035f, 0.055f, 0.01f, 3), mStripe, new Vector3(s * 0.118f, -0.19f, 0.172f), Vector3.one, new Vector3(-8, 0, s * 6));
            }
            // Sunja's flowered sun visor: a wide brim over the eyes, a band round the head
            Item("visor", "Head");
            Piece(Box(0.62f, 0.04f, 0.36f, 0.018f, 4), mVisor, new Vector3(0, 0.215f, 0.40f), Vector3.one, new Vector3(4, 0, 0));
            Piece(Box(0.60f, 0.08f, 0.60f, 0.035f, 5), mVisor, new Vector3(0, 0.21f, 0.0f), Vector3.one);
            for (int i = 0; i < 5; i++) Piece(Ball(10 + i), mFlower, new Vector3(-0.22f + i * 0.11f, 0.238f - (i % 2) * 0.006f, 0.40f + (i % 2) * 0.08f), new Vector3(0.07f, 0.03f, 0.07f));
            // Bongsoon's herb basket on the back
            Item("basket", "Spine02");
            Piece(Box(0.36f, 0.36f, 0.24f, 0.07f, 6), mBasket, new Vector3(0, -0.02f, -0.27f), Vector3.one);
            for (int i = 0; i < 4; i++) Piece(Ball(20 + i), mHerb, new Vector3(-0.11f + i * 0.075f, 0.20f + (i % 2) * 0.05f, -0.27f), new Vector3(0.13f, 0.16f + (i % 2) * 0.06f, 0.12f));
            // Deokman's water gourd at the hip
            Item("gourd", "Hips");
            Piece(Ball(30), mGourd, new Vector3(0.26f, -0.02f, 0.04f), new Vector3(0.20f, 0.20f, 0.20f));
            Piece(Ball(31), mGourd, new Vector3(0.26f, 0.12f, 0.04f), new Vector3(0.11f, 0.13f, 0.11f));
            Piece(Box(0.03f, 0.10f, 0.03f, 0.01f, 32), mCord, new Vector3(0.26f, 0.21f, 0.04f), Vector3.one);
            // the uncle's pot lid, worn on the seat
            Item("lid", "Hips");
            Piece(Ball(33), mLid, new Vector3(0, -0.04f, -0.21f), new Vector3(0.40f, 0.40f, 0.07f), new Vector3(-8, 0, 0));
            Piece(Ball(34), mKnob, new Vector3(0, -0.04f, -0.27f), new Vector3(0.09f, 0.09f, 0.07f));
            // Manager Kim's approval stamp on a cord
            Item("stamp", "Spine02");
            Piece(Box(0.30f, 0.025f, 0.30f, 0.01f, 35), mCord, new Vector3(0, 0.12f, 0.02f), Vector3.one, new Vector3(-30, 0, 0));
            Piece(Box(0.13f, 0.13f, 0.07f, 0.03f, 36), mStamp, new Vector3(0, -0.04f, 0.19f), Vector3.one);
            Piece(Box(0.06f, 0.08f, 0.06f, 0.02f, 37), mKnob, new Vector3(0, 0.06f, 0.19f), Vector3.one);
            // the fairy's wings: two thin pink leaves out from the shoulders
            Item("wings", "Spine02");
            foreach (int s in new[] { -1, 1 })
            {
                Piece(Box(0.50f, 0.26f, 0.03f, 0.012f, 38), mWing, new Vector3(s * 0.34f, 0.14f, -0.20f), Vector3.one, new Vector3(0, s * 28, s * 24));
                Piece(Box(0.36f, 0.20f, 0.03f, 0.012f, 39), mWing, new Vector3(s * 0.28f, -0.10f, -0.20f), Vector3.one, new Vector3(0, s * 28, -s * 18));
            }
            // the goblin's horns
            Item("horns", "Head");
            foreach (int s in new[] { -1, 1 })
                Piece(ClayKit.Cone(), mHorn, new Vector3(s * 0.16f, 0.27f, 0.02f), new Vector3(0.11f, 0.24f, 0.11f), new Vector3(0, 0, -s * 16));
            for (int i = 0; i < ids.Count; i++) PrizeModel(model, gos[i], ids[i]);
            FlatBag(model, o);
            o.ids = ids.ToArray(); o.items = gos.ToArray();
            o.ShowAll(false);
        }

        // ------------------------------------------------------------------ prizes made in Meshy take the place of the clay stand-ins
        public const string PrizeDir = "Assets/Game/Props/Items";
        /// <summary>How each prize model sits on the body: its longest side in metres, turn (character space, degrees), nudge from where the stand-in was (metres).</summary>
        static readonly System.Collections.Generic.Dictionary<string, (float size, Vector3 rot, Vector3 nudge)> PrizeFit = new System.Collections.Generic.Dictionary<string, (float, Vector3, Vector3)>
        {
            { "towel",  (0.56f, new Vector3(0, 0, 0),   new Vector3(0, -0.07f, -0.05f)) },  // bent round the neck, see BendTowel
            { "visor",  (0.74f, new Vector3(-12, 0, 0), new Vector3(0, 0.13f, 0.05f)) },
            { "basket", (0.68f, new Vector3(8, 180, 0), new Vector3(0, 0.04f, 0.02f)) },    // pressed onto the back, top leaning in
            { "gourd",  (0.36f, new Vector3(0, 0, 0),   new Vector3(0.02f, -0.04f, -0.16f)) }, // at the belt behind the arm
            { "lid",    (0.46f, new Vector3(-90, 0, 0), new Vector3(0, -0.10f, -0.02f)) },  // on the seat, below the basket
            { "stamp",  (0.46f, new Vector3(0, 0, 0),   new Vector3(0, -0.10f, 0.20f)) },   // hung over the towel
            { "wings",  (0.85f, new Vector3(0, 180, 0), new Vector3(0, 0.22f, -0.16f)) },   // out of the basket's sides, above it
            { "horns",  (0.58f, new Vector3(0, 0, 0),   new Vector3(0, 0.03f, 0)) },
        };
        /// <summary>If Props/Items/prize_[id].glb exists, it replaces the clay pieces of that prize: fitted to their size, centred where they were.</summary>
        static void PrizeModel(GameObject model, GameObject item, string id)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrizeDir}/prize_{id}.glb");
            if (prefab == null || item == null) return;
            var fit = PrizeFit.TryGetValue(id, out var f) ? f : (1f, Vector3.zero, Vector3.zero);
            var rs = item.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float target = fit.Item1 * model.transform.lossyScale.y;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            go.name = "Model_" + id;
            foreach (var a in go.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a);
            if (id == "towel") BendTowel(go);
            go.transform.rotation = model.transform.rotation * Quaternion.Euler(fit.Item2);
            var gr = go.GetComponentsInChildren<Renderer>(); if (gr.Length == 0) { Object.DestroyImmediate(go); return; }
            var gb = gr[0].bounds; foreach (var r in gr) gb.Encapsulate(r.bounds);
            float gs = Mathf.Max(gb.size.x, Mathf.Max(gb.size.y, gb.size.z)); if (gs > 1e-5f) go.transform.localScale *= target / gs;
            gb = gr[0].bounds; foreach (var r in gr) gb.Encapsulate(r.bounds);
            go.transform.position += b.center - gb.center + model.transform.TransformVector(fit.Item3);
            for (int c = item.transform.childCount - 1; c >= 0; c--) Object.DestroyImmediate(item.transform.GetChild(c).gameObject);
            go.transform.SetParent(item.transform, true);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            Swing(model, item, go, id);
        }

        // ------------------------------------------------------------------ how the prizes sit and move
        /// <summary>
        /// The Meshy towel is a flat U, made to be seen from the front. Its top third is bent back over a round,
        /// so the loop lies over the shoulders behind the neck and the striped ends hang down the chest.
        /// </summary>
        static void BendTowel(GameObject go)
        {
            var mfs = go.GetComponentsInChildren<MeshFilter>(); if (mfs.Length == 0) return;
            float yMin = float.MaxValue, yMax = float.MinValue, zMid = 0; int n = 0;
            foreach (var mf in mfs) foreach (var v in mf.sharedMesh.vertices)
            { var p = go.transform.InverseTransformPoint(mf.transform.TransformPoint(v)); yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y); zMid += p.z; n++; }
            zMid /= Mathf.Max(1, n);
            float h = yMax - yMin, y0 = yMax - 0.32f * h, arc = yMax - y0, R = arc / (Mathf.PI * 0.62f); // the bent part turns ~110 degrees
            foreach (var mf in mfs)
            {
                var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name + "_bent";
                var vs = m.vertices;
                for (int i = 0; i < vs.Length; i++)
                {
                    var p = go.transform.InverseTransformPoint(mf.transform.TransformPoint(vs[i]));
                    float d = p.y - y0; if (d <= 0) continue;
                    // round an axis R behind the towel: the front face (further from the axis) takes the outside of the bend
                    float a = d / R, r = R + (p.z - zMid);
                    p = new Vector3(p.x, y0 + r * Mathf.Sin(a), zMid - R + r * Mathf.Cos(a));
                    vs[i] = mf.transform.InverseTransformPoint(go.transform.TransformPoint(p));
                }
                m.vertices = vs; m.RecalculateNormals(); m.RecalculateBounds(); mf.sharedMesh = m;
            }
        }

        /// <summary>Hangs a prize from a PrizeSwing pivot so it bobs with the walk; the wings are cut in two halves that beat.</summary>
        static void Swing(GameObject model, GameObject item, GameObject go, string id)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var up = model.transform.up; float s = model.transform.lossyScale.y;
            PrizeSwing Pivot(Vector3 at, Transform child, string name)
            {
                var pv = new GameObject(name); pv.transform.SetPositionAndRotation(at, model.transform.rotation);
                pv.transform.SetParent(item.transform, true); child.SetParent(pv.transform, true);
                var sw = pv.AddComponent<PrizeSwing>(); sw.length = Mathf.Max(0.05f, Vector3.Distance(at, b.center) / Mathf.Max(1e-4f, s)) * s;
                return sw;
            }
            Vector3 top = b.center + up * b.extents.y * 0.9f;
            switch (id)
            {
                case "gourd": { var w = Pivot(top, go.transform, "Swing"); w.stiffness = 40; w.keep = 0.92f; w.gravity = 6; w.maxAngle = 30; break; }
                case "stamp": { var w = Pivot(top, go.transform, "Swing"); w.stiffness = 50; w.keep = 0.9f; w.gravity = 5; w.maxAngle = 22; break; }
                case "towel": { var w = Pivot(top, go.transform, "Swing"); w.stiffness = 120; w.keep = 0.88f; w.gravity = 2; w.maxAngle = 8; break; }
                case "basket": { var w = Pivot(top, go.transform, "Swing"); w.stiffness = 220; w.keep = 0.85f; w.gravity = 0; w.maxAngle = 4; break; }
                case "wings":
                {
                    // cut each mesh in a left and a right half (by which side of the spine a triangle lies), each beating on its own pivot
                    var halves = new System.Collections.Generic.List<(Transform t, int side)>();
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    {
                        var twin = Object.Instantiate(mf.gameObject, mf.transform.parent); twin.name = mf.name + "_R"; mf.name += "_L";
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var f = side < 0 ? mf : twin.GetComponent<MeshFilter>();
                            var src = mf.sharedMesh; var m = Object.Instantiate(src); m.name = src.name + (side < 0 ? "_L" : "_R");
                            var vs = src.vertices;
                            for (int sm = 0; sm < src.subMeshCount; sm++)
                            {
                                var tri = src.GetTriangles(sm); var keep = new System.Collections.Generic.List<int>();
                                for (int i = 0; i < tri.Length; i += 3)
                                {
                                    var c = f.transform.TransformPoint((vs[tri[i]] + vs[tri[i + 1]] + vs[tri[i + 2]]) / 3f);
                                    float x = model.transform.InverseTransformPoint(c).x - model.transform.InverseTransformPoint(b.center).x;
                                    if ((x < 0) == (side < 0)) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
                                }
                                m.SetTriangles(keep, sm);
                            }
                            m.RecalculateBounds(); f.sharedMesh = m;
                            halves.Add((f.transform, side));
                        }
                    }
                    foreach (var (t, side) in halves)
                    {
                        var w = Pivot(b.center, t, side < 0 ? "WingL" : "WingR");
                        w.restDir = new Vector3(side, 0, -0.4f); w.length = b.extents.x * 0.6f;
                        w.stiffness = 160; w.keep = 0.85f; w.gravity = 0; w.maxAngle = 10;
                        w.flapAngle = 16; w.flapSpeed = 3.5f; w.flapSign = side;
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// The hero's office backpack is part of the body mesh. Under the herb basket it is pressed flat onto the back
        /// (vertex list made by bagmask.py from the body GLB), so the basket sits on the back and the backpack straps read as the basket's.
        /// </summary>
        static void FlatBag(GameObject model, HeroOutfit o)
        {
            string list = Root + "/Body/backpack_flatten.txt", asset = Root + "/Body/hero_female_body_flatbag.asset";
            if (!File.Exists(list)) return;
            SkinnedMeshRenderer body = null;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && (body == null || r.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = r;
            if (body == null) return;
            var flat = AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if (flat == null || flat.vertexCount != body.sharedMesh.vertexCount)
            {
                var rows = File.ReadAllLines(list).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split(' ')).ToArray();
                var vs = body.sharedMesh.vertices;
                // the importer may mirror or scale the axes: read the factor from the vertices themselves and make sure it holds for all
                var big = rows.OrderByDescending(q => Mathf.Abs(float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture))).First();
                int bi = int.Parse(big[0]); float k = vs[bi].z / float.Parse(big[1], System.Globalization.CultureInfo.InvariantCulture);
                int bad = 0;
                foreach (var q in rows)
                {
                    int i = int.Parse(q[0]); if (i >= vs.Length) { bad++; continue; }
                    float z0 = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture) * k;
                    if (Mathf.Abs(vs[i].z - z0) > 0.002f * Mathf.Abs(k)) bad++;
                }
                if (bad > rows.Length / 20) { Debug.LogError($"[HeroKit] backpack list does not match the body ({bad}/{rows.Length} off) - the backpack stays"); return; }
                flat = Object.Instantiate(body.sharedMesh); flat.name = body.sharedMesh.name + "_flatbag";
                foreach (var q in rows) { int i = int.Parse(q[0]); if (i < vs.Length) vs[i].z = float.Parse(q[2], System.Globalization.CultureInfo.InvariantCulture) * k; }
                flat.vertices = vs; flat.RecalculateBounds();
                if (AssetDatabase.LoadAssetAtPath<Mesh>(asset) != null) AssetDatabase.DeleteAsset(asset);
                AssetDatabase.CreateAsset(flat, asset);
                Debug.Log($"[HeroKit] backpack pressed flat: {rows.Length} vertices, axis factor {k:0.###}, {bad} off");
            }
            o.body = body; o.bodyMesh = body.sharedMesh; o.bodyFlatBag = flat;
        }

        static void Equip(GameObject model, CharacterParts parts, EquipDef e)
        {
            var slot = parts.Find(e.slot);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/{e.prefab}");
            if (slot == null || slot.bone == null || prefab == null) { Debug.LogWarning("[HeroKit] cannot equip " + e.id); return; }
            var holder = new GameObject("Equip_" + e.id);
            var item = (GameObject)Object.Instantiate(prefab, holder.transform);
            foreach (var a in item.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a);
            // fit: largest side = e.scale metres, centred on the holder
            var rs = item.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float k = e.scale / Mathf.Max(1e-4f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                item.transform.localScale *= k;
                item.transform.position -= (b.center - holder.transform.position) * k;
            }
            Vector3 P(float[] v) => v != null && v.Length == 3 ? new Vector3(v[0], v[1], v[2]) : Vector3.zero;
            // offsets are in the character's own space (x right, y up, z forward), in metres
            holder.transform.position = slot.bone.position + model.transform.TransformVector(P(e.pos));
            holder.transform.rotation = model.transform.rotation * Quaternion.Euler(P(e.rot));
            parts.Equip(e.slot, holder, e.id);
        }

        /// <summary>Puts one piece of equipment from the manifest on an already built hero.</summary>
        public static void EquipById(Climber c, string id)
        {
            var e = (Load().equipment ?? new EquipDef[0]).FirstOrDefault(q => q.id == id);
            if (e == null || c.parts == null) return;
            Sample(c, "stand", 0f);
            Equip(c.model.gameObject, c.parts, e);
        }

        /// <summary>Editor/batch only: pose the model for the climber's current action (no Animator needed).</summary>
        public static void Sample(Climber c) => Sample(c, c.action, c.actionT);

        public static void Sample(Climber c, string action, float time)
        {
            if (c.model == null) return;
            var m = c.parts != null ? c.parts.Get(action) : null;
            var clip = m != null ? m.clip : null;
            if (clip == null) return;
            float t = m.loop ? Mathf.Repeat(time, clip.length) : Mathf.Min(time, clip.length);
            clip.SampleAnimation(c.model.gameObject, t);
            c.model.localPosition = Vector3.zero;
            // batch renders have no frame tick: without this the mesh keeps the pose of its first render
            foreach (var r in c.model.GetComponentsInChildren<SkinnedMeshRenderer>()) r.forceMatrixRecalculationPerRender = true;
        }

        public static Transform Find(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var r = Find(c, n); if (r != null) return r; }
            return null;
        }
    }
}
