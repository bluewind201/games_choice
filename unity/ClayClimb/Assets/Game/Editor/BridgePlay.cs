using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Crosses the rope bridge in real play mode without a player (walks right holding both rails) and writes down what the
    /// body is doing: the motion asked for, the state the Animator is really in, and how far a leg bone turns. Saves a few stills.
    /// </summary>
    [InitializeOnLoad]
    static class BridgePlay
    {
        const string Key = "ClayClimb.BridgePlay", LogPath = "D:/Unity/bridge_play.log";
        static double bootT, t0, lastLog; static int shots; static Quaternion legRef; static float legMax; static Transform leg;
        static BridgePlay() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }

        public static void Begin()
        {
            SessionState.SetBool(Key, true); File.WriteAllText(LogPath, "");
            EditorSceneManager.OpenScene("Assets/Scenes/RopeBridge_Greybox.unity");
            EditorApplication.update += Tick; EditorApplication.EnterPlaymode();
        }
        static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[BridgePlay] " + s); }
        static void Finish(int code) { SessionState.SetBool(Key, false); EditorApplication.update -= Tick; EditorApplication.Exit(code); }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (bootT == 0) bootT = now;
            if (!EditorApplication.isPlaying) { if (now - bootT > 180) { Log("FAIL play mode never started"); Finish(2); } return; }
            var c = Object.FindFirstObjectByType<Climber>(); if (c == null) return;
            if (t0 == 0) { t0 = now; leg = HeroKit.Find(c.model, "LeftUpLeg"); legRef = leg != null ? leg.localRotation : Quaternion.identity; }
            float el = (float)(now - t0);
            c.useKeyboard = false;
            // first without the rails, then holding both
            var inp = new ClimbInput { move = 1f, left = el > 6f, right = el > 6f };
            c.Step(Mathf.Min(Time.deltaTime, 0.05f), inp); c.ApplyVisual();
            if (leg != null) legMax = Mathf.Max(legMax, Quaternion.Angle(legRef, leg.localRotation));
            if (now - lastLog > 0.5)
            {
                lastLog = now;
                var a = c.anim; string st = "no animator";
                if (a != null)
                {
                    var info = a.GetCurrentAnimatorStateInfo(0); var clips = a.GetCurrentAnimatorClipInfo(0);
                    st = $"enabled={a.enabled} ctrl={(a.runtimeAnimatorController != null)} speed={a.speed:0.00} norm={info.normalizedTime:0.00} clip={(clips.Length > 0 ? clips[0].clip.name + " len=" + clips[0].clip.length.ToString("0.00") : "none")} isAction={info.IsName(c.action)}";
                }
                Log($"t={el:0.0} x={c.x:0.00} state={c.state} action={c.action} legTurn={legMax:0.0} | {st}");
                legMax = 0; if (leg != null) legRef = leg.localRotation;
                if (shots < 8 && el > 1f) ScreenCapture.CaptureScreenshot($"D:/Unity/bridge_play_{shots++}.png");
            }
            if (el > 12f) Finish(0);
        }
    }
    public static partial class BridgeSceneBuilder { public static void BridgePlayTest() => BridgePlay.Begin(); }
}
