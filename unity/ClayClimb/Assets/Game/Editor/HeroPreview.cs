using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClayClimb.EditorTools
{
    public static partial class BridgeSceneBuilder
    {
        // Two separate batch runs: clips made in a session only sample correctly after a reload.
        public static void HeroBuild() { BuildScene(); BuildDiorama(); }
        public static void ShotsOnly() { Capture(); AutoTest(); }
        public static void HeroCheck()
        {
            CaptureMotions(); Capture(); AutoTest(); RecordVideo();
            CaptureDiorama(); TestDiorama();
        }

        /// <summary>Plays every motion for a moment, one after another, for a preview video (30 fps frames).</summary>
        public static void RecordMotions()
        {
            string dir = "D:/Unity/motion_frames";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ScenePath);
            var c = Object.FindFirstObjectByType<Climber>();
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            var cam = follow.GetComponent<Camera>();
            c.x = 6f; c.face = -1; c.bridge.loadX = c.x; c.bridge.loadAmount = 1f; c.bridge.Apply();
            follow.offset = new Vector3(-2.6f, 1.6f, -3.6f); follow.lookAhead = new Vector3(0f, 0.8f, 0f);
            const int W = 960, H = 720, PER = 54;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            int frame = 0; var list = new System.Text.StringBuilder();
            foreach (var m in c.parts.motions)
            {
                if (m.action == "idle" || m.action == "run" || m.action == "down") continue;
                list.AppendLine(m.action);
                for (int f = 0; f < PER; f++)
                {
                    HeroKit.Sample(c, m.action, m.start + f / 30f * m.speed);
                    c.ApplyVisual(); follow.Snap(0f);
                    cam.Render(); if (frame == 0) cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                    File.WriteAllBytes($"{dir}/f_{frame:00000}.jpg", tex.EncodeToJPG(92));
                    frame++;
                }
            }
            File.WriteAllText(dir + "/order.txt", list.ToString());
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        /// <summary>One still per motion (and one with equipment on) so the motion set can be checked at a glance.</summary>
        public static void CaptureMotions()
        {
            string dir = OutDir + "/motions";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ScenePath);
            var c = Object.FindFirstObjectByType<Climber>();
            var follow = Object.FindFirstObjectByType<FollowCamera>();
            var cam = follow.GetComponent<Camera>();
            c.x = 6f; c.face = -1; c.bridge.loadX = c.x; c.bridge.loadAmount = 1f; c.bridge.Apply();
            follow.offset = new Vector3(-2.3f, 1.5f, -3.0f); follow.lookAhead = new Vector3(0f, 0.75f, 0f);
            const int W = 560, H = 700;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            void Snap(string name)
            {
                c.ApplyVisual();
                follow.Snap(0f);
                cam.Render(); cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                File.WriteAllBytes($"{dir}/{name}.png", tex.EncodeToPNG());
            }
            int i = 0;
            foreach (var m in c.parts.motions)
            {
                foreach (float f in new[] { 0.25f, 0.6f })
                {
                    float t = m.speed <= 0f ? 0f : m.start + (m.clip.length - m.start) * f;
                    HeroKit.Sample(c, m.action, t);
                    Snap($"{i:00}_{m.action}_{(f < 0.5f ? "a" : "b")}");
                }
                i++;
            }
            HeroKit.EquipById(c, "hat_bucket");
            HeroKit.EquipById(c, "backpack_brown");
            HeroKit.Sample(c, "stand", 0f);
            Snap("90_equip_front");
            HeroKit.Sample(c, "walk", 0.3f);
            c.face = 1; Snap("91_equip_back");
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Debug.Log("[ClayClimb] Motion stills saved to " + dir);
        }
    }
}
