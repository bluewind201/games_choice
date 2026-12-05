using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// Procedural sagging rope bridge. The bridge runs along local +X from 0 to length.
    /// Planks are moved every frame: catenary sag + dip under the player + sideways sway.
    /// </summary>
    public class RopeBridge : MonoBehaviour
    {
        public enum PlankState { Ok, Rotten, Missing, Broken }

        [Header("Shape")]
        public float length = 30f;
        public float spacing = 0.5f;
        public float width = 1.2f;
        public float sag = 1.6f;
        public float railHeight = 1.0f;

        [Header("Parts (filled by the scene builder)")]
        public Transform[] planks;
        public PlankState[] states;
        public bool[] known;
        public LineRenderer leftRail, rightRail, leftDeckRope, rightDeckRope;
        public LineRenderer[] hangers;
        public Material rottenKnownMaterial;

        [Header("Live state")]
        public float swayZ;        // sideways offset at the middle of the bridge (m)
        public float swayVel;
        public float loadX = -100f; // where the player stands (local x)
        public float loadAmount;    // 0..1
        float bounce, bounceVel;    // vertical spring when landing
        float time;

        public int Count => planks == null ? 0 : planks.Length;

        public int PlankIndexAt(float x) => Mathf.RoundToInt(x / spacing);

        public bool OnBridge(float x) => x >= 0f && x <= length;

        public PlankState StateAt(float x)
        {
            int i = PlankIndexAt(x);
            if (i < 0 || i >= Count) return PlankState.Ok;
            return states[i];
        }

        /// <summary>Deck height/side offset in bridge-local space.</summary>
        public Vector3 DeckLocal(float x)
        {
            float t = Mathf.Clamp01(x / length);
            float shape = Mathf.Sin(Mathf.PI * t);
            float y = -sag * 4f * t * (1f - t);
            float d = x - loadX;
            y -= loadAmount * 0.35f * Mathf.Exp(-d * d / 10f) * shape;
            y += bounce * shape;
            float z = swayZ * shape;
            return new Vector3(x, y, z);
        }

        public Vector3 DeckWorld(float x) => transform.TransformPoint(DeckLocal(x));

        public Vector3 RailWorld(float x, int side)
        {
            Vector3 p = DeckLocal(x);
            float t = Mathf.Clamp01(x / length);
            // rails sag less than the deck
            p.y = p.y * 0.8f + railHeight + 0.15f * Mathf.Sin(Mathf.PI * t);
            p.z += side * width * 0.55f;
            return transform.TransformPoint(p);
        }

        public void Kick(float vertical) { bounceVel -= vertical; }

        public void Push(float sideways) { swayVel += sideways; }

        /// <summary>Advance bridge physics. wind = sideways force (m/s^2).</summary>
        public void Step(float dt, float wind)
        {
            time += dt;
            const float k = 6f, c = 1.6f;
            swayVel += (-k * swayZ - c * swayVel + wind) * dt;
            swayZ += swayVel * dt;
            swayZ = Mathf.Clamp(swayZ, -1.2f, 1.2f);

            const float kb = 40f, cb = 3f;
            bounceVel += (-kb * bounce - cb * bounceVel) * dt;
            bounce += bounceVel * dt;
        }

        public void Break(int i)
        {
            if (i < 0 || i >= Count || states[i] == PlankState.Missing || states[i] == PlankState.Broken) return;
            states[i] = PlankState.Broken;
            var p = planks[i];
            if (p == null) return;
            if (!Application.isPlaying) { p.gameObject.SetActive(false); return; }
            // drop a loose copy and hide the original
            var falling = Instantiate(p.gameObject, p.position, p.rotation);
            falling.name = "FallingPlank";
            var rb = falling.AddComponent<Rigidbody>();
            rb.AddTorque(Random.insideUnitSphere * 3f, ForceMode.VelocityChange);
            Destroy(falling, 4f);
            p.gameObject.SetActive(false);
        }

        public void Reveal(int i)
        {
            if (i < 0 || i >= Count) return;
            known[i] = true;
            if (states[i] == PlankState.Rotten && rottenKnownMaterial != null && planks[i] != null)
                planks[i].GetComponent<Renderer>().sharedMaterial = rottenKnownMaterial;
        }

        void LateUpdate() => Apply();

        /// <summary>Move all visual parts to the current shape.</summary>
        public void Apply()
        {
            for (int i = 0; i < Count; i++)
            {
                var p = planks[i];
                if (p == null || !p.gameObject.activeSelf) continue;
                float x = i * spacing;
                Vector3 a = DeckWorld(x - 0.05f), b = DeckWorld(x + 0.05f);
                Vector3 fwd = (b - a).normalized;
                Vector3 side = transform.forward;
                p.position = DeckWorld(x);
                // plank local X = along the bridge (follows slope), Y = up, Z = across
                p.rotation = Quaternion.LookRotation(side, Vector3.Cross(side, fwd));
            }
            FillLine(leftRail, x => RailWorld(x, 1));
            FillLine(rightRail, x => RailWorld(x, -1));
            FillLine(leftDeckRope, x => DeckWorld(x) + transform.forward * width * 0.55f);
            FillLine(rightDeckRope, x => DeckWorld(x) - transform.forward * width * 0.55f);
            if (hangers != null)
            {
                int n = hangers.Length / 2;
                for (int j = 0; j < n; j++)
                {
                    float x = length * (j + 1) / (n + 1);
                    SetHanger(hangers[j * 2], x, 1);
                    SetHanger(hangers[j * 2 + 1], x, -1);
                }
            }
        }

        void SetHanger(LineRenderer lr, float x, int side)
        {
            if (lr == null) return;
            lr.positionCount = 2;
            lr.SetPosition(0, DeckWorld(x) + transform.forward * side * width * 0.55f);
            lr.SetPosition(1, RailWorld(x, side));
        }

        void FillLine(LineRenderer lr, System.Func<float, Vector3> f)
        {
            if (lr == null) return;
            const int n = 40;
            lr.positionCount = n + 1;
            for (int i = 0; i <= n; i++) lr.SetPosition(i, f(length * i / n));
        }
    }
}
