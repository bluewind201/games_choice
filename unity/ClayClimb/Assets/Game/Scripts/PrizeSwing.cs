using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// Lets a worn prize swing on the body: the object hangs from this pivot and a weighted tip lags behind the body's moves
    /// (a tiny spring bone), so the water gourd, the stamp, the towel and the wings bob and sway as the hero walks and climbs.
    /// Wings can also flap: a slow beat round the pivot's up axis, faster while the hero moves.
    /// </summary>
    [DefaultExecutionOrder(10000)] // after the body has been posed for the frame
    public class PrizeSwing : MonoBehaviour
    {
        [Tooltip("Local direction from the pivot to the weight, at rest")] public Vector3 restDir = Vector3.down;
        public float length = 0.3f;
        [Tooltip("Pull back to rest (1/s²)")] public float stiffness = 60f;
        [Tooltip("Share of speed kept each 1/60 s")] [Range(0, 1)] public float keep = 0.9f;
        [Tooltip("Extra pull along world down (m/s²)")] public float gravity = 4f;
        public float maxAngle = 35f;
        [Header("Flap (wings)")]
        public float flapAngle = 0f; public float flapSpeed = 4f; public float flapSign = 1f;

        Quaternion restLocal; Vector3 tip, prevTip, lastPos; bool ready; float phase, moveAmt;

        void OnEnable() { ready = false; }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var parent = transform.parent; if (parent == null) return;
            if (!ready) { restLocal = transform.localRotation; ResetTip(); ready = true; }
            Quaternion restWorld = parent.rotation * restLocal;
            Vector3 pivot = transform.position;
            Vector3 restTip = pivot + restWorld * restDir.normalized * length;

            // verlet weight: keeps its speed, is pulled to rest and down, stays on its string
            float k = Mathf.Pow(keep, dt * 60f);
            Vector3 vel = (tip - prevTip) * k;
            prevTip = tip;
            tip += vel + ((restTip - tip) * stiffness + Vector3.down * gravity) * dt * dt;
            Vector3 dir = tip - pivot; if (dir.sqrMagnitude < 1e-8f) dir = restTip - pivot;
            Vector3 rd = (restTip - pivot).normalized;
            float ang = Vector3.Angle(rd, dir);
            if (ang > maxAngle) dir = Vector3.Slerp(rd, dir.normalized, maxAngle / ang);
            tip = pivot + dir.normalized * length;
            Quaternion swing = Quaternion.FromToRotation(rd, dir.normalized);

            // flap: a gentle beat, livelier while the body moves
            float speed = (pivot - lastPos).magnitude / dt; lastPos = pivot;
            moveAmt = Mathf.Lerp(moveAmt, Mathf.Clamp01(speed / 2f), 1f - Mathf.Exp(-dt * 4f));
            Quaternion flap = Quaternion.identity;
            if (flapAngle > 0f)
            {
                phase += dt * flapSpeed * (1f + moveAmt * 1.5f);
                flap = Quaternion.AngleAxis(flapSign * Mathf.Sin(phase) * flapAngle * (0.6f + 0.8f * moveAmt), restWorld * Vector3.up);
            }
            transform.rotation = flap * swing * restWorld;
        }

        void ResetTip()
        {
            var parent = transform.parent;
            tip = prevTip = transform.position + parent.rotation * restLocal * restDir.normalized * length;
            lastPos = transform.position;
        }
    }
}
