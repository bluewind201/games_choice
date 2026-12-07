using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// A rope simulated by the physics engine: a chain of capsule rigid bodies linked by joints.
    /// It hangs from its start point, can be fixed or sprung at its far end, and hands hold it through
    /// kinematic "pin" bodies jointed to the piece they grip. The chain lives in one depth plane.
    /// </summary>
    public class RopeChain
    {
        public Rigidbody[] seg; public int n; public float l; public Vector3 start;
        public float Length => n * l;
        readonly Rigidbody[] pin = new Rigidbody[3]; readonly ConfigurableJoint[] pj = new ConfigurableJoint[3];
        readonly Transform root; Joint endJoint; bool endSprung;
        const RigidbodyConstraints Flat = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;

        public RopeChain(Transform parent, string name, Vector3[] path, int count, float radius, float mass, float damping, bool collide, float bend = 0.3f)
        {
            root = new GameObject(name).transform; root.SetParent(parent, false);
            n = count; seg = new Rigidbody[n]; start = path[0];
            float total = 0; for (int i = 0; i + 1 < path.Length; i++) total += Vector3.Distance(path[i], path[i + 1]);
            l = total / n;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("piece" + i); go.transform.SetParent(root, false);
                var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.linearDamping = damping; rb.angularDamping = 0.6f;
                rb.constraints = Flat; rb.solverIterations = 40; rb.solverVelocityIterations = 8; rb.maxDepenetrationVelocity = 3f;
                rb.interpolation = RigidbodyInterpolation.None; rb.sleepThreshold = 0f; rb.maxLinearVelocity = 14f; rb.maxAngularVelocity = 25f;
                if (collide)
                {
                    var c = go.AddComponent<CapsuleCollider>(); c.direction = 1; c.radius = radius; c.height = l + radius * 2;
                }
                seg[i] = rb;
            }
            // the joints are made with the chain laid straight, so "straight" is their rest shape (a little bending stiffness keeps kinks out)
            Lay(new[] { start, start + Vector3.down * total });
            for (int i = 0; i < n; i++)
            {
                var j = seg[i].gameObject.AddComponent<ConfigurableJoint>(); j.autoConfigureConnectedAnchor = false;
                j.anchor = new Vector3(0, -l * 0.5f, 0);
                if (i == 0) j.connectedAnchor = start; else { j.connectedBody = seg[i - 1]; j.connectedAnchor = new Vector3(0, l * 0.5f, 0); }
                Lock(j);
                if (i > 0 && bend > 0)
                {
                    j.rotationDriveMode = RotationDriveMode.Slerp;
                    j.slerpDrive = new JointDrive { positionSpring = bend, positionDamper = bend * 0.08f, maximumForce = 1000f };
                }
            }
            Lay(path);
            if (collide)
                for (int i = 0; i < n; i++) for (int k = i + 1; k < n; k++)
                    Physics.IgnoreCollision(seg[i].GetComponent<Collider>(), seg[k].GetComponent<Collider>());
        }
        static void Lock(ConfigurableJoint j)
        {
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = 0.01f; j.projectionAngle = 180f;
        }

        static Vector3 OnPath(Vector3[] path, float arc)
        {
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float d = Vector3.Distance(path[i], path[i + 1]);
                if (arc <= d || i + 2 == path.Length) return d < 1e-6f ? path[i] : Vector3.LerpUnclamped(path[i], path[i + 1], arc / d);
                arc -= d;
            }
            return path[path.Length - 1];
        }
        /// <summary>Puts the whole chain along a line of points, at rest.</summary>
        public void Lay(Vector3[] path)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 a = OnPath(path, l * i), b = OnPath(path, l * (i + 1)), d = b - a;
                var t = seg[i].transform; t.position = (a + b) * 0.5f;
                t.rotation = d.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(Vector3.up, d.normalized) : Quaternion.identity;
                seg[i].position = t.position; seg[i].rotation = t.rotation;
                if (!seg[i].isKinematic) { seg[i].linearVelocity = Vector3.zero; seg[i].angularVelocity = Vector3.zero; }
            }
        }

        public Vector3 Knot(int i)
        {
            if (i < n) { var t = seg[i].transform; return t.position - t.up * (l * 0.5f); }
            var e = seg[n - 1].transform; return e.position + e.up * (l * 0.5f);
        }
        public Vector3 PointAt(float arc)
        {
            arc = Mathf.Clamp(arc, 0, Length); int i = Mathf.Min(n - 1, (int)(arc / l));
            var t = seg[i].transform; return t.position + t.up * (arc - i * l - l * 0.5f);
        }
        /// <summary>For a rope that runs left to right: how far along it the given x is, and its height there.</summary>
        public float ArcAtX(float x)
        {
            Vector3 a = Knot(0);
            for (int i = 0; i < n; i++)
            {
                Vector3 b = Knot(i + 1);
                if (x <= b.x || i == n - 1) return l * (i + Mathf.Clamp01((x - a.x) / Mathf.Max(1e-4f, b.x - a.x)));
                a = b;
            }
            return Length;
        }
        public float YAtX(float x) => PointAt(ArcAtX(x)).y;

        // ---- far end
        public void FixEnd(Vector3 world, float spring, float damper)
        {
            bool sprung = spring > 0;
            if (endJoint != null && endSprung != sprung) FreeEnd();
            if (endJoint == null)
            {
                var go = seg[n - 1].gameObject; endSprung = sprung;
                if (sprung) { var s = go.AddComponent<SpringJoint>(); s.minDistance = 0; s.maxDistance = 0; s.tolerance = 0; endJoint = s; }
                else { var c = go.AddComponent<ConfigurableJoint>(); Lock(c); endJoint = c; }
                endJoint.autoConfigureConnectedAnchor = false; endJoint.anchor = new Vector3(0, l * 0.5f, 0);
            }
            endJoint.connectedAnchor = world;
            if (sprung) { var s = (SpringJoint)endJoint; s.spring = spring; s.damper = damper; }
        }
        public void FreeEnd() { if (endJoint != null) { Object.DestroyImmediate(endJoint); endJoint = null; } }

        // ---- hands
        public void Pin(int slot, float arc, Vector3 world, bool teleport)
        {
            arc = Mathf.Clamp(arc, 0.01f, Length - 0.01f); int i = Mathf.Min(n - 1, (int)(arc / l));
            if (pin[slot] == null)
            {
                var go = new GameObject("pin" + slot); go.transform.SetParent(root, false);
                pin[slot] = go.AddComponent<Rigidbody>(); pin[slot].isKinematic = true; teleport = true;
            }
            if (pj[slot] == null)
            {
                pin[slot].transform.position = world; pin[slot].position = world; teleport = true;
                pj[slot] = pin[slot].gameObject.AddComponent<ConfigurableJoint>(); pj[slot].autoConfigureConnectedAnchor = false; pj[slot].anchor = Vector3.zero; Lock(pj[slot]);
            }
            if (pj[slot].connectedBody != seg[i]) pj[slot].connectedBody = seg[i];
            pj[slot].connectedAnchor = new Vector3(0, arc - i * l - l * 0.5f, 0);
            if (teleport) { pin[slot].transform.position = world; pin[slot].position = world; } else pin[slot].MovePosition(world);
        }
        public void Unpin(int slot) { if (pj[slot] != null) { Object.DestroyImmediate(pj[slot]); pj[slot] = null; } }
        public bool Pinned(int slot) => pj[slot] != null;

        // ---- forces (call before every physics step: forces last one step)
        /// <summary>Draws a free rope toward the straight line the game rules use for it.</summary>
        public void Guide(Vector3 from, Vector3 dir, float pull, float damp)
        {
            for (int i = 0; i < n; i++)
                seg[i].AddForce((from + dir * (l * (i + 0.5f)) - seg[i].position) * pull - seg[i].linearVelocity * damp, ForceMode.Acceleration);
        }
        public void Push(float arc, Vector3 f, ForceMode mode)
        {
            arc = Mathf.Clamp(arc, 0, Length - 1e-3f); int i = Mathf.Min(n - 1, (int)(arc / l));
            seg[i].AddForceAtPosition(f, PointAt(arc), mode);
        }

        public void Draw(Transform[] vis, float w)
        {
            if (vis == null) return;
            for (int i = 0; i < vis.Length; i++)
            {
                var v = vis[i]; if (v == null) continue;
                if (i >= n) { v.localScale = Vector3.zero; continue; }
                var t = seg[i].transform; v.position = t.position; v.rotation = t.rotation; v.localScale = new Vector3(w, l * 0.52f, w);
            }
        }
    }
}
