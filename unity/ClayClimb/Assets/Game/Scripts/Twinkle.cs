using UnityEngine;

namespace ClayClimb
{
    /// <summary>Makes the little water glints pop in and out so the stream sparkles.</summary>
    public class Twinkle : MonoBehaviour
    {
        Transform[] kids; Vector3[] baseScale; float[] phase;
        void Start()
        {
            int n = transform.childCount;
            kids = new Transform[n]; baseScale = new Vector3[n]; phase = new float[n];
            for (int i = 0; i < n; i++) { kids[i] = transform.GetChild(i); baseScale[i] = kids[i].localScale; phase[i] = Random.value * 10f; }
        }
        void Update()
        {
            if (kids == null) return;
            for (int i = 0; i < kids.Length; i++)
            {
                float t = Mathf.Sin(Time.time * (2.5f + (i % 5) * 0.7f) + phase[i]);
                kids[i].localScale = baseScale[i] * Mathf.Clamp01(t * 1.6f);
            }
        }
    }
}
