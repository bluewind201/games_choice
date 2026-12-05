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
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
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
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            return model;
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
