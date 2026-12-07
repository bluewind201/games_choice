using UnityEngine;
using UnityEngine.InputSystem;

namespace ClayClimb
{
    /// <summary>
    /// Plays the climbing course: feeds the keyboard to ClimbSim (the tested rules) and shows the result
    /// with the clay hero. The sim works in the prototype's pixels; here 1 pixel = S metres.
    /// Keys: ← → ↑ ↓, Z left hand, X right hand, C jump / leg lock / brake, R restart.
    /// </summary>
    public class ClimbCourse : MonoBehaviour
    {
        public const float S = 0.0115f, TopY = 1300f;
        public static Vector3 W(float x, float y, float z = 0) => new Vector3(x * S, (TopY - y) * S, z);
        public static Vector3 W(Vector2 p, float z = 0) => W(p.x, p.y, z);

        [Header("Hero")]
        public Transform model;
        public CharacterParts parts;
        public Transform hips, armL, foreL, handL, armR, foreR, handR, upLegL, legL, footL, upLegR, legR, footR;
        [Header("Scene pieces made by the builder")]
        public Transform[] holds;           // same order as ClimbSim.HOLDS
        public Transform rope0, rope1, rapTop, rapBottom;      // old single-piece ropes (unused when the chains below are set)
        public Transform[] rope0Segs, rope1Segs, rapSegs, travSegs;   // ropes as chains of short pieces
        public ClimbTuning tuning;
        public LineRenderer cursorL, cursorR;
        public Transform cam;
        public Vector3 camOffset = new Vector3(-1.6f, 1.5f, -17.5f);
        float camD = 0.6f, camSide = 1f, pushX, tiltNow;
        public bool useKeyboard = true;

        [Header("Quest: a generated wall (off = the first full course)")]
        public bool wallMode; public ClimbSim.WallSpec wall;
        public ClimbSim sim;
        [Header("Race: a second climber on the same wall")]
        public ClimbCourse rival;          // on the player's course: the computer climber racing it
        public ClimbCourse rivalOf;        // on the computer climber: whose wall it shares
        public string climberName = "";
        public float rivalLane = 500f;     // where the computer climber starts up the wall (sim x)
        public float rivalThink = 1.5f;    // seconds it looks around after each grip: bigger = slower climber
        ClimbBot brain; ClimbSim brainFor; int lastRestarts;
        public int raceWinner;             // 0 = still going, 1 = the player, 2 = the rival
        ClimbSim NewSim()
        {
            if (rivalOf != null) { var r = new ClimbSim(rivalOf.wall); r.ShareWall(rivalOf.Sim); r.startX = 60; r.Reset(); return r; }
            return wallMode && wall != null ? new ClimbSim(wall) : new ClimbSim();
        }
        /// <summary>The computer climber's keys for one sim step.</summary>
        public ClimbKeys BrainKeys(float dt)
        {
            var m = Sim; if (brain == null || brainFor != m) { brain = new ClimbBot(m) { laneX = rivalLane, think = rivalThink, careful = true }; brainFor = m; }
            return brain.Keys(dt);
        }
        public ClimbSim Sim { get { if (sim == null) sim = NewSim(); return sim; } }

        // look
        public const float WallGap = 0.34f;   // body stands this far in front of a wall face
        const float MaxArmStretch = 1.45f, FreeArmStretch = 1.18f, MaxLegStretch = 1.2f;
        string action = "stand"; float actionT; Transform[] bones; Quaternion[] snap, pre; float blendT;
        Vector3 visOff; float yaw = 90f, zNow; bool zInit;
        Vector3[] holdBase;
        // rope chains (positions of the knots between the pieces)
        RopeChain[] hang = new RopeChain[2]; RopeChain chRap, chTrav; Transform physRoot; ClimbSim ropeSim;
        // traverse rope: extra sag under the climber's weight, with a spring
        float legSw, legSwV, stepKick; int lastGrabs;
        // feet on the wall
        Vector3[] footCur = new Vector3[2], footFrom = new Vector3[2], footTo = new Vector3[2]; float[] footT = { 1, 1 }; bool footInit; bool lastHandLeft;
        // ledge climb
        float mantleT; Vector3 mantleFrom; ClimbSim.S prevS; int prevN, prevHurts; Vector3 prevModelPos;
        ClimbTuning T { get { if (tuning == null) tuning = ScriptableObject.CreateInstance<ClimbTuning>(); return tuning; } }
        GUIStyle big, small, popStyle; Texture2D white;

        void Awake()
        {
            if (rivalOf != null) { sim = null; return; }      // made on first use, once the player's wall exists
            sim = NewSim(); if (Application.isPlaying) Physics.simulationMode = SimulationMode.Script;   // ropes are stepped from Pose()
        }
        void OnDestroy() { if (Application.isPlaying && rivalOf == null) Physics.simulationMode = SimulationMode.FixedUpdate; }

        int journeyRestarts; bool journeyInit; float doneFor;
        /// <summary>Hearts and the clock travel with the hero from place to place; out of hearts sends them back to the last shelter; at the flag Enter goes on. True = the scene is being left.</summary>
        bool JourneyTick(Keyboard k)
        {
            if (!Application.isPlaying) return false;
            var m = Sim;
            if (!journeyInit) { journeyInit = true; journeyRestarts = m.restarts; if (Journey.hearts > 0) m.hearts = Journey.hearts; }
            if (m.restarts != journeyRestarts) { journeyRestarts = m.restarts; if (Journey.BackToShelter()) return true; }
            Journey.hearts = m.hearts;
            if (!m.done) { Journey.time += Time.deltaTime; doneFor = 0; return false; }
            doneFor += Time.deltaTime;
            bool go = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (Journey.auto && doneFor > 0.6f);
            if (!go || !Journey.OnTheWay) return false;
            if (npc == null && Journey.HasNext) { Journey.Next(); return true; }
            if (Journey.AtSummit && (npc == null || (npc.ended && npc.endedFor > 0.5f)) && !Journey.auto) { Journey.Restart(); return true; }
            return false;
        }
        /// <summary>The whole mountain is climbed: the last talk is over at the top of the last wall.</summary>
        public bool SummitDone => Sim.done && Application.isPlaying && Journey.AtSummit && (npc == null || npc.ended);
        void Update()
        {
            var k = Keyboard.current;
            if (rivalOf != null)
            {   // the computer climber plays with the same seven keys
                var rm = Sim; rm.handSpeed = T.handSpeed; rm.pullSpeed = T.pullSpeed;
                for (float left = Mathf.Min(Time.deltaTime, 0.05f); left > 1e-6f; left -= 1f / 120f) { float h = Mathf.Min(1f / 120f, left); rm.Step(h, BrainKeys(h)); }
                return;
            }
            if (k != null && k.rKey.wasPressedThisFrame) { sim = NewSim(); visOff = Vector3.zero; raceWinner = 0; if (rival != null) rival.sim = null; journeyInit = false; }
            if (JourneyTick(k)) return;
            if (rival != null && Sim.restarts != lastRestarts) { lastRestarts = Sim.restarts; raceWinner = 0; rival.sim = null; }   // out of hearts: the race starts over too
            if (rival != null && raceWinner == 0)
            {
                raceWinner = Sim.done ? 1 : rival.Sim.done ? 2 : 0; if (raceWinner == 2) Sim.LoseRace(rival.climberName);
                var here = Application.isPlaying ? Journey.Here : null;
                if (raceWinner != 0 && here != null && here.bet)
                {   // the race was a bet: the winner wears the prize
                    Journey.Result(raceWinner == 1);
                    if (raceWinner == 1) Sim.Say(here.itemName != null ? "내기 승리! '" + here.itemName + "' 획득!" : "내기 승리!", 3.5f);
                }
            }
            if (!useKeyboard || k == null) return;
            var keys = new ClimbKeys
            {
                u = k.upArrowKey.isPressed, d = k.downArrowKey.isPressed, l = k.leftArrowKey.isPressed, r = k.rightArrowKey.isPressed,
                z = k.zKey.isPressed, x = k.xKey.isPressed, c = k.cKey.isPressed,
            };
            StepSim(Mathf.Min(Time.deltaTime, 0.05f), keys);
        }

        public void StepSim(float dt, ClimbKeys keys)
        {
            var m = Sim; m.handSpeed = T.handSpeed; m.pullSpeed = T.pullSpeed; m.swingPump = T.swingPump; m.travGripScale = T.travGripScale;
            while (dt > 1e-6f) { float h = Mathf.Min(1f / 120f, dt); m.Step(h, keys); dt -= h; }
        }

        void LateUpdate() { Pose(Time.deltaTime); }

        // ------------------------------------------------------------------ where things are in depth
        /// <summary>The course is a side view; platforms sit at different depths so walls can stand behind the path.</summary>
        public static float PlatZ(int pl) => pl == 0 ? 0f : pl == 6 ? 1.8f : 0.9f;
        float WantZ()
        {
            var m = Sim;
            if (!m.classic)
            {
                if (m.s == ClimbSim.S.Ground) return m.pl == m.goalPl ? 0.9f : 0f;   // the shelf is in the climbing plane
                // hands on the lip of the shelf: the body comes out from under it, so the way up is over the edge and not through the rock
                int lips = (OnLedgeLip(m.HL.g) ? 1 : 0) + (OnLedgeLip(m.HR.g) ? 1 : 0);
                return lips == 2 ? LedgeFront - 0.3f : lips == 1 ? LedgeFront - 0.1f : -OverOut(m, m.B.y - 20);
            }
            if (m.s == ClimbSim.S.Ground) return PlatZ(m.pl);
            if (m.B.x < 800 && m.B.y > 690) return 0f;
            if (m.B.x > 2800 && m.B.y < 640) return 1.8f;
            return 0.9f;
        }
        /// <summary>Depth of the front of the shelf in the middle of a wall (the body climbs at 0, the wall face is at WallGap).</summary>
        public const float LedgeFront = -0.2f;
        /// <summary>Whoever waits at the top of this wall.</summary>
        public NpcSpot npc;
        /// <summary>How far the overhang of a generated wall sticks out of the face at this height: it leans out more the higher it goes, then steps back.</summary>
        public static float OverOut(ClimbSim m, float y)
        {
            if (m.classic || !m.WALLS[0].hasOver) return 0f; var w = m.WALLS[0];
            float u = (w.over1 - y) / (w.over1 - w.over0); return u < 0f || u > 1f ? 0f : 0.08f + 0.3f * u;
        }
        float leanNow;
        /// <summary>A hand on a hold lies over the top of the lump, in front of the rock, not in the middle of it.</summary>
        Vector3 OnTopOfHold(ClimbSim m, ClimbSim.Hand h, Vector3 at)
        {
            var g = h.g; if (g == null || g.kind != ClimbSim.GK.Hold || OnLedgeLip(g)) return at;
            float r = g.h.t == ClimbSim.HT.Crimp ? 6 : g.h.t == ClimbSim.HT.Rest ? 11 : g.h.t == ClimbSim.HT.Sloper ? 7 : 9;
            at.y += r * S * T.handOnHoldUp; at.z -= T.handOnHoldOut; return at;
        }
        bool OnLedgeLip(ClimbSim.Grab g)
        {
            var m = Sim; if (g == null || m.classic || m.ledgePl < 0) return false; var lp = m.PL[m.ledgePl];
            return (g.kind == ClimbSim.GK.Edge && g.pl == lp) || (g.kind == ClimbSim.GK.Hold && g.h.t == ClimbSim.HT.Top && Mathf.Abs(g.h.y - lp.y) < 20);
        }
        bool OnWallKind(ClimbSim.Grab g) => g != null && (g.kind == ClimbSim.GK.Hold || g.kind == ClimbSim.GK.Edge);

        // ------------------------------------------------------------------ pose
        void Cache()
        {
            if (bones != null || hips == null) return;
            bones = hips.parent.GetComponentsInChildren<Transform>();
            snap = new Quaternion[bones.Length]; pre = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) pre[i] = snap[i] = bones[i].localRotation;
            if (holds != null) { holdBase = new Vector3[holds.Length]; for (int i = 0; i < holds.Length; i++) if (holds[i] != null) holdBase[i] = holds[i].position; }
        }

        /// <summary>Puts the hero, ropes, markers and camera where the sim says. dt = 0 snaps (stills).</summary>
        public void Pose(float dt)
        {
            var m = Sim; Cache();
            if (model == null) return;
            bool snapNow = dt <= 0f || !zInit;
            int n = m.NGrab();
            bool rope = m.OnRopeKind() != null, wall = n > 0 && !rope;

            // ---- which motion
            string a;
            // ledge climb: coming off a wall or rope onto a top, the hero hauls up over the edge instead of popping onto it
            if (!snapNow && prevS == ClimbSim.S.Climb && prevN > 0 && m.s == ClimbSim.S.Ground && m.hurts == prevHurts && parts != null && parts.Has("climb_up"))
            { mantleT = T.ledgeClimbTime; mantleFrom = prevModelPos; }
            if (m.s != ClimbSim.S.Ground || snapNow) mantleT = 0;
            if (m.done) a = "cheer";
            else if (mantleT > 0) a = "climb_up";
            else if (m.s == ClimbSim.S.Ground) a = m.walk > 0 ? "walk" : "stand";
            else if (m.s == ClimbSim.S.Rappel || n > 0) a = "hang";
            else a = "fall";
            if (parts != null && !parts.Has(a)) a = "stand";
            if (a != action) { action = a; actionT = 0; if (!snapNow && pre != null) { System.Array.Copy(pre, snap, pre.Length); blendT = 0.14f; } }
            actionT += dt;
            foreach (var b in new[] { armL, armR, handL, handR, upLegL, upLegR, footL, footR }) if (b != null) b.localScale = Vector3.one;
            var mo = parts != null ? parts.Get(action) : null;
            if (mo != null && mo.clip != null)
            {
                float tt = mo.start + actionT * mo.speed;
                if (action == "climb_up" && mantleT > 0) tt = mo.clip.length * Mathf.Clamp01(actionT / Mathf.Max(0.05f, T.ledgeClimbTime));
                tt = mo.loop ? Mathf.Repeat(tt, mo.clip.length) : Mathf.Min(tt, mo.clip.length);
                ClipPose.Sample(mo.clip, model.gameObject, tt);
            }
            if (bones != null)
            {
                if (blendT > 0 && !snapNow) { float w = 1f - blendT / 0.14f; for (int i = 0; i < bones.Length; i++) bones[i].localRotation = Quaternion.Slerp(snap[i], bones[i].localRotation, w); blendT -= dt; }
                for (int i = 0; i < bones.Length; i++) pre[i] = bones[i].localRotation;
            }

            ClimbSim.Rope heldRope = null; int heldRi = 0;
            if (m.s == ClimbSim.S.Climb && m.OnRopeKind() == ClimbSim.GK.Rope)
            { heldRi = (m.HL.g != null && m.HL.g.kind == ClimbSim.GK.Rope ? m.HL.g : m.HR.g).ri; heldRope = m.ROPES[heldRi]; }
            bool onTrav = m.s == ClimbSim.S.Climb && m.OnRopeKind() == ClimbSim.GK.Trav, hookPose = onTrav && m.hook;
            // ---- depth and facing
            float wz = WantZ(); zNow = snapNow ? wz : Mathf.Lerp(zNow, wz, 1f - Mathf.Exp(-9f * dt)); zInit = true;
            float wantYaw = yaw;
            if (mantleT > 0) wantYaw = Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)) < 45f ? 0f : m.face > 0 ? 90f : -90f;
            else if (m.s == ClimbSim.S.Ground) wantYaw = m.face > 0 ? 90f : -90f;
            else if (m.s == ClimbSim.S.Rappel) wantYaw = -90f;
            else if (wall) wantYaw = 0f;
            else if (rope) wantYaw = m.OnRopeKind() == ClimbSim.GK.Trav ? 90f : 60f;
            yaw = snapNow ? wantYaw : Mathf.LerpAngle(yaw, wantYaw, 1f - Mathf.Exp(-12f * dt));
            float tilt = 0f;
            if (m.s == ClimbSim.S.Rappel) tilt = -24f;
            else if (heldRope != null)
            {   // on a hanging rope the body lines up with the rope, as a real climber's does
                tilt = Mathf.Atan2(m.B.x - heldRope.ax, m.B.y - 20 - heldRope.ay) * Mathf.Rad2Deg * 0.92f;
                tilt = Mathf.Clamp(tilt, -75f, 75f);
            }
            else if (hookPose) tilt = 66f;      // legs over the rope: the body lies back under it, head toward the hands
            else if (m.s == ClimbSim.S.Climb) tilt = Mathf.Clamp(m.v.x * 0.0006f, -0.5f, 0.5f) * -Mathf.Rad2Deg * (wall ? 0.5f : 1f);
            tiltNow = snapNow ? tilt : Mathf.LerpAngle(tiltNow, tilt, 1f - Mathf.Exp(-12f * dt)); tilt = tiltNow;
            // under the overhang the body hangs back from the rock
            float lean = m.s == ClimbSim.S.Climb && n > 0 && OverOut(m, m.B.y - 20) > 0f ? -18f : 0f;
            leanNow = snapNow ? lean : Mathf.Lerp(leanNow, lean, 1f - Mathf.Exp(-6f * dt));
            model.rotation = Quaternion.Euler(leanNow, 0, 0) * Quaternion.Euler(0, 0, tilt) * Quaternion.Euler(0, yaw, 0);
            model.localScale = Vector3.one;

            // ---- traverse rope: the lower body sways after every hand move
            if (onTrav && m.grabs != lastGrabs) { legSwV += T.travLegSwing * 9f; stepKick = T.travStepKick; }
            lastGrabs = m.grabs;
            if (snapNow) { legSw = 0; legSwV = 0; }
            else { float h = Mathf.Min(dt, 0.033f); legSwV += (-60f * legSw - 5f * legSwV) * h; legSw += legSwV * h; }
            if (onTrav && !m.hook) model.rotation = Quaternion.Euler(0, 0, legSw) * model.rotation;

            // ---- hands in the world
            float reachZ = wall ? WallGap - 0.06f : 0f;
            Vector3 hwL = W(m.HL.x, m.HL.y, zNow + (OnWallKind(m.HL.g) || (m.HL.g == null && wall) ? reachZ : 0));
            Vector3 hwR = W(m.HR.x, m.HR.y, zNow + (OnWallKind(m.HR.g) || (m.HR.g == null && wall) ? reachZ : 0));
            if (OnWallKind(m.HL.g) && OverOut(m, m.HL.y) > 0f) hwL.z = WallGap - 0.06f - OverOut(m, m.HL.y);
            if (OnWallKind(m.HR.g) && OverOut(m, m.HR.y) > 0f) hwR.z = WallGap - 0.06f - OverOut(m, m.HR.y);
            if (OnLedgeLip(m.HL.g)) hwL.z = LedgeFront - 0.03f; if (OnLedgeLip(m.HR.g)) hwR.z = LedgeFront - 0.03f;
            hwL = OnTopOfHold(m, m.HL, hwL); hwR = OnTopOfHold(m, m.HR, hwR);
            if (m.s == ClimbSim.S.Rappel) { hwL = W(m.B.x - 14, m.B.y - 34, zNow); hwR = W(m.B.x + 2, m.B.y + 8, zNow); }
            WindFx(m);
            if (npc != null) npc.Pose(dt);
            StepProps(m, dt);                   // loose things: broken rock, pebbles, flags and lanterns in the wind, whatever the hero walks into
            StepRopes(m, dt, hwL, hwR);         // the physics engine moves the ropes; the hands hold them through pins
            Vector3 bodySag = Vector3.zero;
            if (onTrav) { hwL += Vector3.down * TravExtra(m.HL.x) * S; hwR += Vector3.down * TravExtra(m.HR.x) * S; bodySag = Vector3.down * TravExtra(m.B.x) * S; }

            // ---- body: the hero's arms are much shorter than the test dummy's, so the body is drawn
            //      closer to the hands than the sim body (the rules still use the sim body)
            model.position = Vector3.zero;
            Vector3 feetW = W(m.B.x, m.B.y + 44, zNow);
            if (m.s == ClimbSim.S.Ground)
            {
                visOff = snapNow ? Vector3.zero : Vector3.Lerp(visOff, Vector3.zero, 1f - Mathf.Exp(-10f * dt));
                model.position = feetW + visOff;
                if (mantleT > 0)
                {   // up first, then forward onto the top
                    float u = 1f - mantleT / Mathf.Max(0.05f, T.ledgeClimbTime);
                    float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 0.6f)), fw = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 0.3f) / 0.7f));
                    Vector3 to = feetW;
                    model.position = new Vector3(Mathf.Lerp(mantleFrom.x, to.x, fw), Mathf.Lerp(mantleFrom.y, to.y, up), Mathf.Lerp(mantleFrom.z, to.z, fw));
                    mantleT -= dt;
                }
            }
            else
            {
                Vector3 shMid = (armL.position + armR.position) * 0.5f;       // relative to the model root (root is at zero)
                Vector3 cSim = W(m.B.x + (m.s == ClimbSim.S.Rappel ? 8 : 0), m.B.y - 20, zNow) + bodySag, c = cSim;
                if (hookPose)
                {   // shoulders hang a forearm below the rope, under the hands
                    float hx = ((m.HL.g != null ? m.HL.x : m.HR.x) + (m.HR.g != null ? m.HR.x : m.HL.x)) * 0.5f * S;
                    cSim = c = new Vector3(hx, chTrav.YAtX(hx) - 0.27f, zNow);
                }
                float armLen = Len(armL, foreL, handL), maxA = armLen * MaxArmStretch * 0.97f;
                bool rap = m.s == ClimbSim.S.Rappel;
                for (int it = 0; it < 4; it++)
                {
                    if (m.HL.g != null || rap) c = Pull(c, hwL, maxA);
                    if (m.HR.g != null || rap) c = Pull(c, hwR, maxA);
                }
                Vector3 off = c - cSim;
                visOff = snapNow ? off : Vector3.Lerp(visOff, off, 1f - Mathf.Exp(-14f * dt));
                model.position = cSim + visOff - shMid;
                // keep the body out of the rock: beside a cliff face that stands in the hero's lane, the body is drawn
                // a body's half width away from it (the rules still use the sim position)
                float push = 0f;
                if (m.classic && zNow > 0.5f && zNow < 1.3f)
                {
                    const float rad = 0.31f;
                    float bx = (cSim + visOff).x, byPx = m.B.y - 10;
                    for (int i = 1; i <= 4; i++)
                    {
                        var k = m.BLOCKS[i]; if (byPx < k[1] + 6) continue;
                        float x1 = k[0] * S, x2 = k[2] * S, mid = (x1 + x2) * 0.5f;
                        if (bx > x1 - rad && bx <= mid) push = x1 - rad - bx;
                        else if (bx < x2 + rad && bx > mid) push = x2 + rad - bx;
                    }
                }
                pushX = snapNow ? push : Mathf.Lerp(pushX, push, 1f - Mathf.Exp(-16f * dt));
                model.position += new Vector3(pushX, 0, 0);
            }

            // ---- arms
            if (m.s != ClimbSim.S.Ground && !m.done)
            {
                Vector3 right = model.right, fwd = model.forward;
                bool rapNow = m.s == ClimbSim.S.Rappel, ropeGrip = rope || rapNow;
                Vector3 poleL = -right * 0.7f + Vector3.down * 0.8f - fwd * 0.3f, poleR = right * 0.7f + Vector3.down * 0.8f - fwd * 0.3f;
                if (heldRope != null) { poleL = -right * 0.8f + fwd * 0.5f + Vector3.down * 0.3f; poleR = right * 0.8f + fwd * 0.5f + Vector3.down * 0.3f; }   // elbows forward and out around the rope
                else if (onTrav) { poleL = -right + Vector3.down * 0.35f; poleR = right + Vector3.down * 0.35f; }                                              // elbows out to the sides under the rope
                Vector3 tL = hwL, tR = hwR;
                // the wrist stops a palm short of the rope, so the mitten closes around it instead of the wrist sitting on it
                if (ropeGrip) { tL -= (tL - armL.position).normalized * 0.05f; tR -= (tR - armR.position).normalized * 0.05f; }
                // a free hand only stretches a little: long rubber arms were the oddest part of the old look
                Reach(armL, foreL, handL, tL, poleL, m.HL.g != null || rapNow ? MaxArmStretch : FreeArmStretch);
                Reach(armR, foreR, handR, tR, poleR, m.HR.g != null || rapNow ? MaxArmStretch : FreeArmStretch);
                // ---- legs
                Vector3? fl = null, fr = null;
                if (m.s == ClimbSim.S.Rappel)
                {
                    // feet rest on whatever is solid at their height: the wall, or the face of a rock
                    float yl = m.B.y + 30 - m.rap.charge * 12, yr = m.B.y + 44 - m.rap.charge * 12;
                    float sl = m.RapSurface(yl), sr = m.RapSurface(yr);
                    float wl = ClimbSim.RAP_X + sl + 5 + Mathf.Max(0, m.rap.out_ - sl) * 0.2f, wr = ClimbSim.RAP_X + sr + 5 + Mathf.Max(0, m.rap.out_ - sr) * 0.2f;
                    fl = W(wl, yl, zNow - 0.12f) + visOff; fr = W(wr, yr, zNow + 0.12f) + visOff;
                }
                else if (heldRope != null)
                {   // legs wrap the rope a little below the hips, one foot above the other
                    var ch = hang[heldRi];
                    float f = Mathf.Min(Vector3.Distance(hips.position, ch.start) + 0.38f, ch.Length - 0.03f);
                    fl = ch.PointAt(f); fr = ch.PointAt(f - 0.12f);
                }
                else if (m.hook)
                {   // ankles crossed over the rope, most of a leg's length beyond the hips
                    float fx = hips.position.x + Len(upLegL, legL, footL) * 0.74f;
                    fl = new Vector3(fx, chTrav.YAtX(fx) + 0.02f, zNow); fr = new Vector3(fx + 0.13f, chTrav.YAtX(fx + 0.13f) + 0.02f, zNow);
                }
                else if (wall && m.feet.Count > 0)
                {
                    // feet stand on real footholds. A foot only moves while both hands hold, one foot at a time,
                    // so three of the four points are always on the wall: hand, then body, then the opposite foot.
                    Vector3 hp = hips.position; float fz = zNow + WallGap - 0.09f;
                    Vector3 wantL, wantR;
                    Vector3 f0 = W(m.feet[0].x, m.feet[0].y - 4, fz), f1 = m.feet.Count > 1 ? W(m.feet[1].x, m.feet[1].y - 4, fz) : f0;
                    if (m.feet.Count > 1) { wantL = f0.x <= f1.x ? f0 : f1; wantR = f0.x <= f1.x ? f1 : f0; }
                    else
                    {   // one foothold: the nearer foot takes it, the other smears on the bare wall beside it
                        bool leftTakes = f0.x <= hp.x;
                        Vector3 smear = new Vector3(hp.x + (leftTakes ? 0.2f : -0.2f), Mathf.Min(f0.y + 0.05f, hp.y - 0.26f), fz + 0.03f);
                        wantL = leftTakes ? f0 : smear; wantR = leftTakes ? smear : f0;
                    }
                    Vector3[] want = { wantL, wantR };
                    if (!footInit || snapNow) { for (int i = 0; i < 2; i++) { footCur[i] = footFrom[i] = footTo[i] = want[i]; footT[i] = 1; } footInit = true; }
                    float legMax = Len(upLegL, legL, footL) * MaxLegStretch;
                    int first = lastHandLeft ? 1 : 0;     // the foot opposite the hand that just moved goes first
                    for (int q = 0; q < 2; q++)
                    {
                        int i = q == 0 ? first : 1 - first; var up = i == 0 ? upLegL : upLegR;
                        bool moved = (want[i] - footTo[i]).magnitude > (m.feet.Count > 1 ? 0.03f : 0.14f);
                        bool tooFar = (up.position - footTo[i]).magnitude > legMax || footTo[i].y > up.position.y - 0.05f;
                        if (footT[i] >= 1 && footT[1 - i] >= 1 && moved && (n == 2 || tooFar)) { footFrom[i] = footCur[i]; footTo[i] = want[i]; footT[i] = 0; }
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        if (footT[i] < 1) footT[i] = Mathf.Min(1, footT[i] + dt / Mathf.Max(0.03f, T.footStepTime));
                        float e = Mathf.SmoothStep(0, 1, footT[i]);
                        footCur[i] = Vector3.Lerp(footFrom[i], footTo[i], e) + new Vector3(0, 0.03f, -0.1f) * Mathf.Sin(e * Mathf.PI);
                    }
                    fl = footCur[0]; fr = footCur[1];
                }
                if (!(wall && m.feet.Count > 0)) footInit = false;
                Vector3 kneeL = (-right * 0.8f + fwd * 0.4f + Vector3.up * 0.3f), kneeR = (right * 0.8f + fwd * 0.4f + Vector3.up * 0.3f);
                if (heldRope != null) { kneeL = fwd - right * 0.55f; kneeR = fwd + right * 0.55f; }
                if (m.s == ClimbSim.S.Rappel || m.hook) { kneeL = Vector3.up + fwd * 0.2f - right * 0.3f; kneeR = Vector3.up + fwd * 0.2f + right * 0.3f; }
                if (fl.HasValue) Reach(upLegL, legL, footL, fl.Value, kneeL, MaxLegStretch);
                if (fr.HasValue) Reach(upLegR, legR, footR, fr.Value, kneeR, MaxLegStretch);
            }

            // ---- ropes, holds, markers
            if (m.HL.g != null && m.HR.g == null) lastHandLeft = true; else if (m.HR.g != null && m.HL.g == null) lastHandLeft = false;
            if (hang[0] != null) { hang[0].Draw(rope0Segs, 0.07f); hang[1].Draw(rope1Segs, 0.07f); chRap.Draw(rapSegs, 0.06f); chTrav.Draw(travSegs, 0.07f); }
            Seg(rope0, Vector3.zero, Vector3.zero, 0); Seg(rope1, Vector3.zero, Vector3.zero, 0); Seg(rapTop, Vector3.zero, Vector3.zero, 0); Seg(rapBottom, Vector3.zero, Vector3.zero, 0);
            if (holds != null && holdBase != null)
                for (int i = 0; i < holds.Length && i < m.HOLDS.Count; i++)
                {
                    if (holds[i] == null) continue; var h = m.HOLDS[i];
                    if (holds[i].gameObject.activeSelf == h.broken) holds[i].gameObject.SetActive(!h.broken);
                    holds[i].position = holdBase[i] + (h.t == ClimbSim.HT.Crumble && h.tm > 0 ? new Vector3(Mathf.Sin(m.t * 60) * h.tm * 2 * S, 0, 0) : Vector3.zero);
                }
            Cursor(cursorL, m.HL, hwL, new Color(0.29f, 0.64f, 1f), m);
            Cursor(cursorR, m.HR, hwR, new Color(1f, 0.6f, 0.24f), m);

            // ---- camera
            if (cam != null)
            {
                // closer on the walls and ropes, wider where the player has to see the far side of a gap
                float wantD = T.camNear, wantSide = 1f; Vector3 tgt = W(m.B.x, m.B.y - 10, 0.9f);
                if (!m.classic)
                {   // a race: keep the other climber in the picture while the two are near each other
                    if (rival != null && rival.model != null)
                    {
                        var o = rival.Sim; float gap = Mathf.Abs(o.B.y - m.B.y), near = Mathf.Clamp01(1.4f - gap / 220f);
                        tgt = W(Mathf.Lerp(m.B.x, (m.B.x + o.B.x) * 0.5f, near), Mathf.Lerp(m.B.y, (m.B.y + o.B.y) * 0.5f, near * 0.6f) - 10, 0.9f);
                        wantD = T.camNear * Mathf.Lerp(1f, 1.25f, near);
                    }
                }
                else if (m.B.x > 1250 && m.B.x < 1860 && m.B.y < 700) wantD = T.camSwing;
                else if (m.s == ClimbSim.S.Rappel) { wantD = T.camMid; wantSide = -1.6f;   // look from the right, so the cliff edge does not hide the hero
                    tgt += Vector3.down * 0.9f; }
                else if (m.B.x > 2190 && m.B.x < 2790) wantD = T.camMid;
                camD = snapNow ? wantD : Mathf.Lerp(camD, wantD, 1f - Mathf.Exp(-2.2f * dt));
                camSide = snapNow ? wantSide : Mathf.Lerp(camSide, wantSide, 1f - Mathf.Exp(-2.2f * dt));
                Vector3 camOffset = new Vector3(this.camOffset.x * camSide, this.camOffset.y, this.camOffset.z) * camD;
                Vector3 want = tgt + camOffset;
                cam.position = snapNow ? want : Vector3.Lerp(cam.position, want, 1f - Mathf.Exp(-7.5f * dt));
                cam.rotation = Quaternion.LookRotation(cam.position - camOffset + new Vector3(0, 0.3f, 0) - cam.position, Vector3.up);
            }
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) r.forceMatrixRecalculationPerRender = true;
            prevS = m.s; prevN = n; prevHurts = m.hurts; prevModelPos = model.position;
        }

        // ------------------------------------------------------------------ ropes
        /// <summary>How far (sim pixels, downward) the real traverse rope hangs below the rule's rope line at px.</summary>
        float TravExtra(float px)
        {
            if (chTrav == null || px <= ClimbSim.TR_X1 || px >= ClimbSim.TR_X2) return 0;
            return (W(px, ClimbSim.RopeY(px)).y - chTrav.YAtX(px * S)) / S;
        }
        const float RZ = 0.9f;
        static readonly Vector2 RapA = new Vector2(ClimbSim.RAP_X - 6, ClimbSim.RAP_Y1 - 6), RapE = new Vector2(ClimbSim.RAP_X + 8, ClimbSim.RAP_Y2);
        /// <summary>Removes the physics bodies (the builder calls this before saving the scene; they are made again on demand).</summary>
        public void ClearRopes() { if (physRoot != null) DestroyImmediate(physRoot.gameObject); physRoot = null; hang[0] = hang[1] = chRap = chTrav = null; ropeSim = null; }
        Vector3[] RestPath(int which, ClimbSim m)
        {
            if (which < 2)
            {
                var R = m.ROPES[which]; Vector3 A = W(R.ax, R.ay, RZ), tip = W(m.RTip(R), RZ); float L = R.L * S, d = Vector3.Distance(A, tip);
                if (d < L - 0.02f) return new[] { A, (A + tip) * 0.5f + Vector3.down * Mathf.Sqrt(L * L / 4 - d * d / 4), tip };   // tied back: it hangs slack between its ends
                return new[] { A, A + (tip - A) / d * L };
            }
            if (which == 2)
            {   // over the lip of the cliff, then down the face
                rapPath.Clear(); rapPath.Add(W(RapA, RZ)); TautOver(m, new Vector2(ClimbSim.RAP_X + 5, ClimbSim.RAP_Y1 + 12), RapE); return rapPath.ToArray();
            }
            var pts = new Vector3[41];
            for (int i = 0; i <= 40; i++) { float x = Mathf.Lerp(ClimbSim.TR_X1, ClimbSim.TR_X2, i / 40f); pts[i] = W(x, ClimbSim.RopeY(x), RZ); }
            return pts;
        }
        void BuildRopes(ClimbSim m)
        {
            physRoot = new GameObject("RopePhysics").transform; physRoot.SetParent(transform, false);
            float mass = T.ropeSegMass, damp = T.ropeDamping;
            hang[0] = new RopeChain(physRoot, "Rope0", RestPath(0, m), Mathf.Max(8, rope0Segs != null ? rope0Segs.Length : 0), 0.035f, mass, damp, false, T.ropeBend);
            hang[1] = new RopeChain(physRoot, "SwingRope", RestPath(1, m), Mathf.Max(8, rope1Segs != null ? rope1Segs.Length : 0), 0.035f, mass, damp, false, T.ropeBend);
            chRap = new RopeChain(physRoot, "RappelRope", RestPath(2, m), Mathf.Max(20, rapSegs != null ? rapSegs.Length : 0), 0.035f, mass, damp, true, T.ropeBend);
            chTrav = new RopeChain(physRoot, "TraverseRope", RestPath(3, m), Mathf.Max(12, travSegs != null ? travSegs.Length : 0), 0.035f, mass, damp, false, T.ropeBend);
            // what the rappel rope can lie against: the cliff face, the rocks sticking out of it, the ground below
            Vector3 top = W(ClimbSim.RAP_X, ClimbSim.RAP_Y1 + 30, RZ), bot = W(ClimbSim.RAP_X, ClimbSim.RAP_Y2, RZ);
            var face = new GameObject("RappelFace"); face.transform.SetParent(physRoot, false); face.transform.position = new Vector3(top.x - 1.5f - 0.02f, (top.y + bot.y) * 0.5f, RZ);
            face.AddComponent<BoxCollider>().size = new Vector3(3f, top.y - bot.y, 1f);
            var ground = new GameObject("RappelGround"); ground.transform.SetParent(physRoot, false); ground.transform.position = new Vector3(bot.x + 1.5f, bot.y - 0.5f, RZ);
            ground.AddComponent<BoxCollider>().size = new Vector3(3f, 1f, 1f);
            foreach (var r in m.ROCKS)
            {
                var go = new GameObject("RappelRockSolid"); go.transform.SetParent(physRoot, false); go.transform.position = W(ClimbSim.RAP_X + r.p * 0.42f, r.y, RZ);
                var c = go.AddComponent<CapsuleCollider>(); c.direction = 0; c.radius = r.h * S * 0.9f; c.height = Mathf.Max(r.p * 1.2f * S, c.radius * 2);
            }
        }
        static void PinHand(RopeChain ch, int slot, ClimbSim.Hand h, int ri, Vector3 at, bool held, bool teleport)
        {
            if (held && h.g != null && h.g.kind == ClimbSim.GK.Rope && h.g.ri == ri)
                ch.Pin(slot, Mathf.Max(h.g.r * S, Vector3.Distance(ch.start, at)), at, teleport);
            else ch.Unpin(slot);
        }
        /// <summary>Hands grip the ropes through pins, the climber's weight loads the traverse rope, then the physics engine steps.</summary>
        // ------------------------------------------------------------------ wind you can see
        Transform[] windFx; float windShow;
        /// <summary>Pale streaks sweep across the wall: thin and slow while a gust is on its way, thick and fast while it blows.</summary>
        void WindFx(ClimbSim m)
        {
            if (!m.WallWind || rivalOf != null) return;
            if (windFx == null || windFx.Length == 0 || windFx[0] == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                var mat = new Material(sh) { color = new Color(1f, 1f, 0.96f) }; if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 1f, 0.96f));
                windFx = new Transform[14];
                for (int i = 0; i < windFx.Length; i++)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "WindStreak"; go.hideFlags = HideFlags.DontSave;
                    var col = go.GetComponent<Collider>(); if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
                    var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    go.transform.SetParent(transform, false); windFx[i] = go.transform;
                }
            }
            float want = m.gust > 0 ? 1f : m.warn > 0 ? 0.35f : 0f; windShow = Mathf.MoveTowards(windShow, want, 0.06f);
            Vector3 c = W(m.B.x, m.B.y - 20, -0.35f); const float span = 9f;
            for (int i = 0; i < windFx.Length; i++)
            {
                var t = windFx[i]; if (windShow <= 0.01f) { t.localScale = Vector3.zero; continue; }
                float ph = i * 0.6180339f % 1f, speed = 5f + 9f * windShow + (i % 3);
                float u = ((m.t * speed + ph * span) % span + span) % span - span * 0.5f;
                float y = (i - windFx.Length * 0.5f) * 0.42f + Mathf.Sin(m.t * 3f + i) * 0.08f + Mathf.Sin(u * 0.9f + i) * 0.12f;
                float edge = Mathf.Clamp01((span * 0.5f - Mathf.Abs(u)) / 1.2f);
                t.position = c + new Vector3(m.gustDir * u, y, -0.1f * (i % 4));
                t.localScale = new Vector3((0.5f + 0.9f * windShow) * edge, 0.022f * windShow * (1 + i % 2), 0.02f);
            }
        }

        // ------------------------------------------------------------------ loose things (physics engine)
        [Tooltip("바람에 날리는 것들 (깃발 조각, 매달린 등불)")] public Rigidbody[] windBodies;
        Rigidbody bumper; bool[] brokenSeen; ClimbSim propSim; object lastGL, lastGR; float propT;
        readonly System.Collections.Generic.List<GameObject> debris = new System.Collections.Generic.List<GameObject>();
        readonly System.Collections.Generic.List<float> debrisDie = new System.Collections.Generic.List<float>();
        static Mesh pebbleMesh;
        /// <summary>
        /// Everything that is not part of the climbing rules is left to the physics engine: a hold that breaks falls as rubble,
        /// pebbles come loose under a grabbing hand, flags and lanterns swing in the gusts, and the hero's body pushes whatever stands in the way.
        /// </summary>
        void StepProps(ClimbSim m, float dt)
        {
            if (rivalOf != null || dt <= 0f || holdBase == null) return;
            propT += dt;
            if (!m.classic && model != null)
            {   // the hero as a solid body among the loose things
                Vector3 at = model.position + Vector3.up * 0.55f;
                if (bumper == null)
                {
                    var go = new GameObject("HeroBumper") { hideFlags = HideFlags.DontSave }; go.transform.position = at;
                    bumper = go.AddComponent<Rigidbody>(); bumper.isKinematic = true;
                    var c = go.AddComponent<CapsuleCollider>(); c.radius = 0.2f; c.height = 1.1f;
                }
                bumper.MovePosition(at);
            }
            if (brokenSeen == null || brokenSeen.Length != m.HOLDS.Count || propSim != m)
            {
                brokenSeen = new bool[m.HOLDS.Count]; propSim = m; lastGL = m.HL.g; lastGR = m.HR.g;
                for (int i = 0; i < brokenSeen.Length; i++) brokenSeen[i] = m.HOLDS[i].broken;
            }
            for (int i = 0; i < brokenSeen.Length && i < holds.Length; i++)
                if (m.HOLDS[i].broken && !brokenSeen[i]) { brokenSeen[i] = true; if (holds[i] != null) Rubble(holdBase[i], 7, 0.075f, holds[i].GetComponentInChildren<Renderer>().sharedMaterial, 1.5f); }
            if (m.HL.g != null && !ReferenceEquals(m.HL.g, lastGL) && OnWallKind(m.HL.g)) Rubble(W(m.HL.x, m.HL.y + 6, WallGap - 0.12f - OverOut(m, m.HL.y)), 2, 0.028f, null, 0.5f);
            if (m.HR.g != null && !ReferenceEquals(m.HR.g, lastGR) && OnWallKind(m.HR.g)) Rubble(W(m.HR.x, m.HR.y + 6, WallGap - 0.12f - OverOut(m, m.HR.y)), 2, 0.028f, null, 0.5f);
            lastGL = m.HL.g; lastGR = m.HR.g;
            if (windBodies != null)
            {   // a steady breeze, and the gusts of the windy walls
                float push = 0.5f + 0.25f * Mathf.Sin(propT * 1.7f);
                if (m.WallWind) push = m.gust > 0 ? 5f * m.gustDir : m.warn > 0 ? 1.6f * m.gustDir : push;
                for (int i = 0; i < windBodies.Length; i++)
                    if (windBodies[i] != null) windBodies[i].AddForce(new Vector3(push, 0, Mathf.Sin(propT * 9f + i * 1.3f) * 0.5f * Mathf.Abs(push)) * windBodies[i].mass * 6f);
            }
            for (int i = debris.Count - 1; i >= 0; i--)
                if (propT > debrisDie[i] || debris[i] == null) { if (debris[i] != null) { if (Application.isPlaying) Destroy(debris[i]); else DestroyImmediate(debris[i]); } debris.RemoveAt(i); debrisDie.RemoveAt(i); }
            if (m.classic) return;   // there the ropes step the physics engine
            var old = Physics.simulationMode; if (old != SimulationMode.Script) Physics.simulationMode = SimulationMode.Script;
            int steps = Mathf.Clamp(Mathf.RoundToInt(dt * 120f), 1, 6);
            for (int st = 0; st < steps; st++) Physics.Simulate(dt / steps);
            if (!Application.isPlaying) Physics.simulationMode = old;
        }
        /// <summary>Bits of rock that come off the wall and fall, bounce and roll by themselves.</summary>
        void Rubble(Vector3 at, int count, float size, Material mat, float speed)
        {
            if (debris.Count > 70) return;
            if (pebbleMesh == null) { var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); pebbleMesh = tmp.GetComponent<MeshFilter>().sharedMesh; if (Application.isPlaying) Destroy(tmp); else DestroyImmediate(tmp); }
            if (mat == null && holds != null) foreach (var h in holds) if (h != null) { mat = h.GetComponentInChildren<Renderer>().sharedMaterial; break; }
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Rubble") { hideFlags = HideFlags.DontSave };
                float a = i * 2.4f + propT * 13f; Vector3 dir = new Vector3(Mathf.Cos(a) * 0.7f, 0.5f + 0.5f * Mathf.Sin(a * 1.7f), -0.6f - 0.3f * Mathf.Cos(a * 2.3f));
                go.transform.position = at + dir * size * 0.6f;
                go.transform.localScale = new Vector3(1f, 0.7f, 0.85f) * size * (0.7f + 0.6f * Mathf.Abs(Mathf.Sin(a * 3.1f)));
                go.AddComponent<MeshFilter>().sharedMesh = pebbleMesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.AddComponent<SphereCollider>();
                var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.05f; rb.linearVelocity = dir * speed; rb.angularVelocity = dir * 9f;
                debris.Add(go); debrisDie.Add(propT + 5f);
            }
        }

        void StepRopes(ClimbSim m, float dt, Vector3 hwL, Vector3 hwR)
        {
            if (!m.classic) return;
            if (physRoot == null) BuildRopes(m);
            bool reset = ropeSim != m; ropeSim = m;
            if (reset)
            {
                for (int i = 0; i < 2; i++) { hang[i].Unpin(0); hang[i].Unpin(1); hang[i].FreeEnd(); hang[i].Lay(RestPath(i, m)); }
                chRap.Unpin(0); chRap.Unpin(1); chRap.Lay(RestPath(2, m)); chTrav.Lay(RestPath(3, m));
            }
            Vector3 pL = new Vector3(hwL.x, hwL.y, RZ), pR = new Vector3(hwR.x, hwR.y, RZ);
            for (int ri = 0; ri < 2; ri++)
            {
                var R = m.ROPES[ri]; bool held = m.s == ClimbSim.S.Climb && m.HeldRope(ri);
                PinHand(hang[ri], 0, m.HL, ri, pL, held, reset); PinHand(hang[ri], 1, m.HR, ri, pR, held, reset);
                if (R.parked) hang[ri].FixEnd(W(R.parkX, R.parkY, RZ), 0, 0); else hang[ri].FreeEnd();
            }
            if (m.s == ClimbSim.S.Rappel)
            {   // the rope runs through both hands: how much of it is above them is the tight path over the rocks
                rapPath.Clear(); TautOver(m, RapA, new Vector2(m.B.x - 14, m.B.y - 34)); rapPath[rapPath.Count - 1] = pL;
                float s1 = 0; for (int i = 0; i + 1 < rapPath.Count; i++) s1 += Vector3.Distance(rapPath[i], rapPath[i + 1]);
                s1 = s1 * 1.01f + 0.02f;
                chRap.Pin(0, s1, pL, reset); chRap.Pin(1, s1 + Vector3.Distance(pL, pR), pR, reset);
            }
            else { chRap.Unpin(0); chRap.Unpin(1); }
            chTrav.FixEnd(W(ClimbSim.TR_X2, ClimbSim.RopeY(ClimbSim.TR_X2), RZ), Mathf.Max(1f, T.travElasticity), T.travDamping);
            if (dt <= 0f) return;

            bool onTrav = m.s == ClimbSim.S.Climb && m.OnRopeKind() == ClimbSim.GK.Trav;
            int steps = Mathf.Clamp(Mathf.RoundToInt(dt * 120f), 1, 8); float h = dt / steps;
            var old = Physics.simulationMode; if (old != SimulationMode.Script) Physics.simulationMode = SimulationMode.Script;
            for (int st = 0; st < steps; st++)
            {
                for (int ri = 0; ri < 2; ri++)
                {
                    var R = m.ROPES[ri]; if (R.parked || (m.s == ClimbSim.S.Climb && m.HeldRope(ri))) continue;
                    Vector3 A = hang[ri].start, d = (W(m.RTip(R), RZ) - A).normalized;
                    hang[ri].Guide(A, d, T.ropeGuide, 1.5f);
                }
                if (onTrav)
                {
                    int nh = (m.HL.g != null ? 1 : 0) + (m.HR.g != null ? 1 : 0);
                    foreach (var hd in new[] { m.HL, m.HR })
                    {
                        if (hd.g == null) continue; float arc = chTrav.ArcAtX(hd.x * S);
                        chTrav.Push(arc, Vector3.down * T.heroWeight / nh, ForceMode.Force);
                        if (st == 0 && stepKick > 0) chTrav.Push(arc, Vector3.down * stepKick / nh, ForceMode.Impulse);
                    }
                }
                Physics.Simulate(h);
            }
            stepKick = 0;
            if (!Application.isPlaying) Physics.simulationMode = old;
        }

        /// <summary>
        /// The rappel rope pulled tight over whatever sticks out of the face: it lies over the outer corners of the
        /// rocks between its ends instead of passing through them.
        /// </summary>
        readonly System.Collections.Generic.List<Vector3> rapPath = new System.Collections.Generic.List<Vector3>();
        void TautOver(ClimbSim m, Vector2 from, Vector2 to)
        {
            Vector2 cur = from; rapPath.Add(W(cur, 0.9f));
            for (int guard = 0; guard < 8; guard++)
            {
                Vector2 best = to; float bestSlope = (to.x - cur.x) / Mathf.Max(1f, to.y - cur.y);
                foreach (var r in m.ROCKS)
                    for (int c = 0; c < 2; c++)
                    {
                        var q = new Vector2(ClimbSim.RAP_X + r.p + 5, c == 0 ? r.y - r.h * 0.7f : r.y + r.h * 0.7f);
                        if (q.y <= cur.y + 2 || q.y >= to.y - 2) continue;
                        float sl = (q.x - cur.x) / (q.y - cur.y);
                        if (sl > bestSlope + 1e-4f) { bestSlope = sl; best = q; }
                    }
                cur = best; rapPath.Add(W(cur, 0.9f));
                if (best == to) break;
            }
        }
        static Vector3 Pull(Vector3 c, Vector3 hand, float max)
        {
            Vector3 d = c - hand; float l = d.magnitude;
            return l > max ? hand + d / l * max : c;
        }
        static float Len(Transform a, Transform b, Transform c) => Vector3.Distance(a.position, b.position) + Vector3.Distance(b.position, c.position);

        /// <summary>Two-bone reach with a bend direction; clay limbs stretch a little when the target is too far.</summary>
        static void Reach(Transform upper, Transform mid, Transform end, Vector3 target, Vector3 pole, float maxStretch)
        {
            if (upper == null || mid == null || end == null) return;
            Vector3 a = upper.position; float len = Len(upper, mid, end), d = Vector3.Distance(a, target);
            if (d > len * 0.97f)
            {
                float st = Mathf.Min(maxStretch, d / (len * 0.97f));
                upper.localScale = new Vector3(1, st, 1);
                end.localScale = new Vector3(1, 1f / st, 1);
            }
            float l1 = Vector3.Distance(a, mid.position), l2 = Vector3.Distance(mid.position, end.position);
            Vector3 dir = target - a; float dist = Mathf.Clamp(dir.magnitude, 0.03f, l1 + l2 - 0.002f);
            if (dir.sqrMagnitude < 1e-8f) return; dir.Normalize();
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist), -1f, 1f), sinA = Mathf.Sqrt(1 - cosA * cosA);
            Vector3 p = pole - dir * Vector3.Dot(pole, dir); if (p.sqrMagnitude < 1e-6f) p = Vector3.Cross(dir, Vector3.forward); p.Normalize();
            Vector3 elbow = a + dir * (l1 * cosA) + p * (l1 * sinA);
            Aim(upper, mid.position, elbow);
            Aim(mid, end.position, a + dir * dist);
        }
        static void Aim(Transform bone, Vector3 childPos, Vector3 target)
        {
            Vector3 cur = childPos - bone.position, want = target - bone.position;
            if (cur.sqrMagnitude < 1e-8f || want.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(cur, want) * bone.rotation;
        }
        static void Seg(Transform t, Vector3 a, Vector3 b, float w)
        {
            if (t == null) return; Vector3 d = b - a; float l = d.magnitude; if (l < 1e-4f) { t.localScale = Vector3.zero; return; }
            t.position = (a + b) * 0.5f; t.rotation = Quaternion.FromToRotation(Vector3.up, d / l); t.localScale = new Vector3(w, l * 0.5f, w);
        }
        void Cursor(LineRenderer lr, ClimbSim.Hand h, Vector3 at, Color col, ClimbSim m)
        {
            if (lr == null) return;
            bool show = !m.done && ((m.s == ClimbSim.S.Climb && h.g == null) || (m.s == ClimbSim.S.Ground && h.tgt != null));
            lr.enabled = show; if (!show) return;
            bool ok = h.tgt != null; Color c = ok ? new Color(0.45f, 1f, 0.4f) : h.cd > 0 ? new Color(1f, 0.45f, 0.3f) : col;
            lr.startColor = lr.endColor = c; lr.widthMultiplier = ok ? 0.05f : 0.032f;
            float r = (ok ? 13f : 10f) * S * 1.3f; int nn = lr.positionCount;
            Vector3 fwd = cam != null ? cam.forward : Vector3.forward, right = cam != null ? cam.right : Vector3.right, up = cam != null ? cam.up : Vector3.up;
            Vector3 centre = at - fwd * 0.25f;
            for (int i = 0; i < nn; i++) { float an = i * Mathf.PI * 2 / (nn - 1); lr.SetPosition(i, centre + (right * Mathf.Cos(an) + up * Mathf.Sin(an)) * r); }
        }

        // ------------------------------------------------------------------ HUD
        void OnGUI()
        {
            if (rivalOf != null) return;
            var m = Sim;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; big.normal.textColor = Color.white;
                small = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold }; small.normal.textColor = Color.white;
                popStyle = new GUIStyle(big) { fontSize = 20 };
                white = Texture2D.whiteTexture;
            }
            float Wd = Screen.width, Hh = Screen.height;
            var heart = new GUIStyle(big) { alignment = TextAnchor.MiddleLeft, fontSize = 30 }; heart.normal.textColor = new Color(0.9f, 0.25f, 0.22f);
            Shadow(new Rect(18, 12, 400, 40), new string('♥', Mathf.Max(0, m.hearts)) + new string('♡', Mathf.Max(0, 5 - m.hearts)), heart);
            Shadow(new Rect(20, 50, 600, 28), m.section + "  " + Mathf.FloorToInt(m.t / 60) + ":" + Mathf.FloorToInt(m.t % 60).ToString("00"), small);
            if (m.s == ClimbSim.S.Climb)
            {
                Meter(20, 104, 170, m.HL.grip / 100f, "왼손 악력 Z", new Color(0.29f, 0.64f, 1f), m.HL.grip < 25);
                Meter(210, 104, 170, m.HR.grip / 100f, "오른손 악력 X", new Color(1f, 0.6f, 0.24f), m.HR.grip < 25);
                Meter(20, 150, 170, (ClimbSim.ARM_MAX - m.arm) / (ClimbSim.ARM_MAX - 8), m.feet.Count > 0 ? "몸 끌어올리기 ↑ (발로 밀기)" : "팔 당김 ↑", new Color(0.79f, 0.63f, 0.42f), false);
                string st = m.lockT != null ? "다리 감음" : m.hook ? "다리 걸침" : m.feet.Count > 0 ? "발 디딤" : m.NGrab() > 0 ? "매달림" : "공중";
                Shadow(new Rect(210, 140, 300, 26), "상태: " + st, small);
            }
            if (m.s == ClimbSim.S.Rappel)
            {
                Meter(20, 104, 260, m.rap.v / 560f, "내려가는 속도 (절반 넘으면 착지 위험)", new Color(0.56f, 0.82f, 0.42f), m.rap.v > 270);
                Meter(20, 150, 260, m.rap.heat / 100f, "손 열 (브레이크 오래 잡으면)", new Color(1f, 0.69f, 0.44f), m.rap.heat > 80);
                float x0 = 20, y0 = 196, w = 320;
                Bar(new Rect(x0, y0, w, 16), new Color(0, 0, 0, .4f));
                Bar(new Rect(x0 + w * .45f, y0, w * (ClimbSim.KICK_SLAM - .45f), 16), new Color(0.56f, 0.82f, 0.42f, .5f));
                Bar(new Rect(x0 + w * ClimbSim.KICK_SLAM, y0, w * (1 - ClimbSim.KICK_SLAM), 16), new Color(1f, 0.35f, 0.24f, .55f));
                Bar(new Rect(x0, y0 + 3, w * m.rap.charge, 10), m.rap.charge > ClimbSim.KICK_SLAM ? new Color(1f, 0.3f, 0.16f) : new Color(0.95f, 0.8f, 0.5f));
                Shadow(new Rect(x0, y0 - 24, 700, 24), "벽 차기 힘 (↑ 누른 시간) · 초록=바위 넘김 · 빨강=너무 세서 쾅", small);
            }
            if (rival != null)
            {   // race: how far up the wall each climber is
                var o = rival.Sim; float y0 = m.PL[0].y - 44, y1 = m.PL[1].y - 44;
                float pm = Mathf.Clamp01((y0 - m.B.y) / (y0 - y1)), po = Mathf.Clamp01((y0 - o.B.y) / (y0 - y1));
                Meter(Wd - 300, 30, 270, pm, "나", new Color(0.29f, 0.64f, 1f), false);
                Meter(Wd - 300, 76, 270, po, rival.climberName, new Color(0.93f, 0.45f, 0.5f), po > pm + 0.15f);
                if (raceWinner != 0) Shadow(new Rect(0, Hh * 0.2f, Wd, 50), raceWinner == 1 ? "먼저 올랐어요! 승리!" : rival.climberName + "가 먼저 올랐어요", big);
            }
            var camC = cam != null ? cam.GetComponent<Camera>() : Camera.main;
            if (camC != null)
            {
                foreach (var p in m.pops)
                {
                    Vector3 sp = camC.WorldToScreenPoint(W(p.x, p.y, 0.9f)); if (sp.z < 0) continue;
                    popStyle.normal.textColor = new Color(p.bad ? 1f : 0.7f, p.bad ? 0.6f : 1f, 0.6f, Mathf.Clamp01(p.t));
                    GUI.Label(new Rect(sp.x - 200, Hh - sp.y - 16, 400, 32), p.m, popStyle);
                }
                string pr = "";
                if (m.s == ClimbSim.S.Ground && !m.done)
                {
                    string pn = m.classic ? m.PL[m.pl].n : "";
                    if (m.HL.tgt != null || m.HR.tgt != null) pr = "Z·X 눌러 잡기";
                    if (pn == "P3" && m.x >= 2035) pr = "↓ 하강";
                    if (pn == "P2" && m.x > 1240 && pr == "") pr = "↗ 누르고 Z·X";
                }
                if (m.OnRopeKind() == ClimbSim.GK.Trav && (m.warn > 0 || m.gust > 0)) pr = m.gust > 0 ? "바람! C로 다리 걸기" : "바람이 온다…";
                if (m.WallWind && m.s == ClimbSim.S.Climb && (m.warn > 0 || m.gust > 0)) pr = m.gust > 0 ? "바람! 두 손으로 버티기" : "바람이 온다…";
                if (pr != "")
                {
                    Vector3 sp = camC.WorldToScreenPoint(W(m.B.x, m.B.y - 100, 0.9f));
                    Bar(new Rect(sp.x - 120, Hh - sp.y - 20, 240, 40), new Color(0, 0, 0, .55f));
                    GUI.Label(new Rect(sp.x - 120, Hh - sp.y - 20, 240, 40), pr, big);
                }
            }
            if (m.msgT > 0 || m.done)
            {
                Bar(new Rect(Wd * 0.14f, Hh * 0.13f, Wd * 0.72f, 50), new Color(0.12f, 0.08f, 0.05f, .8f));
                GUI.Label(new Rect(Wd * 0.14f, Hh * 0.13f, Wd * 0.72f, 50), m.msg, big);
            }
            if (SummitDone)
            {
                Shadow(new Rect(0, Hh * 0.34f, Wd, 60), "한국 산 정상 정복!", big);
                Shadow(new Rect(0, Hh * 0.34f + 60, Wd, 30), "걸린 시간 " + Journey.Clock(Journey.time) + " · 남은 하트 " + m.hearts + " · Enter 처음부터", small);
            }
            if (m.done) Shadow(new Rect(0, Hh * 0.13f + 56, Wd, 30), "기록 " + Mathf.FloorToInt(m.t / 60) + ":" + Mathf.FloorToInt(m.t % 60).ToString("00") + " · 남은 하트 " + m.hearts + (npc == null && Journey.HasNext ? " · Enter 다음 길로" : " · R 다시"), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            Shadow(new Rect(20, Hh - 36, Wd - 40, 30), "Z 왼손 · X 오른손 (누르는 동안만 잡음)   방향키: 뗀 손 움직이기 / 양손일 때 ↑당기기 ↓펴기 ←→흔들기   C 점프·다리 감기·브레이크   R 처음부터", small);
        }
        void Bar(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
        void Shadow(Rect r, string s, GUIStyle st)
        {
            var c = st.normal.textColor; st.normal.textColor = new Color(0, 0, 0, .7f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), s, st); st.normal.textColor = c; GUI.Label(r, s, st);
        }
        void Meter(float x, float y, float w, float v, string label, Color col, bool warn)
        {
            Shadow(new Rect(x, y - 24, 500, 24), label, small);
            Bar(new Rect(x, y, w, 14), new Color(0, 0, 0, .4f));
            Bar(new Rect(x, y, w * Mathf.Clamp01(v), 14), warn ? new Color(1f, 0.42f, 0.29f) : col);
        }
    }
}
