using System.Collections.Generic;
using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// A character put together from parts: a body, a set of motions (Animator states named by
    /// game action) and equipment hung on named slots. Swap any part without touching the others.
    /// </summary>
    public class CharacterParts : MonoBehaviour
    {
        [System.Serializable] public class Slot { public string name; public Transform bone; public GameObject item; public string itemId; }
        [System.Serializable] public class Motion { public string action; public AnimationClip clip; public float start, speed = 1f; public bool loop; }

        public string characterId;
        public Animator animator;
        public List<Slot> slots = new List<Slot>();
        public List<Motion> motions = new List<Motion>();

        public Slot Find(string slot) => slots.Find(s => s.name == slot);
        public Motion Get(string action) => motions.Find(m => m.action == action);
        public bool Has(string action) => Get(action) != null;

        public void Unequip(string slot)
        {
            var s = Find(slot);
            if (s == null || s.item == null) return;
            if (Application.isPlaying) Destroy(s.item); else DestroyImmediate(s.item);
            s.item = null; s.itemId = null;
        }

        /// <summary>Hangs an object (already placed in the world) on a slot, replacing whatever was there.</summary>
        public void Equip(string slot, GameObject item, string id)
        {
            var s = Find(slot);
            if (s == null || s.bone == null || item == null) return;
            Unequip(slot);
            item.transform.SetParent(s.bone, true);
            s.item = item; s.itemId = id;
        }
    }
}
