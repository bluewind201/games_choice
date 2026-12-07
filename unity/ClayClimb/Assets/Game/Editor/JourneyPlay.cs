using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Walks the whole way up in real play mode without a player: crosses the bridge, lets every talk run, puts the hero at each flag,
    /// once runs out of hearts on purpose (wall 4) to see the way back to the shelter, and stops at the summit. Every place is written to a log.
    /// </summary>
    [InitializeOnLoad]
    static class JourneyPlay
    {
        const string Key = "ClayClimb.JourneyPlay", LogPath = "D:/Unity/journey_play.log";
        static string last; static double sceneT, bootT; static bool acted;
        // JOURNEY_RECORD=1 (or the file D:/Unity/journey_record.flag): nothing is skipped. Computer players really cross, climb and race, and every frame is saved for a video.
        static bool Rec => SessionState.GetBool(Key + ".rec", false);
        const string FrameDir = "D:/Unity/journey_frames"; const int Fps = 20, W = 960, H = 540;
        static int lastFrame = -1, frames, tail; static float sceneGame; static RenderTexture rt; static Texture2D tex;
        static ClimbBot bot; static ClimbSim botSim; static bool fallback, tgLogged;
        // D:/Unity/journey_prizes.flag ("from=0 secs=70"): wear every prize from the start, begin at place "from", stop after "secs" seconds of film (a short look at the outfit in play).
        const string PrizeFlag = "D:/Unity/journey_prizes.flag";
        static bool Prizes => SessionState.GetBool(Key + ".prizes", false);
        static int FlagValue(string text, string name, int fallback) { var m = System.Text.RegularExpressions.Regex.Match(text ?? "", name + @"\s*=\s*(\d+)"); return m.Success ? int.Parse(m.Groups[1].Value) : fallback; }
        static void Shoot()
        {
            var cam = Camera.main; if (cam == null) return;
            if (rt == null) { rt = new RenderTexture(W, H, 24) { antiAliasing = 2 }; tex = new Texture2D(W, H, TextureFormat.RGB24, false); }
            var keep = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = keep;
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes($"{FrameDir}/f_{frames++:000000}.jpg", tex.EncodeToJPG(82));
        }
        static JourneyPlay() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }

        public static void Begin()
        {
            SessionState.SetBool(Key + ".rec", System.Environment.GetEnvironmentVariable("JOURNEY_RECORD") == "1" || File.Exists("D:/Unity/journey_record.flag"));
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".fell", false); File.WriteAllText(LogPath, "");
            if (Rec) { if (Directory.Exists(FrameDir)) Directory.Delete(FrameDir, true); Directory.CreateDirectory(FrameDir); }
            string pf = File.Exists(PrizeFlag) ? File.ReadAllText(PrizeFlag) : null;
            SessionState.SetBool(Key + ".prizes", pf != null);
            int from = Mathf.Clamp(FlagValue(pf, "from", 0), 0, Journey.Places.Length - 1);
            SessionState.SetInt(Key + ".secs", FlagValue(pf, "secs", 0));
            EditorSceneManager.OpenScene("Assets/Scenes/" + Journey.Places[from].scene + ".unity");
            EditorApplication.update += Tick; EditorApplication.EnterPlaymode();
        }
        static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[Journey] " + s); }
        static void Finish(int code) { SessionState.SetBool(Key, false); EditorApplication.update -= Tick; EditorApplication.Exit(code); }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (bootT == 0) bootT = now;
            if (!EditorApplication.isPlaying) { if (now - bootT > 180) { Log("FAIL play mode never started"); Finish(2); } return; }
            Journey.auto = true;
            string name = SceneManager.GetActiveScene().name;
            bool newFrame = Time.frameCount != lastFrame; lastFrame = Time.frameCount;
            if (Rec) { Time.captureFramerate = Fps; if (!newFrame) return; }
            if (Prizes)
            {
                foreach (var pl in Journey.Places) if (pl.item != null && !Journey.items.Contains(pl.item)) Journey.items.Add(pl.item);
                foreach (var o in Object.FindObjectsByType<HeroOutfit>(FindObjectsSortMode.None)) o.Refresh();
                int secs = SessionState.GetInt(Key + ".secs", 0);
                if (Rec && secs > 0 && frames >= secs * Fps) { Log($"END prize film, {frames} frames"); Finish(0); return; }
            }
            if (name != last)
            {
                last = name; sceneT = now; acted = false; sceneGame = 0; fallback = false; bot = null; tgLogged = false;
                Log($"PLACE {Journey.At:00} {name} items={Journey.items.Count} hearts={Journey.hearts} time={Journey.time:0.0} physics={Physics.simulationMode} bodies={Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length} talk={(Object.FindFirstObjectByType<NpcSpot>() != null)}");
            }
            var c = Object.FindFirstObjectByType<Climber>();
            float gdt = 1f / Fps; sceneGame += gdt;
            if (Rec && c != null)
            {   // the careful computer player crosses the bridge with the same keys a person has
                c.useKeyboard = false;
                if (!c.finished) { c.Step(gdt, BridgeSceneBuilder.DemoBridgeKeys(c, Object.FindFirstObjectByType<WindGusts>())); }
                c.ApplyVisual();
                if (!c.finished && sceneGame > 300f) { c.finished = true; Log("  FALLBACK bridge not crossed in 5 minutes: forced"); }
            }
            else if (c != null && !c.finished && now - sceneT > 1.0) { c.finished = true; Log("  bridge crossed (forced)"); }
            ClimbCourse cc = null; foreach (var x in Object.FindObjectsByType<ClimbCourse>(FindObjectsSortMode.None)) if (x.rivalOf == null) cc = x;
            if (cc != null)
            {
                var m = cc.Sim;
                if (Rec)
                {   // the computer climber really climbs (and races) with the seven keys
                    cc.useKeyboard = false;
                    if (bot == null || botSim != m) { bot = new ClimbBot(m); if (cc.rival != null) bot.laneX = 620; botSim = m; }
                    const float h = 1f / 120f; int n = Mathf.RoundToInt(gdt / h);
                    for (int i = 0; i < n - 1; i++) m.Step(h, bot.Keys(h));
                    cc.StepSim(h, bot.Keys(h));
                    if (!acted) { acted = true; Log($"  climbing for real, npc={(cc.npc != null ? cc.npc.npcName : "none")}, rival={(cc.rival != null ? cc.rival.climberName : "none")}"); }
                    if (!m.done && sceneGame > 600f && !fallback)
                    {
                        fallback = true; int pl = m.goalPl; if (m.classic) for (int i = 0; i < m.PL.Length; i++) if (m.PL[i].n == "P6") pl = i;
                        m.Warp(pl, m.goalX + 40); Log($"  FALLBACK not at the top after 10 minutes (restarts={m.restarts}): hero put at the flag");
                    }
                    if (m.done && !fallback && sceneGame > 0 && cc.SummitDone == false && (int)(sceneGame * Fps) % (Fps * 30) == 0) Log($"  at the top, t={sceneGame:0}s");
                }
                else if (Keyboard.current == null) cc.StepSim(1f / 60f, new ClimbKeys());   // no keyboard in a window-less run: time still has to pass
                if (!Rec && !acted && now - sceneT > 1.2)
                {
                    acted = true;
                    if (name.EndsWith("_Tall1") && !SessionState.GetBool(Key + ".fell", false))
                    {
                        SessionState.SetBool(Key + ".fell", true); int r = m.restarts, guard = 0;
                        while (m.restarts == r && guard++ < 20) m.LoseRace("시험");
                        Log("  out of hearts on purpose: expect the last shelter next, then this wall again");
                    }
                    else
                    {
                        int pl = m.goalPl; if (m.classic) for (int i = 0; i < m.PL.Length; i++) if (m.PL[i].n == "P6") pl = i;
                        m.Warp(pl, m.goalX + 40); Log($"  hero put at the flag (place {pl}), npc={(cc.npc != null ? cc.npc.npcName : "none")}, rival={(cc.rival != null ? cc.rival.climberName : "none")}");
                    }
                }
                if (cc.SummitDone && Rec && tail++ < Fps * 3) { Shoot(); return; }
                if (cc.SummitDone) { Log($"END summit reached, total time {Journey.Clock(Journey.time)}, hearts {m.hearts}"); Finish(0); return; }
            }
            var tg = Object.FindFirstObjectByType<TrailGame>();
            if (tg != null && !acted && now - sceneT > 0.5) { acted = true; Log($"  side path: {tg.kind} difficulty={tg.difficulty} rival={tg.rivalName} npc={(tg.npc != null ? tg.npc.npcName : "none")}"); }
            if (tg != null && tg.done && tg.doneFor < 0.05f && !tgLogged) { tgLogged = true; var hp = Journey.Here; Log($"  finished with hearts={tg.hearts} after {sceneGame:0}s" + (hp != null && hp.bet ? $" bet won={Journey.Won(hp.scene)}" : "")); }
            if (Rec) Shoot();
            if (Rec ? sceneGame > 900f : now - sceneT > 75) { Log("FAIL stuck in " + name); Finish(1); }
        }
    }
}
