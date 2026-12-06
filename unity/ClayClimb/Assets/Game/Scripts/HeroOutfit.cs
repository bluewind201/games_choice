using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// The odd things the hero wins in bets and wears from then on. The builder hangs every one of them on the body,
    /// switched off; this shows the ones the Journey says have been won.
    /// </summary>
    public class HeroOutfit : MonoBehaviour
    {
        public string[] ids; public GameObject[] items;
        void Start() { if (Application.isPlaying) Refresh(); }
        public void Refresh() { for (int i = 0; i < items.Length; i++) if (items[i] != null) items[i].SetActive(Journey.items.Contains(ids[i])); }
        /// <summary>For stills: everything on, or everything off.</summary>
        public void ShowAll(bool on) { foreach (var g in items) if (g != null) g.SetActive(on); }
        public static void RefreshAll() { if (!Application.isPlaying) return; foreach (var o in FindObjectsByType<HeroOutfit>(FindObjectsSortMode.None)) o.Refresh(); }
    }
}
