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
        [Tooltip("The body, and its mesh with the office backpack pressed flat (worn under the herb basket)")]
        public SkinnedMeshRenderer body; public Mesh bodyMesh, bodyFlatBag;
        void Start() { if (Application.isPlaying) Refresh(); }
        public void Refresh() { for (int i = 0; i < items.Length; i++) if (items[i] != null) items[i].SetActive(Journey.items.Contains(ids[i])); Backpack(); }
        /// <summary>For stills: everything on, or everything off.</summary>
        public void ShowAll(bool on) { foreach (var g in items) if (g != null) g.SetActive(on); Backpack(); }
        /// <summary>The basket goes on where the office backpack was: while it is worn, the backpack is pressed flat under it.</summary>
        void Backpack()
        {
            if (body == null || bodyMesh == null || bodyFlatBag == null) return;
            int b = System.Array.IndexOf(ids, "basket");
            bool basket = b >= 0 && items[b] != null && items[b].activeSelf;
            var want = basket ? bodyFlatBag : bodyMesh;
            if (body.sharedMesh != want) body.sharedMesh = want;
        }
        public static void RefreshAll() { if (!Application.isPlaying) return; foreach (var o in FindObjectsByType<HeroOutfit>(FindObjectsSortMode.None)) o.Refresh(); }
    }
}
