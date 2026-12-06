using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// Computer player for the climbing course (the test runner, and the brain of a rival climber): plays with the same seven keys a person has
    /// (no reading ahead, no cheating), so a full run proves every section can be finished.
    /// </summary>
    public class ClimbBot
    {
        readonly ClimbSim m;
        bool holdL, holdR, cKey;
        float phaseT; int lastN = -1;
        public int swingPhase; float swingPeak, swingRun;
        Vector2? wallTgt; float wallTol, wallCurY = 99999; int wallMover = -1;
        ClimbSim.Rock kickRock; bool charging, travEnd;
        public ClimbBot(ClimbSim sim) { m = sim; }
        /// <summary>Where on a generated wall this climber starts up (sim x). Null = the middle.</summary>
        public float? laneX;
        /// <summary>Seconds this climber looks around after each new grip before the next move (0 = a flawless machine).</summary>
        public float think;
        /// <summary>Jumps only when there is truly no other move.</summary>
        public bool careful;
        float pause; long rs = 12345; ClimbSim.Hold pickHold, tgtHold;
        float Rnd() { rs = rs * 16807 % 2147483647; return rs / 2147483647f; }
        // a move that did not work out is not tried again for a while, so the climber looks for another way instead of repeating it
        readonly System.Collections.Generic.Dictionary<ClimbSim.Hold, float> ban = new System.Collections.Generic.Dictionary<ClimbSim.Hold, float>();
        bool Banned(ClimbSim.Hold h) => ban.TryGetValue(h, out float until) && m.t < until;
        public System.Action<string> Log;

        static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);
        static bool IsRope(ClimbSim.Grab g, int ri) => g != null && g.kind == ClimbSim.GK.Rope && g.ri == ri;
        static bool IsHold(ClimbSim.Grab g) => g != null && g.kind == ClimbSim.GK.Hold;
        static bool IsTop(ClimbSim.Grab g) => g != null && (g.kind == ClimbSim.GK.Edge || (g.kind == ClimbSim.GK.Hold && g.h.t == ClimbSim.HT.Top));

        public static float WAITG = 0f;
        public ClimbKeys Keys(float dt)
        {
            var k = new ClimbKeys(); phaseT += dt;
            if (m.done) return k;
            if (pause > 0 && m.s == ClimbSim.S.Climb && m.NGrab() == 2 && Mathf.Min(m.HL.grip, m.HR.grip) > 35) { pause -= dt; phaseT = 0; k.z = holdL; k.x = holdR; k.u = !(IsTop(m.HL.g) || IsTop(m.HR.g)); return k; }   // pulls in close while looking for the next hold
            // wind on the wall: with both hands on, wait for the gust to pass before letting go of one
            if (m.WallWind && (m.warn > 0 || m.gust > 0) && m.s == ClimbSim.S.Climb && m.NGrab() == 2 && !IsTop(m.HL.g) && !IsTop(m.HR.g) && Mathf.Min(m.HL.grip, m.HR.grip) > 30) { phaseT = 0; k.z = holdL; k.x = holdR; k.u = true; return k; }
            bool gNow = m.s == ClimbSim.S.Ground; if (gNow && !wasGround) groundT = 0; wasGround = gNow;
            if (gNow) { shakeHold = null; Ground(ref k); }
            else if (m.s == ClimbSim.S.Rappel) Rap(ref k);
            else Climb(ref k, dt);
            k.z = holdL; k.x = holdR; k.c = k.c || cKey; return k;
        }

        void Ground(ref ClimbKeys k)
        {
            holdL = holdR = false; cKey = false; swingPhase = 0; wallTgt = null; wallMover = -1; kickRock = null; charging = false; travEnd = false; phaseT = 0;
            if (!m.classic && m.hurts != seenHurts)
            {   // back on the ground after a fall: remember what led to it
                seenHurts = m.hurts;
                if (lastJump != null) deadEnd.Add(lastJump.Value);
                if (usedStart != null) { startFail.TryGetValue(usedStart.Value, out int sf); startFail[usedStart.Value] = sf + 1; }
                lastJump = null; standX = null;
            }
            if (!m.classic)
            {   // a single generated wall: walk under its middle, reach up, and at the top walk to the flag
                if (m.pl == m.goalPl) { k.r = true; return; }
                if (m.pl != standPl) { standPl = m.pl; standX = null; }   // a new floor (the shelf): look for a start from here
                if (standX == null) standX = StartSpot(laneX ?? (m.WALLS[0].x1 + m.WALLS[0].x2) * 0.5f - 24);
                float cx = standX.Value;
                if (m.x < cx - 3) k.r = true; else if (m.x > cx + 3) k.l = true; else
                {   // reach up: each hand takes its own hold (after a moment of no luck, whichever hold a hand finds)
                    k.u = true; groundT += 1f / 120f;
                    if (m.pl != 0 && groundT < 1.3f) { }   // just climbed onto the shelf: hands open first: a grab is a fresh press
                    else if (IsHold(m.HL.tgt) && (m.HL.tgt.h == startA || groundT > 1.2f)) holdL = true;
                    else if (IsHold(m.HR.tgt) && m.HR.tgt.h == startB) holdR = true;
                }
                return;
            }
            switch (m.pl)
            {
                case 0: if (m.x < 556) k.r = true; else if (m.x > 566) k.l = true; else { k.u = true; if (IsHold(m.HL.tgt)) holdL = true; } break;
                case 1: if (m.x < 936) k.r = true; else { k.u = true; if (IsRope(m.HR.tgt, 0)) holdR = true; } break;
                case 2: if (m.x < 1294) k.r = true; else { k.u = true; k.r = true; if (IsRope(m.HL.tgt, 1) || IsRope(m.HR.tgt, 1)) { k.c = true; swingPhase = 1; swingPeak = 0; swingRun = 0; } } break;
                case 3: if (m.x < 2045) k.r = true; else k.d = true; break;
                case 4: travEnd = false; cKey = false; holdL = false; if (m.x < 2227) k.r = true; else if (Mathf.Min(m.HL.grip, m.HR.grip) < 97 || m.gust > 0 || m.warn > 0 || m.gustT < WAITG) { /* shake out before the long hang */ } else { k.u = true; k.r = true; if (m.HR.tgt != null && m.HR.tgt.kind == ClimbSim.GK.Trav) holdR = true; } break;
                case 5: if (m.x < 2936) k.r = true; else if (m.x > 2946) k.l = true; else { k.u = true; if (IsHold(m.HL.tgt)) holdL = true; } break;
                default: k.r = true; break;
            }
        }

        ClimbSim.Hold shakeHold; bool shakeLeft, wasGround; int shakes;
        (ClimbSim.Hold, ClimbSim.Hold)? clearedAt;
        float? standX; int standPl; ClimbSim.Hold startA, startB; float groundT, stuckT;

        // ------------------------------------------------------------------ route over the whole wall
        /// <summary>Plan a route of hand moves from the two holds in hand to the top before each move (off = only look at the holds in reach).</summary>
        public bool usePlan = true;
        bool planned;
        class Move { public bool left; public ClimbSim.Hold to; }
        /// <summary>Can this hand go to hold c while the other hand hangs on o? Out: how sure the move is (no foothold = a long sagging arm).</summary>
        bool CanMove(bool left, ClimbSim.Hold from, ClimbSim.Hold o, ClimbSim.Hold c, bool noFeetNow, out bool feet)
        {
            feet = false;
            if (c == o) return false;
            if (Mathf.Abs(c.x - o.x) > 105 || c.y > o.y + 60) return false;
            if (left ? c.x > o.x + 36 : c.x < o.x - 36) return false;
            if (c.t == ClimbSim.HT.Sloper && Mathf.Abs(c.x - o.x) > 44) return false;   // a round hold only holds with the body close under it
            if (o.t == ClimbSim.HT.Sloper && Mathf.Abs(from.x - o.x) > 30) return false;  // ...so one hand cannot stay on it while the body hangs off to the side
            if (edgeBan.TryGetValue((o, c, left), out float until) && m.t < until) return false;
            // hanging by the other hand, the body comes to rest straight under it. With a foothold there the arm stays bent;
            // without one it hangs long, and it cannot be pulled short again
            float ox = o.x + (left ? -8 : 8);
            var ww = m.WALLS[0]; bool over = !m.classic && ww.hasOver && o.y + 33 > ww.over0 && o.y + 33 < ww.over1 + 30;   // under the overhang the feet find nothing
            feet = !noFeetNow && !over && FootAt(ox, o.y + 13 + 42) && FootAt(ox, o.y + 32 + 42);
            float arm = feet ? 13 : 39, sx = ox + (left ? -8 : 8), sy = o.y + arm;
            return Hyp(c.x - sx, c.y - sy) <= ClimbSim.REACH - 7;
        }
        bool FootAt(float hx, float hy)
        {
            foreach (var f in m.HOLDS) if (!f.broken && f.y > hy + 10 && Hyp(f.x - hx, f.y - hy) < 50) return true;
            foreach (var p in m.PL) if (hx >= p.a && hx <= p.b && p.y > hy + 10 && p.y - hy < 50) return true;
            return false;
        }
        readonly System.Collections.Generic.Dictionary<(ClimbSim.Hold, ClimbSim.Hold, bool), float> edgeBan = new System.Collections.Generic.Dictionary<(ClimbSim.Hold, ClimbSim.Hold, bool), float>();
        readonly System.Collections.Generic.Dictionary<(ClimbSim.Hold, ClimbSim.Hold, bool), int> edgeFails = new System.Collections.Generic.Dictionary<(ClimbSim.Hold, ClimbSim.Hold, bool), int>();
        ClimbSim.Hold planOther, lastFromL, lastFromR; float outT, moveT;
        bool planTop; float planCost, planHigh;
        // what went wrong before: a start that ended in a fall, a pair of holds from which the jump did not work
        readonly System.Collections.Generic.Dictionary<(ClimbSim.Hold, ClimbSim.Hold), int> startFail = new System.Collections.Generic.Dictionary<(ClimbSim.Hold, ClimbSim.Hold), int>();
        readonly System.Collections.Generic.HashSet<(ClimbSim.Hold, ClimbSim.Hold)> deadEnd = new System.Collections.Generic.HashSet<(ClimbSim.Hold, ClimbSim.Hold)>();
        (ClimbSim.Hold, ClimbSim.Hold)? usedStart, lastJump; int seenHurts;
        Move NextStep(ClimbSim.Hold a, ClimbSim.Hold b, bool fromGround = false)
        {
            planTop = false; planCost = 0;
            float goalBelow = Mathf.Max(a.y, b.y) + 1;   // the edge to reach is the next one up (past the shelf, its edge is no longer a goal)
            var hs = new System.Collections.Generic.List<ClimbSim.Hold>();
            foreach (var hd in m.HOLDS) if (hd == a || hd == b || !(hd.t == ClimbSim.HT.Foot || hd.broken || hd.t == ClimbSim.HT.Crumble || m.Taken(hd) || Banned(hd))) hs.Add(hd);
            int n = hs.Count, ia = hs.IndexOf(a), ib = hs.IndexOf(b); if (ia < 0 || ib < 0) return null;
            var dist = new System.Collections.Generic.Dictionary<int, float>(); var first = new System.Collections.Generic.Dictionary<int, Move>();
            var open = new System.Collections.Generic.List<int>(); int s0 = ia * n + ib; dist[s0] = 0; open.Add(s0);
            var done = new System.Collections.Generic.HashSet<int>(); int high = -1; float highY = Mathf.Min(a.y, b.y) + 0.3f * Mathf.Max(a.y, b.y) - 25;
            while (open.Count > 0)
            {
                int bi = 0; for (int i = 1; i < open.Count; i++) if (dist[open[i]] < dist[open[bi]]) bi = i;
                int cur = open[bi]; open.RemoveAt(bi); if (!done.Add(cur)) continue;
                var L = hs[cur / n]; var Rr = hs[cur % n]; float dc = dist[cur];
                if (cur != s0 && ((L.t == ClimbSim.HT.Top && L.y < goalBelow) || (Rr.t == ClimbSim.HT.Top && Rr.y < goalBelow))) { planTop = true; planCost = dc; return first[cur]; }
                if (cur != s0 && !deadEnd.Contains((L, Rr))) { float hy2 = Mathf.Min(L.y, Rr.y) + 0.3f * Mathf.Max(L.y, Rr.y); if (hy2 < highY) { highY = hy2; high = cur; } }
                for (int side = 0; side < 2; side++)
                {
                    bool left = side == 0; var from = left ? L : Rr; var o = left ? Rr : L;
                    for (int ci = 0; ci < n; ci++)
                    {
                        var c = hs[ci]; if (c == from || Mathf.Abs(c.y - o.y) > 130) continue;
                        if (!CanMove(left, from, o, c, cur == s0 && !fromGround && m.feet.Count == 0, out bool feet)) continue;
                        float cost = 1f + Hyp(c.x - from.x, c.y - from.y) / 70f + (feet ? 0 : 2.5f)
                            + (c.t == ClimbSim.HT.Crimp ? 0.8f : c.t == ClimbSim.HT.Sloper ? 2f : c.t == ClimbSim.HT.Rest ? -0.3f : 0)
                            + (c.y > from.y ? 1.5f : 0) + (cur == s0 && c == (left ? lastFromL : lastFromR) ? 4f : 0) + (o.t == ClimbSim.HT.Sloper ? 6f : o.t == ClimbSim.HT.Crimp ? 0.6f : 0);
                        int nx = left ? ci * n + cur % n : (cur / n) * n + ci; if (done.Contains(nx)) continue;
                        float nd = dc + cost;
                        if (!dist.TryGetValue(nx, out float od) || nd < od) { dist[nx] = nd; first[nx] = cur == s0 ? new Move { left = left, to = c } : first[cur]; open.Add(nx); }
                    }
                }
            }
            planHigh = highY;
            return high >= 0 ? first[high] : null;   // no way to the top from here: go as high as the route goes (a jump may do the rest)
        }
        /// <summary>A place to stand under the wall from which each hand has its own hold in reach, as near the wanted spot as there is one.</summary>
        float StartSpot(float want)
        {
            var startOk = new System.Collections.Generic.Dictionary<(ClimbSim.Hold, ClimbSim.Hold), float>();
            var w = m.WALLS[0]; float best = want, bd = 1e9f, sy = m.PL[m.pl].y - 64; startA = startB = null; groundT = 0;
            for (float x = w.x1 + 14; x <= w.x2 - 14; x += 3)
            {
                ClimbSim.Hold a = null, b = null;
                foreach (var hd in m.HOLDS)
                {
                    if (hd.t == ClimbSim.HT.Foot || hd.t == ClimbSim.HT.Crumble || hd.t == ClimbSim.HT.Sloper || hd.broken || m.Taken(hd) || Banned(hd)) continue;
                    if (hd.y > sy + 6) continue;   // not the holds on the edge underfoot
                    if (hd.x <= x + 6 && Hyp(hd.x - (x - 8), hd.y - sy) < ClimbSim.REACH - 12 && (a == null || hd.y < a.y)) a = hd;
                    if (hd.x > x + 6 && Hyp(hd.x - (x + 8), hd.y - sy) < ClimbSim.REACH - 12 && (b == null || hd.y < b.y)) b = hd;
                }
                if (a == null || b == null) continue;
                float d = Mathf.Abs(x - want) + 0.8f * Mathf.Abs((x - a.x) - (b.x - x));
                if (usePlan && d < bd)
                {   // a start is only good if a route goes on from it to the top
                    var key = (a, b);
                    if (!startOk.TryGetValue(key, out float pen)) { NextStep(a, b, true); pen = planTop ? planCost * 2f : 600f + (planHigh - m.WALLS[0].y1 * 1.3f); startFail.TryGetValue(key, out int sf); pen += sf * 900f; startOk[key] = pen; }
                    d += pen;
                }
                if (d < bd) { bd = d; best = x; startA = a; startB = b; }
            }
            Log?.Invoke($"start t={m.t:0.0} pl={m.pl} x={best:0} A={(startA == null ? "-" : startA.x.ToString("0") + "," + startA.y.ToString("0"))} B={(startB == null ? "-" : startB.x.ToString("0") + "," + startB.y.ToString("0"))} cost={bd:0}");
            return best;
        }

        /// <summary>Steers the free hand to a point and presses its key when it is on it. True once it holds.</summary>
        bool MoveHand(ref ClimbKeys k, bool left, Vector2 target, float tol)
        {
            var h = left ? m.HL : m.HR;
            if (h.g != null) return true;
            bool pressing = left ? holdL : holdR;
            float dx = target.x - h.x, dy = target.y - h.y, d = Hyp(dx, dy);
            const float dz = 1.5f;
            if (dx > dz) k.r = true; else if (dx < -dz) k.l = true;
            if (dy > dz) k.d = true; else if (dy < -dz) k.u = true;
            if (pressing) { if (h.win <= 0) pressing = false; }
            else if (h.cd <= 0 && d <= tol) pressing = true;
            if (left) holdL = pressing; else holdR = pressing;
            return false;
        }

        void Climb(ref ClimbKeys k, float dt)
        {
            int n = m.NGrab(); if (standX != null && startA != null && startB != null) usedStart = (startA, startB); standX = null;
            if (m.HL.g == null && holdL && m.HL.win <= 0) holdL = false;   // lost the grip: let the key go
            if (m.HR.g == null && holdR && m.HR.win <= 0) holdR = false;
            if (n != lastN) { phaseT = 0; if (n == 2 && lastN == 1 && think > 0) pause = think * (0.4f + 1.2f * Rnd()); lastN = n; }
            float bx = m.B.x;
            if (m.OnRopeKind() == ClimbSim.GK.Trav || (m.classic && bx > 2225 && bx < 2765 && m.B.y > 950 && n == 0)) Trav(ref k, n);
            else if (swingPhase > 0) Swing(ref k, dt, n);
            else if (m.HeldRope(0)) Rope0(ref k, n);
            else Wall(ref k, n);
        }

        // ------------------------------------------------------------------ rock wall
        Vector2? Pick(bool left, bool relaxed, out float tol)
        {
            var h = left ? m.HL : m.HR; var o = left ? m.HR : m.HL; tol = 8;
            float curY = h.g != null ? m.GPos(h.g).y : relaxed ? 99999 : wallCurY;
            if (h.g != null) wallCurY = curY;
            Vector2 op = o.g != null ? m.GPos(o.g) : new Vector2(m.B.x, m.B.y);
            // planning with both hands still on: once this hand lets go, the body hangs from the other one
            float armPred = m.feet.Count > 0 ? Mathf.Max(m.arm, 8) + 6 : Mathf.Max(m.arm, ClimbSim.ARM_MIN) + 12;
            var sh = h.g != null && o.g != null ? new Vector2(op.x + (left ? -16 : 16), op.y + armPred) : m.Shoulder(left);
            float minGrip = Mathf.Min(m.HL.grip, m.HR.grip);
            Vector2? best = null; float bs = -1e9f; pickHold = null;
            foreach (var hd in m.HOLDS)
            {
                if (hd.t == ClimbSim.HT.Foot || hd.broken || hd.t == ClimbSim.HT.Crumble || m.Taken(hd) || Banned(hd)) continue;
                if (o.g != null && o.g.kind == ClimbSim.GK.Hold && o.g.h == hd) continue;
                if (Hyp(hd.x - sh.x, hd.y - sh.y) > ClimbSim.REACH - 7) continue;
                if (hd.y > op.y + (relaxed ? 70 : 12)) continue;
                if (hd.y > curY - 12) continue;
                if (Mathf.Abs(hd.x - op.x) > 105) continue;
                if (left && hd.x > op.x + 40) continue; if (!left && hd.x < op.x - 40) continue;
                float pen = hd.t == ClimbSim.HT.Crimp ? 30 : hd.t == ClimbSim.HT.Sloper ? 60 : hd.t == ClimbSim.HT.Rest ? (minGrip < 60 ? -25 : 0) : hd.t == ClimbSim.HT.Top ? -40 : 0;
                float sc = -hd.y - pen - 0.15f * Mathf.Abs(hd.x - m.B.x);
                if (sc > bs) { bs = sc; best = new Vector2(hd.x, hd.y); pickHold = hd; tol = hd.t == ClimbSim.HT.Crimp ? 5.5f : hd.t == ClimbSim.HT.Jug ? 8f : 10f; }
            }
            foreach (var p in m.PL)
            {
                if (p.n == "P0" || p.n == "P4" || p.n == "P5") continue;
                var e = new Vector2(Mathf.Clamp(sh.x, p.a - 8, p.b + 8), p.y + 2);
                if (Hyp(e.x - sh.x, e.y - sh.y) > ClimbSim.REACH - 7) continue;
                if (e.y > op.y + (relaxed ? 70 : 12) || e.y > curY - 12) continue;
                float sc = -e.y + 40;
                if (sc > bs) { bs = sc; best = e; pickHold = null; tol = 10f; }
            }
            return best;
        }

        void Wall(ref ClimbKeys k, int n)
        {
            if (n == 0) { wallCurY = 99999; planned = false; shakeHold = null; Air(ref k); return; }
            if (n == 2)
            {
                shakeHold = null;
                wallTgt = null; wallMover = -1;
                if (IsTop(m.HL.g) || IsTop(m.HR.g)) { k.u = true; return; }
                // shake out on the green rest holds when the grip is getting low
                bool rest = IsHold(m.HL.g) && IsHold(m.HR.g) && m.HL.g.h.t == ClimbSim.HT.Rest && m.HR.g.h.t == ClimbSim.HT.Rest && m.feet.Count > 0;
                if (rest && Mathf.Min(m.HL.grip, m.HR.grip) < 90) { k.d = true; return; }
                float amin = m.feet.Count > 0 ? 8 : ClimbSim.ARM_MIN;
                if (m.arm > amin + 1.5f && phaseT < 1.3f) { k.u = true; return; }
                if (usePlan && IsHold(m.HL.g) && IsHold(m.HR.g))
                {   // follow a route worked out over the whole wall; a move that failed is left out of the next route
                    var st = NextStep(m.HL.g.h, m.HR.g.h);
                    if (st != null)
                    {
                        wallTgt = new Vector2(st.to.x, st.to.y); tgtHold = st.to; wallMover = st.left ? 0 : 1; planned = true; planOther = (st.left ? m.HR : m.HL).g.h; outT = 0; moveT = 0;
                        wallTol = st.to.t == ClimbSim.HT.Crimp ? 5.5f : st.to.t == ClimbSim.HT.Jug ? 8f : 10f;
                        if (st.left) lastFromL = m.HL.g.h; else lastFromR = m.HR.g.h;
                        Log?.Invoke($"plan t={m.t:0.0} L=({m.HL.g.h.x:0},{m.HL.g.h.y:0}) R=({m.HR.g.h.x:0},{m.HR.g.h.y:0}) move {(st.left ? "L" : "R")} to ({st.to.x:0},{st.to.y:0},{st.to.t}) arm={m.arm:0} feet={m.feet.Count} grip={m.HL.grip:0}/{m.HR.grip:0}");
                        if (st.left) holdL = false; else holdR = false; phaseT = 0; return;
                    }
                }
                planned = false;
                bool lowerLeft = m.GPos(m.HL.g).y >= m.GPos(m.HR.g).y;
                foreach (bool left in new[] { lowerLeft, !lowerLeft })
                {
                    var t = Pick(left, false, out float tol);
                    if (t == null) continue;
                    wallTgt = t; tgtHold = pickHold; wallTol = tol; wallMover = left ? 0 : 1; if (left) holdL = false; else holdR = false; phaseT = 0; return;
                }
                // nothing in reach (overhang): jump for it. A careful climber first tries the moves it had given up on
                if (careful && ban.Count > 0 && m.arm <= amin + 1.5f && IsHold(m.HL.g) && IsHold(m.HR.g) && clearedAt != (m.HL.g.h, m.HR.g.h)) { clearedAt = (m.HL.g.h, m.HR.g.h); ban.Clear(); return; }   // once per place: after that it is the jump
                k.u = true;
                // a jump takes grip: with tired hands, first shake them out one at a time
                if (!m.classic && Mathf.Min(m.HL.grip, m.HR.grip) < 48 && IsHold(m.HL.g) && IsHold(m.HR.g) && shakes < 6)
                {
                    bool sl = m.HL.grip <= m.HR.grip; shakeHold = (sl ? m.HL : m.HR).g.h; shakeLeft = sl; shakes++;
                    if (sl) holdL = false; else holdR = false; wallTgt = null; phaseT = 0; return;
                }
                if (m.arm <= amin + 1.5f || phaseT > 1.3f) { shakes = 0; k.c = true; phaseT = 0; if (IsHold(m.HL.g) && IsHold(m.HR.g)) lastJump = (m.HL.g.h, m.HR.g.h); Log?.Invoke($"dyno t={m.t:0.0} B=({m.B.x:0},{m.B.y:0}) arm={m.arm:0} L=({m.HL.x:0},{m.HL.y:0}) R=({m.HR.x:0},{m.HR.y:0}) feet={m.feet.Count}"); }
                return;
            }
            // one hand on: bring the free hand to its hold
            bool freeLeft = m.HL.g == null;
            if (shakeHold != null)
            {   // shaking out: the free hand hangs loose until it is fresh (or the other one is giving out), then goes back to its hold
                if (freeLeft != shakeLeft || shakeHold.broken || m.Taken(shakeHold) || Hyp(shakeHold.x - m.Shoulder(freeLeft).x, shakeHold.y - m.Shoulder(freeLeft).y) > ClimbSim.REACH + 20) shakeHold = null;
                else
                {
                    var fh = freeLeft ? m.HL : m.HR; var oh = freeLeft ? m.HR : m.HL;
                    if (fh.grip < 88 && oh.grip > 22) { k.u = true; return; }
                    if (MoveHand(ref k, freeLeft, new Vector2(shakeHold.x, shakeHold.y), 8f)) { shakeHold = null; phaseT = 0; }
                    return;
                }
            }
            bool far = wallTgt != null && Hyp(wallTgt.Value.x - m.Shoulder(freeLeft).x, wallTgt.Value.y - m.Shoulder(freeLeft).y) > ClimbSim.REACH - 2;
            if (planned && wallTgt != null && wallMover == (freeLeft ? 0 : 1))
            {   // a planned move gets a moment: the body is still swinging in under the hand that holds
                moveT += 1f / 120f; outT = far ? outT + 1f / 120f : 0;
                if (far && outT < 0.8f && moveT < 3f) far = false; else if (moveT >= 3f) far = true;
                if (far && tgtHold != null && planOther != null)
                {
                    var key = (planOther, tgtHold, freeLeft); edgeFails.TryGetValue(key, out int nf); edgeFails[key] = nf + 1;
                    edgeBan[key] = m.t + 20f * (nf == 0 ? 1 : nf == 1 ? 3 : 9);
                }
            }
            if (wallTgt == null || wallMover != (freeLeft ? 0 : 1) || (tgtHold != null && (m.Taken(tgtHold) || tgtHold.broken)) || far)
            {
                planned = false;
                if (wallTgt != null && tgtHold != null && wallMover == (freeLeft ? 0 : 1)) { ban[tgtHold] = m.t + 8f; Log?.Invoke($"  FAIL t={m.t:0.0} target ({tgtHold.x:0},{tgtHold.y:0}) sh=({m.Shoulder(freeLeft).x:0},{m.Shoulder(freeLeft).y:0}) B=({m.B.x:0},{m.B.y:0}) arm={m.arm:0} feet={m.feet.Count} taken={m.Taken(tgtHold)}"); }
                var t = Pick(freeLeft, false, out float tol) ?? Pick(freeLeft, true, out tol);
                wallTgt = t; tgtHold = pickHold; wallTol = tol; wallMover = freeLeft ? 0 : 1;
            }
            if (wallTgt == null)
            {   // nothing for the free hand. At the foot of the wall: step back down and start somewhere else
                stuckT += 1f / 120f;
                if (stuckT > 1f && m.grounded) { var hg = (freeLeft ? m.HR : m.HL).g; if (hg != null && hg.kind == ClimbSim.GK.Hold) ban[hg.h] = m.t + 20f; holdL = holdR = false; stuckT = 0; }
                return;
            }
            stuckT = 0;
            if (MoveHand(ref k, freeLeft, wallTgt.Value, wallTol)) { wallTgt = null; phaseT = 0; }
        }

        void Air(ref ClimbKeys k)
        {
            bool bestLeft = true; Vector2? best = null; float bd = 1e9f, tol = 8;
            foreach (bool left in new[] { true, false })
            {
                var h = left ? m.HL : m.HR; var sh = m.Shoulder(left);
                foreach (var hd in m.HOLDS)
                {
                    if (hd.t == ClimbSim.HT.Foot || hd.broken || hd.t == ClimbSim.HT.Crumble || hd.t == ClimbSim.HT.Sloper || m.Taken(hd)) continue;
                    if (hd.y > m.B.y - 10) continue;
                    if (Hyp(hd.x - sh.x, hd.y - sh.y) > ClimbSim.REACH + 45) continue;
                    float d = Hyp(hd.x - h.x, hd.y - h.y) + (hd.t == ClimbSim.HT.Crimp ? 25 : 0) + (hd.y - m.B.y) * 0.25f;
                    if (d < bd) { bd = d; best = new Vector2(hd.x, hd.y); bestLeft = left; tol = hd.t == ClimbSim.HT.Crimp ? 6 : 9; }
                }
            }
            if (best == null) { k.u = true; return; }
            MoveHand(ref k, bestLeft, best.Value, tol);
        }

        // ------------------------------------------------------------------ wind-blown rope
        void Rope0(ref ClimbKeys k, int n)
        {
            if (n == 2)
            {
                k.u = true;
                if (m.arm > ClimbSim.ARM_MIN + 1.5f && phaseT < 1.0f) return;
                if (Mathf.Min(m.HL.g.r, m.HR.g.r) < 44) return;      // high enough: keep pulling, the top comes
                bool left = m.HL.g.r > m.HR.g.r; if (left) holdL = false; else holdR = false; phaseT = 0; return;
            }
            bool freeLeft = m.HL.g == null; var o = freeLeft ? m.HR : m.HL;
            float rt = Mathf.Max(20, o.g.r - 34); var p = m.RopePt(0, rt); var sh = m.Shoulder(freeLeft);
            if (Hyp(p.x - sh.x, p.y - sh.y) > ClimbSim.REACH - 6) p = m.RopePt(0, Mathf.Max(20, o.g.r - 14));
            if (MoveHand(ref k, freeLeft, p, 9)) phaseT = 0;
        }

        // ------------------------------------------------------------------ swing
        Vector2 OnRope1(Vector2 from)
        {
            var R = m.ROPES[1]; var tp = m.RTip(R); var a = new Vector2(R.ax, R.ay); var d = tp - a; float l = d.sqrMagnitude;
            float t = Mathf.Clamp(Vector2.Dot(from - a, d) / l, 70f / Mathf.Sqrt(l), 0.985f); return a + d * t;
        }
        void Swing(ref ClimbKeys k, float dt, int n)
        {
            bool onEdgeL = m.HL.g != null && m.HL.g.kind == ClimbSim.GK.Edge, onEdgeR = m.HR.g != null && m.HR.g.kind == ClimbSim.GK.Edge;
            if (swingPhase == 1)
            {   // in the air after the jump: catch the rope with both hands
                if (n == 2) { swingPhase = 2; swingPeak = 0; swingRun = 0; return; }
                bool first = Hyp(m.HL.x - OnRope1(new Vector2(m.HL.x, m.HL.y)).x, m.HL.y - OnRope1(new Vector2(m.HL.x, m.HL.y)).y) <= Hyp(m.HR.x - OnRope1(new Vector2(m.HR.x, m.HR.y)).x, m.HR.y - OnRope1(new Vector2(m.HR.x, m.HR.y)).y);
                if (n == 1) first = m.HL.g == null;
                var h = first ? m.HL : m.HR;
                MoveHand(ref k, first, OnRope1(new Vector2(h.x, h.y)), 10);
                if (n == 0)
                {   // the other hand presses too when it happens to be on the rope
                    var o = first ? m.HR : m.HL;
                    if (o.tgt != null && o.cd <= 0) { if (first) holdR = true; else holdL = true; }
                }
                return;
            }
            if (swingPhase == 2)
            {   // pump with both hands, arms long, until the far side is in reach
                if (n == 0) { swingPhase = 1; return; }
                if (n == 1)
                {
                    bool fl = m.HL.g == null; var og = (fl ? m.HR : m.HL).g;
                    if (og.kind != ClimbSim.GK.Rope) { swingPhase = 4; return; }
                    MoveHand(ref k, fl, m.RopePt(1, Mathf.Max(80, og.r - 14)), 9); return;
                }
                // let go when the flight would carry the body onto the far cliff top
                if (m.v.x > 60)
                {
                    float a = 750, b = m.v.y, c = m.B.y + 44 - 330;       // feet reach the top level when a t^2 + b t + c = 0
                    float disc = b * b - 4 * a * c;
                    if (c < 0 && disc > 0)
                    {
                        float t = (-b + Mathf.Sqrt(disc)) / (2 * a), lx = m.B.x + m.v.x * t;
                        float apex = m.B.y - (b < 0 ? b * b / 3000f : 0);            // a fall of more than 190 hurts
                        if (lx > 1816 && lx < 2030 && 286 - apex < 165) { holdL = holdR = false; swingPhase = 6; return; }
                    }
                }
                if (m.grounded && m.pl == 3) { holdL = holdR = false; swingPhase = 6; return; }
                swingRun += dt;
                if (m.arm < ClimbSim.ARM_MAX - 1) k.d = true;
                float sx = m.Shoulder(false).x;
                if (m.v.x > 15) { k.r = true; swingPeak = Mathf.Max(swingPeak, sx); }
                else if (m.v.x < -15) k.l = true;
                else if (m.B.x < 1500) k.r = true; else k.l = true;
                return;
            }
            if (swingPhase == 6) return;   // flying to the far side
            if (swingPhase == 3)
            {   // right hand reaches for the far ledge while the left keeps the rope
                if (onEdgeR) { holdL = false; swingPhase = 4; return; }
                if (n == 0) return;
                var sh = m.Shoulder(false);
                var e = new Vector2(Mathf.Clamp(sh.x + 30, 1811, 1845), 332);
                MoveHand(ref k, false, e, 10);
                if (m.v.x < -120 && m.B.x < 1640 && !holdR) { swingPhase = 5; }
                return;
            }
            if (swingPhase == 5)
            {   // missed this swing: right hand back on the rope and pump again
                if (n == 2) { swingPhase = 2; swingPeak = 0; swingRun = 0; return; }
                if (m.HL.g == null) return;
                MoveHand(ref k, false, m.RopePt(1, Mathf.Max(80, m.HL.g.r - 14)), 9);
                return;
            }
            // 4: both hands to the ledge, then pull up
            if (n == 2 && onEdgeL && onEdgeR) { k.u = true; return; }
            if (!onEdgeR) { if (m.HR.g == null) MoveHand(ref k, false, new Vector2(Mathf.Clamp(m.Shoulder(false).x + 10, 1811, 1845), 332), 10); return; }
            MoveHand(ref k, true, new Vector2(Mathf.Max(1810, m.HR.x - 22), 332), 10);
        }

        // ------------------------------------------------------------------ rappel
        void Rap(ref ClimbKeys k)
        {
            var R = m.rap; holdL = holdR = false;
            ClimbSim.Rock next = null; foreach (var r in m.ROCKS) if (R.y + 30 < r.y + r.h) { next = r; break; }
            bool onWall = R.out_ <= 1;
            if (!onWall)
            {   // flying: no brake until past the rock we kicked over, then brake to come back early
                k.c = !R.onRock && (kickRock == null || R.y - 34 > kickRock.y + kickRock.h); charging = false; return;
            }
            if (next == null)
            {
                float left = ClimbSim.RAP_Y2 - 44 - R.y;
                k.c = R.v > (left < 90 ? 140 : 240); return;
            }
            float c = next.p <= 45 ? .45f : next.p <= 60 ? .56f : .62f;
            float vout = 90 + c * 430, need = next.p + 5;
            float tin = (vout - Mathf.Sqrt(vout * vout - 4 * 310 * need)) / (2 * 310);
            float din = 40 * tin + 125 * tin * tin;
            float kickY = next.y - next.h - 30 - din - 8, startY = kickY - 40 * c;
            if (charging)
            {
                k.c = true;
                if (R.charge < c) k.u = true; else { charging = false; kickRock = next; }
                return;
            }
            float brake = Mathf.Max(0, (R.v * R.v - 1600) / 3000f);
            if (R.y >= startY - brake - 6)
            {
                k.c = true;
                if (R.v <= 60) { charging = true; k.u = true; }
            }
            else k.c = R.v > 300;
        }

        // ------------------------------------------------------------------ rope traverse
        void Trav(ref ClimbKeys k, int n)
        {
            if (n == 0) return;
            bool windy = m.warn > 0 || m.gust > 0;
            cKey = windy;
            if (n == 1 && travEnd)
            {
                if (m.B.x >= 2738 || (m.B.x > 2733 && m.v.x <= 0)) holdL = holdR = false;
                return;
            }
            if (n == 1)
            {
                bool freeLeft = m.HL.g == null; var o = freeLeft ? m.HR : m.HL; var op = m.GPos(o.g); var sh = m.Shoulder(freeLeft);
                float tx = Mathf.Min(op.x + 34, 2738); var t = new Vector2(tx, ClimbSim.RopeY(tx));
                if (Hyp(t.x - sh.x, t.y - sh.y) > ClimbSim.REACH - 6) { tx = Mathf.Min(op.x + 16, 2738); t = new Vector2(tx, ClimbSim.RopeY(tx)); }
                if (MoveHand(ref k, freeLeft, t, tx >= 2738 ? 3 : 9)) phaseT = 0;
                return;
            }
            if (Mathf.Max(m.HL.x, m.HR.x) >= 2733) { if (m.HL.x < m.HR.x) holdL = false; else holdR = false; travEnd = true; return; }   // left hand on the far end: drop the right, swing under, let go
            if (windy) return;
            if (m.arm > ClimbSim.ARM_MIN + 1.5f && phaseT < 1.0f) { k.u = true; return; }
            if (m.HL.x < m.HR.x) holdL = false; else holdR = false; phaseT = 0;
        }
    }
}
