using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ClayClimb.EditorTools
{
    /// <summary>
    /// Clay trees modelled from the approved concept pictures (Assets/Game/Props/Trees/clay_*.glb).
    /// The maple comes in three leaf colours made by shifting the hue of the red leaves in its texture.
    /// </summary>
    public static class TreeKit
    {
        const string Dir = "Assets/Game/Props/Trees";
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static bool Has(string kind) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/clay_{kind}.glb") != null;

        /// <summary>Places one tree with its foot at basePos, scaled to the given height. variant: 0 red, 1 orange, 2 yellow (maple only).</summary>
        public static GameObject Spawn(string kind, Vector3 basePos, float height, Transform parent, float yaw, int variant = 0)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/clay_{kind}.glb");
            if (prefab == null) return null;
            var go = (GameObject)Object.Instantiate(prefab);
            go.name = kind == "pine" ? "Pine" : "Maple";
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { Object.DestroyImmediate(go); return null; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float k = height / Mathf.Max(0.001f, b.size.y);
            go.transform.localScale = Vector3.one * k;
            go.transform.position = basePos - new Vector3(b.center.x * k, b.min.y * k + height * 0.015f, b.center.z * k);
            var mat = MatFor(kind, kind == "maple" ? variant % 3 : 0, rs[0].sharedMaterial);
            foreach (var r in rs) { var arr = r.sharedMaterials; for (int i = 0; i < arr.Length; i++) arr[i] = mat; r.sharedMaterials = arr; }
            return go;
        }

        static Material MatFor(string kind, int variant, Material src)
        {
            string key = $"Tree_{kind}_{variant}";
            if (mats.TryGetValue(key, out var have) && have != null) return have;
            Texture baseTex = null, normal = null;
            foreach (var n in src.GetTexturePropertyNames())
            {
                var t = src.GetTexture(n); if (t == null) continue;
                string l = n.ToLowerInvariant();
                if (l.Contains("normal") || l.Contains("bump")) normal = t;
                else if (baseTex == null && (l.Contains("basecolor") || l.Contains("basemap") || l.Contains("maintex"))) baseTex = t;
            }
            if (baseTex == null) baseTex = src.mainTexture;
            float shift = variant == 1 ? 17f : variant == 2 ? 34f : 0f;
            if (shift > 0 && baseTex != null) baseTex = Shifted(baseTex, $"{Dir}/clay_{kind}_hue{variant}.png", shift);
            var m = ClayKit.Mat(key, Color.white, 0.26f, 0f);
            m.SetTexture("_BaseMap", baseTex); m.SetTextureScale("_BaseMap", Vector2.one);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_EmissionColor", new Color(0.03f, 0.02f, 0.015f));
            EditorUtility.SetDirty(m);
            mats[key] = m; return m;
        }

        /// <summary>Copy of the texture with the red leaves turned toward orange or yellow; bark and shadows are left alone.</summary>
        static Texture Shifted(Texture src, string path, float deg)
        {
            var done = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (done != null) return done;
            int w = Mathf.Min(src.width, 1024), h = Mathf.Min(src.height, 1024);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                Color.RGBToHSV(px[i], out float hh, out float s, out float v);
                float hd = hh * 360f; if (hd > 180f) hd -= 360f;                 // red sits around 0
                float wgt = Mathf.Clamp01((14f - Mathf.Abs(hd - 2f)) / 5f) * Mathf.Clamp01((s - 0.5f) / 0.15f);
                if (wgt <= 0f) continue;
                var c = Color.HSVToRGB(Mathf.Repeat((hd + deg * wgt) / 360f, 1f), s, Mathf.Min(1f, v * (1f + 0.1f * wgt * deg / 34f)));
                c.a = px[i].a; px[i] = c;
            }
            tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
