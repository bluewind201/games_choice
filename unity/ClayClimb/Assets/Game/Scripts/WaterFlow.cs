using UnityEngine;

namespace ClayClimb
{
    /// <summary>Scrolls the water's ripple normal map so the highlights glitter and flow.</summary>
    public class WaterFlow : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.02f, -0.12f);
        Material mat;
        void Start() { var r = GetComponent<Renderer>(); if (r != null) mat = r.material; }
        void Update()
        {
            if (mat == null) return;
            var o = speed * Time.time;
            mat.SetTextureOffset("_BaseMap", o);
            mat.SetTextureOffset("_BumpMap", o);
        }
    }
}
