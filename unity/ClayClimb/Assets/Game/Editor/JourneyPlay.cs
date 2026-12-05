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
        static JourneyPlay() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }

        public static void Begin()
        {
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".fell", false); File.WriteAllText(LogPath, "");
            EditorSceneManager.OpenScene("Assets/Scenes/" + Journey.Places[0].scene + ".unity");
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
            if (name != last)
            {
                last = name; sceneT = now; acted = false;
                Log($"PLACE {name} hearts={Journey.hearts} time={Journey.time:0.0} physics={Physics.simulationMode} bodies={Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length} talk={(Object.FindFirstObjectByType<NpcSpot>() != null)}");
            }
            var c = Object.FindFirstObjectByType<Climber>();
            if (c != null && !c.finished && now - sceneT > 1.0) { c.finished = true; Log("  bridge crossed (forced)"); }
            ClimbCourse cc = null; foreach (var x in Object.FindObjectsByType<ClimbCourse>(FindObjectsSortMode.None)) if (x.rivalOf == null) cc = x;
            if (cc != null)
            {
                var m = cc.Sim;
                if (Keyboard.current == null) cc.StepSim(1f / 60f, new ClimbKeys());   // no keyboard in a window-less run: time still has to pass
                if (!acted && now - sceneT > 1.2)
                {
                    acted = true;
                    if (name.EndsWith("_Race5") && Journey.Places[Journey.IndexOf(name)].variant == 0 && !SessionState.GetBool(Key + ".fell", false))
                    {
                        SessionState.SetBool(Key + ".fell", true); int r = m.restarts, guard = 0;
                        while (m.restarts == r && guard++ < 20) m.LoseRace("시험");
                        Log("  out of hearts on purpose: expect the place after the last shelter next: " + Journey.ShelterFor(name));
                    }
                    else
                    {
                        int pl = m.goalPl; if (m.classic) for (int i = 0; i < m.PL.Length; i++) if (m.PL[i].n == "P6") pl = i;
                        m.Warp(pl, m.goalX + 40); Log($"  hero put at the flag (place {pl}), npc={(cc.npc != null ? cc.npc.npcName : "none")}, rival={(cc.rival != null ? cc.rival.climberName : "none")}");
                    }
                }
                if (cc.SummitDone) { Log($"END summit reached, total time {Journey.Clock(Journey.time)}, hearts {m.hearts}"); Finish(0); return; }
            }
            var tg = Object.FindFirstObjectByType<TrailGame>();
            if (tg != null && !acted && now - sceneT > 0.5) { acted = true; Log($"  side path: {tg.kind} difficulty={tg.difficulty} rival={tg.rivalName} npc={(tg.npc != null ? tg.npc.npcName : "none")}"); }
            if (tg != null && tg.done && tg.doneFor < 0.05f) Log($"  finished with hearts={tg.hearts}");
            if (now - sceneT > 75) { Log("FAIL stuck in " + name); Finish(1); }
        }
    }
}
