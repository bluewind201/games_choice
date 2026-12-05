using System.Text;
using UnityEditor;
using UnityEngine;

namespace ClayClimb.EditorTools
{
    public static class HeroInspect
    {
        public static void Run()
        {
            var sb = new StringBuilder();
            foreach (var n in new[] { "walk", "idle", "run" })
            {
                string path = $"Assets/Game/Characters/Hero/hero_{n}.glb";
                var imp = AssetImporter.GetAtPath(path);
                sb.AppendLine($"== {path} importer={imp?.GetType().FullName}");
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                    sb.AppendLine($"   sub {o.GetType().Name} '{o.name}'" + (o is AnimationClip c ? $" legacy={c.legacy} len={c.length:0.00}" : ""));
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    sb.AppendLine($"   renderer {r.name} bounds={r.bounds.size} mats={r.sharedMaterials.Length} shader={r.sharedMaterial?.shader.name}");
                sb.AppendLine("   comps: " + string.Join(",", System.Array.ConvertAll(go.GetComponents<Component>(), x => x.GetType().Name)));
                if (n == "walk") Dump(go.transform, 0, sb);
            }
            System.IO.File.WriteAllText("D:/Unity/hero_inspect.txt", sb.ToString());
        }

        static void Dump(Transform t, int d, StringBuilder sb)
        {
            if (d > 8) return;
            sb.AppendLine(new string(' ', d * 2) + t.name + $"  pos={t.localPosition} scale={t.localScale}");
            foreach (Transform c in t) Dump(c, d + 1, sb);
        }
    }
}
