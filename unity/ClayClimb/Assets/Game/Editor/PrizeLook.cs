using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ClayClimb;

namespace ClayClimb.EditorTools
{
    public static partial class BridgeSceneBuilder
    {
        /// <summary>
        /// Rebuilds the first shelter only (so the hero is dressed again with the prize models in Props/Items) and takes stills of the hero
        /// wearing every prize: close front, back, side, and from the game's own camera. Run: -executeMethod ClayClimb.EditorTools.BridgeSceneBuilder.PrizeLook
        /// </summary>
        /// <summary>Rebuilds the first places of the way (stair bet, rope bridge, the lodge) so the hero there wears the prize models, then takes the stills.
        /// The film itself: put D:/Unity/journey_prizes.flag and D:/Unity/journey_record.flag, then run JourneyPlayTest.</summary>
        public static void PrizeFilmBuild()
        {
            AssetDatabase.Refresh();
            for (int i = 0; i < Journey.Places.Length && i < 4; i++) { var pl = Journey.Places[i]; if (!pl.after && IsTrail(pl)) BuildTrailScene(pl); }
            BuildScene();
            PrizeLook();
        }
        [MenuItem("ClayClimb/Prize look (rebuild one shelter)")]
        public static void PrizeLook()
        {
            AssetDatabase.Refresh();
            Journey.Place sh = null; foreach (var pl in Journey.Places) if (pl.kind == "shelter" && !pl.after) { sh = pl; break; }
            BuildTrailScene(sh);
            EditorSceneManager.OpenScene("Assets/Scenes/" + sh.scene + ".unity");
            var tg = Object.FindFirstObjectByType<TrailGame>(); var outfit = Object.FindFirstObjectByType<HeroOutfit>();
            if (tg == null || outfit == null) { Debug.LogError("[ClayClimb] PRIZELOOK no hero"); return; }
            outfit.ShowAll(true);
            var cam = tg.cam.GetComponent<Camera>(); const int w = 1200, h = 1200;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            Directory.CreateDirectory(ClimbOut);
            float fov = cam.fieldOfView;
            var turns = new[] { 180f, 0f, 120f, 240f };
            for (int i = 0; i < turns.Length; i++)
            {
                tg.Preview(0f); tg.hero.position = new Vector3(-5f, 0, 0); tg.hero.rotation = Quaternion.Euler(0, turns[i], 0);
                cam.fieldOfView = 30f;
                cam.transform.position = tg.hero.position + new Vector3(0f, 1.4f, -3.6f); cam.transform.rotation = Quaternion.LookRotation(tg.hero.position + Vector3.up * 0.8f - cam.transform.position);
                cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(ClimbOut, $"prize_{i}.png"), tex.EncodeToPNG());
            }
            cam.fieldOfView = fov; cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            // and as the player sees it: the shelter's own camera
            const int gw = 1600, gh = 900;
            var grt = new RenderTexture(gw, gh, 24) { antiAliasing = 8 }; var gtex = new Texture2D(gw, gh, TextureFormat.RGB24, false);
            tg.Preview(1f); tg.hero.position = tg.startAt + new Vector3(2f, 0, 0); tg.hero.rotation = Quaternion.Euler(0, 200, 0);
            tg.cam.position = tg.hero.position + tg.camOffset; tg.cam.rotation = Quaternion.LookRotation(tg.hero.position + Vector3.up * tg.camLook - tg.cam.position);
            cam.targetTexture = grt; cam.Render(); cam.Render(); RenderTexture.active = grt; gtex.ReadPixels(new Rect(0, 0, gw, gh), 0, 0); gtex.Apply();
            File.WriteAllBytes(Path.Combine(ClimbOut, "prize_game.png"), gtex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(grt); Object.DestroyImmediate(gtex);
            outfit.ShowAll(false);
            Debug.Log("[ClayClimb] PRIZELOOK done");
        }
    }
}
