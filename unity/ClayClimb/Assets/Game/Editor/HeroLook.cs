using System.Text;
using UnityEditor;
using UnityEngine;

namespace ClayClimb.EditorTools
{
    public static class HeroLook
    {
        public static void Dump()
        {
            var sb = new StringBuilder();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Characters/Hero/hero_walk.glb");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    sb.AppendLine($"renderer {r.name} mat {m.name} shader {m.shader.name}");
                    foreach (var p in m.GetTexturePropertyNames())
                    {
                        var t = m.GetTexture(p);
                        if (t != null) sb.AppendLine($"   {p}: {t.name} {t.width}x{t.height} {(t as Texture2D)?.format} mips={(t as Texture2D)?.mipmapCount} filter={t.filterMode} aniso={t.anisoLevel}");
                    }
                    foreach (var p in new[] { "baseColorFactor", "_BaseColor", "roughnessFactor", "metallicFactor", "_Smoothness", "_Metallic" })
                        if (m.HasProperty(p)) sb.AppendLine($"   {p} = " + (p.Contains("Color") ? m.GetColor(p).ToString() : m.GetFloat(p).ToString()));
                }
            System.IO.File.WriteAllText("D:/Unity/hero_look.txt", sb.ToString());
        }
    }
}
