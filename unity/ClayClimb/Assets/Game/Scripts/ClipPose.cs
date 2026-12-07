using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ClayClimb
{
    /// <summary>
    /// Poses a model from a clip at a given time. AnimationClip.SampleAnimation only works in the editor for these (non-legacy) clips,
    /// so in a built game the same pose is made with a small hand-driven playable graph. Clips sampled one after another in the same
    /// frame are stacked as override layers, so a clip that moves only part of the body keeps the pose of the clip sampled before it,
    /// just as SampleAnimation does.
    /// </summary>
    public static class ClipPose
    {
        public static void Sample(AnimationClip clip, GameObject go, float time)
        {
            if (clip == null || go == null) return;
#if UNITY_EDITOR
            clip.SampleAnimation(go, time);
#else
            Rig.For(go).Sample(clip, time);
#endif
        }

        class Rig
        {
            static readonly Dictionary<GameObject, Rig> all = new Dictionary<GameObject, Rig>();
            PlayableGraph graph; AnimationPlayableOutput output; AnimationLayerMixerPlayable mixer;
            readonly Dictionary<AnimationClip, AnimationClipPlayable> clips = new Dictionary<AnimationClip, AnimationClipPlayable>();
            readonly List<AnimationClip> stack = new List<AnimationClip>();
            int frame = -1;

            public static Rig For(GameObject go)
            {
                if (all.TryGetValue(go, out var r) && r.graph.IsValid()) return r;
                r = new Rig();
                var anim = go.GetComponent<Animator>(); if (anim == null) anim = go.AddComponent<Animator>();
                anim.applyRootMotion = false;
                r.graph = PlayableGraph.Create("ClipPose " + go.name);
                r.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                r.output = AnimationPlayableOutput.Create(r.graph, "pose", anim);
                r.mixer = AnimationLayerMixerPlayable.Create(r.graph, 0);
                r.output.SetSourcePlayable(r.mixer);
                var dead = new List<GameObject>(); foreach (var kv in all) if (kv.Key == null) { if (kv.Value.graph.IsValid()) kv.Value.graph.Destroy(); dead.Add(kv.Key); }
                foreach (var d in dead) all.Remove(d);
                all[go] = r; return r;
            }

            public void Sample(AnimationClip clip, float time)
            {
                if (Time.frameCount != frame) { frame = Time.frameCount; stack.Clear(); }
                stack.Remove(clip); stack.Add(clip);
                if (!clips.TryGetValue(clip, out var p) || !p.IsValid())
                {
                    p = AnimationClipPlayable.Create(graph, clip); p.SetApplyFootIK(false); p.SetApplyPlayableIK(false); clips[clip] = p;
                }
                p.SetTime(time); p.SetTime(time);   // twice so the previous time is the same and no events or root motion are taken between them
                for (int i = 0; i < mixer.GetInputCount(); i++) graph.Disconnect(mixer, i);
                mixer.SetInputCount(stack.Count);
                for (int i = 0; i < stack.Count; i++)
                {
                    graph.Connect(clips[stack[i]], 0, mixer, i);
                    mixer.SetInputWeight(i, 1f); mixer.SetLayerAdditive((uint)i, false);
                }
                graph.Evaluate(0f);
            }
        }
    }
}
