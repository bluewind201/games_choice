using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClayClimb
{
    public struct ClimbKeys { public bool u, d, l, r, z, x, c; }

    /// <summary>
    /// The climbing rules tested in the browser grey box (prototypes/web/climb-greybox.html, v3),
    /// moved over one to one. It keeps the prototype's own units (side view, pixels, y pointing down)
    /// so every tuned number stays as tested; ClimbCourse turns them into metres for the 3D scene.
    /// Sections: rock wall, wind-blown rope, big swing, rappel, rope traverse, overhang wall.
    /// </summary>
    public class ClimbSim
    {
        public const float GRAV = 1500, ARM_MIN = 28, ARM_MAX = 74, REACH = 88, HAND_V = 150, HAND_V_AIR = 230, KICK_SLAM = .79f;

        public class Plat { public string n; public float y, a, b; }
        public class Face { public float x, y1, y2; public bool solidLeft; }
        public class Wall { public float x1, x2, y1, y2; public bool hasOver; public float over0, over1; }
        public enum HT { Jug, Crimp, Sloper, Rest, Crumble, Top, Foot }

        /// <summary>
        /// A rock wall quest described by numbers: the same recipe makes an easy first wall or a tall mean one.
        /// </summary>
        [System.Serializable]
        public class WallSpec
        {
            public int level = 1, seed = 7;
            public float height = 590, width = 350;       // sim pixels (87 px = 1 m)
            public float rowGap = 56, colGap = 74;        // distance between hand holds: wider = longer reaches
            public float crimp = .24f, sloper = .09f, crumble = .06f;   // share of small, slippery and breaking holds
            public float footDensity = .8f;               // how many foot holds there are (fewer = more hanging on the arms)
            public int restEvery = 6;                     // a row of green rest holds every this many rows (0 = none)
            public float wind;                            // gusts across the wall (0 = calm, 1 = strong): hold on with both hands until they pass
            public float overhang;                        // height of a band of rock that leans out (sim pixels, 0 = none): no footholds there, the arms carry the body
            public float ledge;                           // a shelf to stand on this far up the wall (share of the height, 0 = none): falls restart from it
            public static WallSpec Level(int n)
            {
                switch (n)
                {
                    case 1: return new WallSpec { level = 1, seed = 3, height = 590, rowGap = 56, colGap = 74, crimp = .18f, sloper = .06f, crumble = .04f, footDensity = .85f, restEvery = 6 };
                    case 2: return new WallSpec { level = 2, seed = 4, height = 950, rowGap = 56, colGap = 76, crimp = .26f, sloper = .10f, crumble = .08f, footDensity = .7f, restEvery = 7 };
                    default: return new WallSpec { level = 3, seed = 31, height = 1400, rowGap = 58, colGap = 78, crimp = .30f, sloper = .12f, crumble = .10f, footDensity = .55f, restEvery = 9 };
                }
            }
            /// <summary>
            /// The nine wall stages of a mountain: three kinds of rock (easy, normal, hard holds), each met three times
            /// on a higher wall. Stage 1-3 easy, 4-6 normal, 7-9 hard; within a kind the wall grows low, middle, high.
            /// </summary>
            public int stage;
            public static readonly float[] StageHeights = { 590, 950, 1400 };
            /// <summary>Walls the test climber finished without losing a heart, alone and in a race against the rival (found with climbtest/stage.sh search). A wall that is
            /// not in this list has not been proven climbable: only these are handed to players. [stage - 1][variant]</summary>
            public static readonly int[][] StageSeedPool =
            {
                new[] { 1, 2, 4, 5, 3 }, new[] { 1, 2, 3, 4, 5 }, new[] { 1, 4, 5, 6, 7 },
                new[] { 3, 2, 5, 6, 4 }, new[] { 9, 11, 8, 4, 10 }, new[] { 15, 14, 8, 2, 5 },
                new[] { 9, 6, 3, 5, 11 }, new[] { 15, 33, 35, 22, 6 }, new[] { 62, 79, 26, 60, 77 },
            };
            /// <summary>variant picks another proven wall of the same stage (a retry or a second mountain does not repeat the same holds).</summary>
            public static WallSpec Stage(int n, int variant = 0)
            {
                n = n < 1 ? 1 : n > 9 ? 9 : n; var w = Level((n - 1) / 3 + 1);
                w.stage = n; w.height = StageHeights[(n - 1) % 3]; var pool = StageSeedPool[n - 1]; w.seed = pool[(variant % pool.Length + pool.Length) % pool.Length];
                w.wind = n >= 7 ? 1f : n >= 4 ? .6f : 0f;   // the wind starts on the normal rock and blows harder on the hard rock
                if (n >= 7) w.overhang = 160;   // the hard rock leans out over the climber for a stretch
                if ((n - 1) % 3 == 2) w.ledge = .5f;   // the high walls have a shelf half way up
                return w;
            }
            /// <summary>Seeds of the big walls the test climber finished without losing a heart (climbtest/tall.sh search). [n - 1]</summary>
            public static readonly int[] TallSeeds = { 1, 5, 1, 21, 17, 21 };
            /// <summary>
            /// The big walls of the mountain: few, each much higher than a stage wall, with one shelf half way up.
            /// 1 easy rock, 2-3 normal rock (3 with wind), 4 hard rock in the wind, 5 hard rock leaning out, 6 the summit wall.
            /// </summary>
            public static WallSpec Tall(int n)
            {
                n = n < 1 ? 1 : n > 6 ? 6 : n; var w = Level(n <= 1 ? 1 : n <= 3 ? 2 : 3);
                w.stage = 10 + n; w.height = TallHeights[n - 1]; w.seed = TallSeeds[n - 1]; w.ledge = .5f;
                w.wind = n >= 5 ? 1f : n == 4 ? .8f : n == 3 ? .6f : 0f;
                if (n >= 5) w.overhang = 160;
                return w;
            }
            public static readonly float[] TallHeights = { 1500, 1800, 2000, 2200, 2200, 2400 };
        }
        /// <summary>true = the first hand-built course with all six sections; false = one generated quest.</summary>
        public bool classic = true; public WallSpec wallSpec;
        public int goalPl = 6; public float goalX = 3150, startX = 120;
        /// <summary>Index in PL of the shelf in the middle of a generated wall, or -1.</summary>
        public int ledgePl = -1;
        public class Hold { public float x, y; public HT t; public float tm; public bool broken; }
        /// <summary>Another climber on the same wall (a race): a hold one of them has in hand is not free for the other.</summary>
        public ClimbSim rival;
        public bool Holding(Hold h) => (HL != null && HL.g != null && HL.g.h == h) || (HR != null && HR.g != null && HR.g.h == h);
        public bool Taken(Hold h) => rival != null && rival.Holding(h);
        /// <summary>Both climbers use the very same holds, so a hold that crumbles for one is gone for the other too.</summary>
        /// <summary>Losing the race up the wall costs a heart like any other hurt. With hearts left the climb goes on;
        /// with none left it is back to the last shelter (in a single quest scene: the start).</summary>
        public void LoseRace(string who) { if (!Hurt(who + "가 먼저 올랐어요")) msgT = 2.4f; }
        public void ShareWall(ClimbSim other) { HOLDS.Clear(); HOLDS.AddRange(other.HOLDS); rival = other; other.rival = this; }
        public enum GK { Hold, Rope, Trav, Edge }
        public class Grab { public GK kind; public Hold h; public int ri; public float r; public Plat pl; public float x, y, q, d; }
        public class Rope { public float ax, ay, L, Lc, th, om; public bool wind; public float face; public float parkX, parkY; public bool parked; }
        public class Rock { public float y, h, p; public bool hit; }
        public class Hand
        {
            public bool left; public Grab g, tgt; public float x, y, ox, oy = -60, grip = 100, cd, win;
            public bool hasW; public float wx, wy;
        }
        public class Rappel { public float y, v, out_, vout, charge, heat, burn, stun, kick; public bool onRock; }
        public class LockT { public int ri; public float r, r0; }
        public struct Pop { public float x, y, t; public string m; public bool bad; }
        public enum S { Ground, Climb, Rappel }

        public Plat[] PL =
        {
            new Plat{n="P0",y=1300,a=20,b=760}, new Plat{n="P1",y=700,a=420,b=990}, new Plat{n="P2",y=300,a=1015,b=1295},
            new Plat{n="P3",y=330,a=1820,b=2075}, new Plat{n="P4",y=1150,a=2085,b=2228}, new Plat{n="P5",y=1150,a=2745,b=3050},
            new Plat{n="P6",y=650,a=2830,b=3280},
        };
        public float[][] BLOCKS =
        {
            new float[]{400,700,1010,1400}, new float[]{1010,300,1300,1400}, new float[]{1820,330,2080,1400},
            new float[]{2080,1150,2230,1400}, new float[]{2740,1150,3300,1400}, new float[]{2820,650,3300,1150},
        };
        public Face[] FACES =
        {
            new Face{x=1300,y1=300,y2=1450,solidLeft=true}, new Face{x=1820,y1=330,y2=1450}, new Face{x=1010,y1=300,y2=700},
        };
        public Wall[] WALLS =
        {
            new Wall{x1=410,x2=760,y1=700,y2=1290}, new Wall{x1=2820,x2=3060,y1=650,y2=1140,hasOver=true,over0=770,over1=935},
        };
        // feel values the course can change while playing (see ClimbTuning)
        public float handSpeed = 1f, pullSpeed = 120f, swingPump = 520f, travGripScale = 0.8f;
        public const float SWING_MAX = 1.2f;   // about 69 degrees
        public const float RAP_X = 2080, RAP_Y1 = 330, RAP_Y2 = 1150, TR_X1 = 2240, TR_X2 = 2740, TR_Y = 1040;

        public readonly List<Hold> HOLDS = new List<Hold>();
        public Rope[] ROPES =
        {
            new Rope{ax=962,ay=290,L=415,Lc=250,wind=true,face=1004},
            new Rope{ax=1500,ay=40,L=340,Lc=220,parkX=1288,parkY=250,parked=true},
        };
        public Rock[] ROCKS = { new Rock{y=590,h=22,p=40}, new Rock{y=800,h=26,p=70}, new Rock{y=1005,h=24,p=55} };

        static float Q(Grab g) => g.kind == GK.Rope ? 1.15f : g.kind != GK.Hold ? 1f : QH(g.h.t);
        static float QH(HT t) { switch (t) { case HT.Crimp: return 1.9f; case HT.Sloper: return 1.3f; case HT.Rest: return .3f; case HT.Top: return .8f; default: return 1f; } }
        static float GR(Grab g) { if (g.kind != GK.Hold) return 13; switch (g.h.t) { case HT.Crimp: return 8; case HT.Jug: case HT.Crumble: return 11; default: return 13; } }

        // ---------- state ----------
        public S s; public int pl; public float x; public Vector2 B, v; public int face = 1; public float walk, arm;
        public Hand HL, HR; public readonly List<Vector2> feet = new List<Vector2>();
        public LockT lockT; public bool hook, grounded; public float? fallY; public Rappel rap;
        public int hearts; public float t; public string msg = ""; public float msgT; public bool done; public string section;
        public int cpPl; public float cpX; public readonly List<Pop> pops = new List<Pop>();
        public float gustT, gust, warn; public int gustDir = 1;
        /// <summary>A wall with wind: a gust is on its way (warning) or blowing.</summary>
        public bool WallWind => !classic && wallSpec != null && wallSpec.wind > 0;
        public bool WallGust => WallWind && gust > 0 && s == S.Climb && OnRopeKind() == null;
        // counters for tests and the HUD
        public int hurts, restarts, grabs, misses;

        long seed = 7;
        double Rnd() { seed = seed * 16807 % 2147483647; return seed / 2147483647.0; }

        ClimbKeys held, prev; readonly List<char> edges = new List<char>();

        public ClimbSim(WallSpec w)
        {
            classic = false; wallSpec = w; seed = w.seed;
            float wx1 = 410, wx2 = wx1 + w.width, topY = 1290 - w.height;
            PL = new[] { new Plat { n = "P0", y = 1300, a = 20, b = wx2 }, new Plat { n = "T1", y = topY, a = wx1 + 10, b = wx2 + 540 } };
            // the wall is built in parts, each from a floor to an edge to climb onto: ground to top, or ground to shelf and shelf to top
            var parts = new List<float[]> { new[] { 1300f, topY } };
            if (w.ledge > 0)
            {
                float ly = (float)System.Math.Round(1300 - w.height * w.ledge);
                PL = new[] { PL[0], PL[1], new Plat { n = "L1", y = ly, a = wx1 + 8, b = wx2 - 8 } }; ledgePl = 2;
                parts = new List<float[]> { new[] { 1300f, ly }, new[] { ly, topY } };
            }
            BLOCKS = new[] { new float[] { wx1 - 10, topY, wx2 + 560, 1400 } };
            FACES = new Face[0]; WALLS = new[] { new Wall { x1 = wx1, x2 = wx2, y1 = topY, y2 = 1290 } };
            ROPES = new Rope[0]; ROCKS = new Rock[0];
            float ov0 = 0, ov1 = 0;
            if (w.overhang > 0) { ov0 = (float)System.Math.Round(topY + w.height * .24f); ov1 = ov0 + w.overhang; WALLS[0].hasOver = true; WALLS[0].over0 = ov0; WALLS[0].over1 = ov1; }
            goalPl = 1; goalX = wx2 + 140; startX = 120;
            int row = 0;
            foreach (var part in parts)
            {
                float y0 = part[0] - 108, lastY = y0;
                // under and just above the overhang the feet find nothing and the arms hang long, so the rows of holds are closer there:
                // the way through is always there for the hands, it just costs grip
                for (float y = y0; y > part[1] + 40; y -= (ov1 > 0 && y <= ov1 + 30 && y > ov0 - 64 ? 36 : w.rowGap), row++)
                    for (float hx = wx1 + 38 + (row % 2) * w.colGap * .5f; hx < wx2 - 20; hx += w.colGap)
                    {
                        double r = Rnd(); HT t = r < w.crimp ? HT.Crimp : r < w.crimp + w.sloper ? HT.Sloper : r < w.crimp + w.sloper + w.crumble ? HT.Crumble : HT.Jug;
                        if (w.restEvery > 0 && row % w.restEvery == w.restEvery - 2 && hx > wx1 + w.width * .25f && hx < wx1 + w.width * .78f) t = HT.Rest;
                        if (y == y0) t = HT.Jug;
                        lastY = y;
                        if (ov1 > 0 && y > ov0 - 6 && y < ov1 + 6 && t != HT.Crimp) t = HT.Jug;   // on the overhang: big holds and small ones, nothing that slips or breaks
                        double ox = (Rnd() - .5) * 14, oy = (Rnd() - .5) * 12;
                        H((float)(hx + ox), (float)(y + oy), t);
                    }
                // the edge must be in reach of the last row without a jump: where the rows end too low, one more row of good holds closes the gap
                if (w.stage > 0 && lastY - (part[1] + 8) > 62)
                    for (float hx = wx1 + 38 + (row % 2) * w.colGap * .5f; hx < wx2 - 20; hx += w.colGap) { double ox = (Rnd() - .5) * 14; H((float)(hx + ox), part[1] + 8 + 52, Rnd() < w.crimp ? HT.Crimp : HT.Jug); }
                for (float hx = wx1 + 82; hx < wx2 - 40; hx += 96) H(hx, part[1] + 8, HT.Top);
            }
            foreach (var part in parts)
                for (float y = part[0] - 30; y > part[1] + 40; y -= 34)
                    for (double hx = wx1 + 20; hx < wx2 - 10; hx += 58 + ((y / 34.0) % 3) * 7)
                        if (Rnd() < w.footDensity) { double ox = Rnd() * 20, oy = Rnd() * 10; if (ov1 > 0 && y > ov0 - 10 && y < ov1 + 40) continue; H((float)(hx + ox), (float)(y + oy), HT.Foot); }
            seedStart = w.seed;
            Reset();
            Say("↑ 누른 채 Z(왼손)·X(오른손)로 벽을 잡아요", 3);
        }
        long seedStart = 7;
        public ClimbSim()
        {
            // wall A (staggered grid, mixed hold types)
            int row = 0;
            for (int y = 1192; y > 740; y -= 56, row++)
                for (int hx = 448 + (row % 2) * 36; hx < 740; hx += 74)
                {
                    double r = Rnd(); HT t = r < .24 ? HT.Crimp : r < .33 ? HT.Sloper : r < .39 ? HT.Crumble : HT.Jug;
                    if (y < 1020 && y > 960 && hx > 500 && hx < 680) t = HT.Rest;
                    if (y > 1150) t = HT.Jug;
                    double ox = (Rnd() - .5) * 14, oy = (Rnd() - .5) * 12;
                    H((float)(hx + ox), (float)(y + oy), t);
                }
            H(492, 708, HT.Top); H(588, 708, HT.Top); H(684, 708, HT.Top);
            for (int y = 1270; y > 740; y -= 34)
                for (double hx = 430; hx < 750; hx += 58 + ((y / 34.0) % 3) * 7)
                    if (Rnd() < .8) { double ox = Rnd() * 20, oy = Rnd() * 10; H((float)(hx + ox), (float)(y + oy), HT.Foot); }
            // wall B: crimpy, rest, overhang with no feet, needs swing + jump
            H(2865, 1108, HT.Jug); H(2940, 1100, HT.Jug); H(3015, 1106, HT.Jug);
            H(2900, 1052, HT.Crimp); H(2975, 1048, HT.Jug); H(3040, 1055, HT.Sloper);
            H(2865, 996, HT.Rest); H(2945, 992, HT.Rest); H(3020, 1000, HT.Crimp);
            H(2905, 942, HT.Crimp); H(2985, 938, HT.Jug);
            H(2880, 888, HT.Jug); H(2990, 884, HT.Crimp);
            H(2905, 765, HT.Jug); H(2955, 768, HT.Jug); H(3010, 770, HT.Sloper);
            H(2955, 738, HT.Jug); H(2870, 712, HT.Crimp); H(2950, 700, HT.Crumble); H(3030, 710, HT.Crimp);
            H(2910, 662, HT.Top); H(3000, 662, HT.Top);
            for (int y = 1130; y > 960; y -= 34) for (int hx = 2840; hx < 3050; hx += 62) if (Rnd() < .6) { double ox = Rnd() * 18, oy = Rnd() * 10; H((float)(hx + ox), (float)(y + oy), HT.Foot); }
            for (int y = 745; y > 670; y -= 34) for (int hx = 2840; hx < 3050; hx += 62) if (Rnd() < .6) { double ox = Rnd() * 18, oy = Rnd() * 10; H((float)(hx + ox), (float)(y + oy), HT.Foot); }
            Reset();
            Say("↑ 누른 채 Z(왼손)·X(오른손)로 벽을 잡아요", 3);
        }
        void H(float hx, float hy, HT t) => HOLDS.Add(new Hold { x = hx, y = hy, t = t });

        public Vector2 RTip(Rope R) => R.parked ? new Vector2(R.parkX, R.parkY) : new Vector2(R.ax + Mathf.Sin(R.th) * R.L, R.ay + Mathf.Cos(R.th) * R.L);
        public Vector2 RopePt(int ri, float r)
        {
            var R = ROPES[ri]; var tp = RTip(R); var a = new Vector2(R.ax, R.ay); float l = (tp - a).magnitude; if (l == 0) l = 1;
            return a + (tp - a) / l * r;
        }
        public float WindF() => 420 * Mathf.Sin(t * 1.1f) + 150 * Mathf.Sin(t * 2.9f + 1);
        public static float RopeY(float px) => TR_Y + 34 * Mathf.Sin(Mathf.PI * Mathf.Min(1, Mathf.Max(0, (px - TR_X1) / (TR_X2 - TR_X1))));

        bool Held(char k) { switch (k) { case 'u': return held.u; case 'd': return held.d; case 'l': return held.l; case 'r': return held.r; case 'z': return held.z; case 'x': return held.x; default: return held.c; } }
        Hand Hd(bool left) => left ? HL : HR;
        bool HeldHand(Hand h) => h.left ? held.z : held.x;

        void ResetRopes() { if (!classic) return; ROPES[0].th = 0; ROPES[0].om = 0; ROPES[1].parked = true; ROPES[1].th = 0; ROPES[1].om = 0; }
        public void Reset()
        {
            seed = seedStart; foreach (var h in HOLDS) { h.broken = false; h.tm = 0; }
            hearts = 5; t = 0; msg = ""; msgT = 0; done = false; section = "출발"; cpPl = 0; cpX = startX; pops.Clear();
            gustT = 3; gust = 0; warn = 0; ResetRopes();
            s = S.Ground; pl = 0; x = startX; B = new Vector2(startX, PL[0].y - 44); v = Vector2.zero; face = 1; walk = 0; arm = ARM_MAX;
            HL = new Hand { left = true }; HR = new Hand { left = false };
            feet.Clear(); lockT = null; hook = false; fallY = null; grounded = true; rap = null;
            foreach (var r in ROCKS) r.hit = false;
        }
        public void Say(string m, float tt = 1.6f) { msg = m; msgT = tt; }
        void PopUp(float px, float py, string m, bool bad = false) => pops.Add(new Pop { x = px, y = py, m = m, bad = bad, t = 1 });
        bool Hurt(string m)
        {
            hearts--; hurts++; Say(m + " ♥-1", 1.8f);
            if (hearts <= 0) { restarts++; Reset(); Say("기운이 다 빠졌어요. 쉼터에서 다시!", 2.6f); return true; }
            return false;
        }
        void Respawn()
        {
            var p = PL[cpPl]; s = S.Ground; pl = cpPl; x = cpX; B = new Vector2(x, p.y - 44); v = Vector2.zero;
            foreach (var h in new[] { HL, HR }) { h.g = null; h.grip = 100; h.cd = 0; }
            lockT = null; hook = false; fallY = null; rap = null; arm = ARM_MAX;
            foreach (var h in HOLDS) { h.broken = false; h.tm = 0; }
            ResetRopes();
        }
        /// <summary>Test helper: start from a checkpoint platform.</summary>
        public void Warp(int i, float px) { Reset(); cpPl = i; cpX = px; Respawn(); Arrive(i); }

        struct AimT { public float x, y; public bool none; }
        AimT Aim()
        {
            float dx = (held.r ? 1 : 0) - (held.l ? 1 : 0), dy = (held.d ? 1 : 0) - (held.u ? 1 : 0);
            if (dx == 0 && dy == 0) return new AimT { x = 0, y = -1, none = true };
            float m = Mathf.Sqrt(dx * dx + dy * dy); return new AimT { x = dx / m, y = dy / m };
        }
        public Vector2 Shoulder(bool left) => new Vector2(B.x + (left ? -8 : 8), B.y - 20);
        public int NGrab() => (HL.g != null ? 1 : 0) + (HR.g != null ? 1 : 0);

        // ---------- grabbables ----------
        static Vector2 ClosestOnSeg(float px, float py, float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1, dy = y2 - y1, l = dx * dx + dy * dy; float tt = l != 0 ? ((px - x1) * dx + (py - y1) * dy) / l : 0;
            tt = Mathf.Clamp01(tt); return new Vector2(x1 + dx * tt, y1 + dy * tt);
        }
        static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);
        List<Grab> Candidates(float px, float py, float rad)
        {
            var o = new List<Grab>();
            foreach (var h in HOLDS) { if (h.t == HT.Foot || h.broken || Taken(h)) continue; float d = Hyp(h.x - px, h.y - py); if (d <= rad) o.Add(new Grab { kind = GK.Hold, h = h, x = h.x, y = h.y, d = d }); }
            for (int ri = 0; ri < ROPES.Length; ri++)
            {
                var R = ROPES[ri]; var tp = RTip(R); var c = ClosestOnSeg(px, py, R.ax, R.ay, tp.x, tp.y);
                float d = Hyp(c.x - px, c.y - py), r = Hyp(c.x - R.ax, c.y - R.ay);
                if (d <= rad && r > (ri != 0 ? 60 : 14)) o.Add(new Grab { kind = GK.Rope, ri = ri, r = r, x = c.x, y = c.y, d = d });
            }
            for (float sx = TR_X1; classic && sx < TR_X2; sx += 20)
            {
                var c = ClosestOnSeg(px, py, sx, RopeY(sx), sx + 20, RopeY(sx + 20)); float d = Hyp(c.x - px, c.y - py);
                if (d <= rad) { o.Add(new Grab { kind = GK.Trav, x = c.x, y = c.y, d = d }); break; }
            }
            foreach (var p in PL)
            {
                if (p.n == "P0" || p.n == "P4" || p.n == "P5") continue;
                var c = ClosestOnSeg(px, py, p.a - 12, p.y + 2, p.b + 12, p.y + 2); float d = Hyp(c.x - px, c.y - py);
                if (d <= rad) o.Add(new Grab { kind = GK.Edge, pl = p, x = c.x, y = c.y, d = d });
            }
            foreach (var g in o) g.q = Q(g);
            return o;
        }
        /// <summary>Where a free hand reaches from the ground (first grab off a platform).</summary>
        Grab TargetFor(bool left, out Vector2 at)
        {
            var sh = Shoulder(left); var a = Aim(); Grab best = null; float bs = -1e9f;
            var ap = new Vector2(sh.x + a.x * REACH * .85f, sh.y + a.y * REACH * .85f);
            var list = Candidates(sh.x, sh.y, REACH + 4); list.AddRange(Candidates(ap.x, ap.y, 44));
            var other = Hd(!left).g;
            foreach (var c in list)
            {
                float vx = c.x - sh.x, vy = c.y - sh.y, l = Hyp(vx, vy); if (l > REACH + 4) continue; if (l == 0) l = 1;
                float dot = (vx * a.x + vy * a.y) / l; if (dot < (a.none ? .5f : .6f)) continue;
                if (other != null && c.kind == GK.Hold && other.kind == GK.Hold && c.h == other.h) continue;
                if (other != null && c.kind == GK.Hold) { if (left && c.x > other.x + 40) continue; if (!left && c.x < other.x - 40) continue; }
                float sc = dot * 4 + l / REACH * .5f; if (sc > bs) { bs = sc; best = c; }
            }
            at = best != null ? new Vector2(best.x, best.y) : new Vector2(sh.x + a.x * REACH, sh.y + a.y * REACH);
            return best;
        }

        // ---------- climbing physics ----------
        public Vector2 GPos(Grab g) => g.kind == GK.Rope ? RopePt(g.ri, g.r) : new Vector2(g.x, g.y);
        void SetOff(bool left) { var h = Hd(left); var sh = Shoulder(left); h.ox = h.x - sh.x; h.oy = h.y - sh.y; h.wx = h.x; h.wy = h.y; h.hasW = true; }
        void Release(bool left, string why = null, float cd = 0)
        {
            var h = Hd(left); if (h.g == null) return; h.g = null; h.cd = cd; h.win = 0; SetOff(left); if (why != null) PopUp(h.x, h.y - 16, why, true);
            if (NGrab() == 0 && !grounded) { fallY = B.y; lockT = null; hook = false; }
        }
        public GK? OnRopeKind()
        {
            if (HL.g != null && (HL.g.kind == GK.Rope || HL.g.kind == GK.Trav)) return HL.g.kind;
            if (HR.g != null && (HR.g.kind == GK.Rope || HR.g.kind == GK.Trav)) return HR.g.kind;
            return null;
        }
        public bool HeldRope(int ri) => (HL.g != null && HL.g.kind == GK.Rope && HL.g.ri == ri) || (HR.g != null && HR.g.kind == GK.Rope && HR.g.ri == ri);
        /// <summary>What the free hand would catch right now (null = a miss).</summary>
        Grab CatchAt(bool left)
        {
            var h = Hd(left); var other = Hd(!left).g; Grab best = null;
            foreach (var c in Candidates(h.x, h.y, 14))
            {
                if (c.d > GR(c)) continue;
                if (other != null && c.kind == GK.Hold && other.kind == GK.Hold && c.h == other.h) continue;
                if (best == null || c.d < best.d) best = c;
            }
            return best;
        }
        void GrabNow(bool left, Grab c)
        {
            var h = Hd(left); int was = NGrab(); h.g = c; h.win = 0; grabs++;
            if (c.kind == GK.Rope && ROPES[c.ri].parked) { var R = ROPES[c.ri]; R.parked = false; R.th = Mathf.Atan2(c.x - R.ax, c.y - R.ay); R.om = 0; }
            var sh = Shoulder(left); var p = GPos(c); arm = Mathf.Min(ARM_MAX, Mathf.Max(arm, Hyp(sh.x - p.x, sh.y - p.y)));
            if (was == 0 && fallY != null && B.y - fallY.Value > -400) PopUp(c.x, c.y - 20, "잡았다!");
            fallY = null;
            // added for Unity: catching a hanging rope takes the lift out of a jump, so the climber swings under
            // the rope instead of sailing up past its anchor
            if (c.kind == GK.Rope && v.y < -240) v.y = -240;
            if (c.kind == GK.Hold && c.h.t == HT.Crumble) PopUp(c.x, c.y - 18, "금이 갔어요!", true);
        }
        void Miss(bool left)
        {
            var h = Hd(left); h.win = 0; h.cd = .35f; misses++; PopUp(h.x, h.y - 14, "헛손질", true);
            var o = Hd(!left); if (o.g != null) o.grip = Mathf.Max(0, o.grip - 6);
        }

        static readonly bool[] Sides = { true, false };

        void UpdClimb(float dt)
        {
            var a = Aim();
            foreach (bool left in Sides) { var h = Hd(left); h.cd = Mathf.Max(0, h.cd - dt); if (h.g != null && !HeldHand(h)) Release(left); }
            foreach (char e in edges)
            {
                if (e == 'z' || e == 'x')
                {
                    var h = Hd(e == 'z');
                    if (h.g == null) { if (h.cd > 0) PopUp(h.x, h.y - 14, "…", true); else h.win = NGrab() > 0 ? .08f : .2f; }
                }
                if (e == 'c')
                {
                    var rk = OnRopeKind();
                    if (rk == null && NGrab() > 0)
                    { // dyno
                        float bend0 = Mathf.Min(1, (ARM_MAX - arm) / (ARM_MAX - ARM_MIN)); float pw = 270 + bend0 * 250;   // a jump is a last resort: a short hop that costs a lot of grip
                        if (HL.grip <= 25 && HR.grip <= 25) Say("손 힘이 모자라 점프할 수 없어요", 1.2f);
                        else
                        {
                            v.x += a.x * pw; v.y += a.y * pw;
                            foreach (bool sd in Sides) { Hd(sd).grip = Mathf.Max(0, Hd(sd).grip - 22); Release(sd, null, .12f); }
                            fallY = B.y; arm = ARM_MAX; Say(bend0 > .6f ? "힘껏 점프! 방향키로 손을 홀드에 맞추고 Z·X" : "점프! 방향키로 손 맞추고 Z·X", 1);
                        }
                    }
                    if (rk == GK.Rope) { var g = HL.g != null && HL.g.kind == GK.Rope ? HL.g : HR.g; var R = ROPES[g.ri]; float r = Hyp(B.x - R.ax, B.y - R.ay); lockT = new LockT { ri = g.ri, r = r, r0 = r }; }
                    if (rk == GK.Trav) hook = true;
                }
            }
            if (!held.c) { lockT = null; hook = false; }
            bool both = NGrab() == 2, air = NGrab() == 0;
            // free hands: steered by the arrows (no magnet). Arrows only pull/pump when both hands hold.
            float spd0 = v.magnitude;
            foreach (bool left in Sides)
            {
                var h = Hd(left);
                if (h.g != null) { var p = GPos(h.g); h.x = p.x; h.y = p.y; continue; }
                // the cursor stays where you put it in the world; it only follows the body when out of reach
                var sh = Shoulder(left); if (!h.hasW) { h.wx = sh.x + h.ox; h.wy = sh.y + h.oy; h.hasW = true; }
                if (!a.none) { float hv = (air ? HAND_V_AIR : HAND_V) * handSpeed; h.wx += a.x * hv * dt; h.wy += a.y * hv * dt; }
                { float dx = h.wx - sh.x, dy = h.wy - sh.y, l = Hyp(dx, dy); if (l > REACH) { h.wx = sh.x + dx * REACH / l; h.wy = sh.y + dy * REACH / l; } }
                float shk = spd0 > 180 ? Mathf.Min(9, (spd0 - 180) * .03f) : 0; // fast swinging = shaky hand
                h.x = h.wx + Mathf.Sin(t * 41 + (left ? 0 : 2)) * shk; h.y = h.wy + Mathf.Cos(t * 37 + (left ? 1 : 3)) * shk;
                var c = CatchAt(left); h.tgt = c;
                if (h.win > 0) { if (!HeldHand(h)) h.win = 0; else if (c != null) GrabNow(left, c); else { h.win -= dt; if (h.win <= 0) Miss(left); } }
            }
            int n = NGrab();
            // hold special rules
            foreach (bool left in Sides)
            {
                var h = Hd(left); if (h.g == null || h.g.kind != GK.Hold) continue; var hd = h.g.h;
                if (hd.t == HT.Crumble) { hd.tm += dt; if (hd.tm > 1.2f) { hd.broken = true; Release(left, "부서졌다!", .3f); continue; } }
                if (hd.t == HT.Sloper && Mathf.Abs(B.x - hd.x) > 26 && n < 2) { Release(left, "둥근 홀드에서 미끄러짐", .4f); continue; }
                if (hd.t == HT.Sloper && Mathf.Abs(B.x - hd.x) > 40) Release(left, "둥근 홀드에서 미끄러짐", .4f);
            }
            // feet
            feet.Clear(); var hip = new Vector2(B.x, B.y + 22);
            Wall wall = null; foreach (var w in WALLS) if (B.x > w.x1 - 20 && B.x < w.x2 + 20 && B.y > w.y1 - 40 && B.y < w.y2 + 20) { wall = w; break; }
            if (wall != null && NGrab() > 0 && !(wall.hasOver && B.y > wall.over0 && B.y < wall.over1 + 30))
            {
                    foreach (var h in HOLDS.Where(h => !h.broken && h.y > hip.y + 8 && Hyp(h.x - hip.x, h.y - hip.y) < 54).OrderBy(h => Mathf.Abs(h.x - hip.x)).Take(2)) feet.Add(new Vector2(h.x, h.y));
                // the ground under the wall is a foothold too: the first moves push off it
                if (feet.Count < 2) foreach (var p in PL) if (hip.x >= p.a && hip.x <= p.b && p.y > hip.y + 8 && p.y - hip.y < 54) { feet.Add(new Vector2(hip.x, p.y)); break; }
            }
            // arm: only two hands can pull. One hand = the body slowly sags.
            if (NGrab() == 2)
            {
                float amin = feet.Count > 0 ? 8 : ARM_MIN;
                if (held.u && lockT == null) arm = Mathf.Max(amin, arm - pullSpeed * dt); else if (arm < amin) arm = Mathf.Min(amin, arm + pullSpeed * dt);
                if (held.d) arm = Mathf.Min(ARM_MAX, arm + pullSpeed * dt);
            }
            else if (NGrab() == 1) arm = Mathf.Min(ARM_MAX, Mathf.Max(arm, feet.Count > 0 ? 8 : ARM_MIN) + (lockT != null ? 0 : feet.Count > 0 ? 8 : 20) * dt);
            else arm = Mathf.Min(ARM_MAX, arm + 200 * dt);
            // forces
            bool planted = feet.Count > 0; float gs = 1, damp = .3f;
            if (both)
            {
                if (planted) { gs = .35f; damp = 5; }
                float pump = planted ? 160 : (OnRopeKind() == GK.Rope ? swingPump : 620);
                // added for Unity: a rope cannot be pumped over the top. The push fades as the rope nears level,
                // and past that the swing is braked, so the climber never goes round the anchor.
                if (!planted && OnRopeKind() == GK.Rope)
                {
                    var hg = HL.g != null && HL.g.kind == GK.Rope ? HL.g : HR.g; var Rr = ROPES[hg.ri];
                    float th = Mathf.Abs(Mathf.Atan2(B.x - Rr.ax, B.y - 20 - Rr.ay));
                    pump *= Mathf.Clamp01((SWING_MAX - th) / .35f);
                }
                if (held.l) v.x -= pump * dt; if (held.r) v.x += pump * dt;
            }
            if (!planted && OnRopeKind() == GK.Rope)
            {
                var hg = HL.g != null && HL.g.kind == GK.Rope ? HL.g : HR.g; var Rr = ROPES[hg.ri];
                float th = Mathf.Abs(Mathf.Atan2(B.x - Rr.ax, B.y - 20 - Rr.ay));
                if (th > SWING_MAX && (v.y < 0 || (B.x - Rr.ax) * v.x > 0)) damp = 7;
            }
            else if (planted) { gs = .35f; damp = 5; }
            if (hook) damp = Mathf.Max(damp, 3);
            if (OnRopeKind() == GK.Trav && gust > 0) v.x += gustDir * (hook ? 140 : 520) * dt;
            if (WallGust && n > 0) v.x += gustDir * (n == 2 ? 160 : 640) * wallSpec.wind * dt;   // a gust on the wall: one hand swings wide, two hands hold
            if (HeldRope(0)) v.x += WindF() * (lockT != null ? .7f : 1) * dt; // wind pushes the hanging climber
            v.y += GRAV * gs * dt; v.x *= Mathf.Max(0, 1 - damp * dt); v.y *= Mathf.Max(0, 1 - damp * .6f * dt);
            float prevY = B.y, px0 = B.x;
            B += v * dt;
            // leg lock on a rope: feet hold the body at radius lock.r; ↑ with both hands = stand up
            if (lockT != null)
            {
                var R = ROPES[lockT.ri]; if (both && held.u) lockT.r = Mathf.Max(lockT.r0 - 26, lockT.r - 70 * dt);
                float dx = B.x - R.ax, dy = B.y - R.ay, l = Hyp(dx, dy);
                if (l > lockT.r) { float nx = dx / l, ny = dy / l; B.x -= nx * (l - lockT.r); B.y -= ny * (l - lockT.r); float vr = v.x * nx + v.y * ny; if (vr > 0) { v.x -= nx * vr; v.y -= ny * vr; } }
            }
            // arm constraints
            for (int it = 0; it < 3; it++)
                foreach (bool left in Sides)
                {
                    var h = Hd(left); if (h.g == null) continue; var sh = Shoulder(left);
                    if (h.g.kind == GK.Rope)
                    {
                        var R = ROPES[h.g.ri]; float sx = sh.x - R.ax, sy = sh.y - R.ay, l = Hyp(sx, sy), lim = h.g.r + arm;
                        if (l > lim) { float nx = sx / l, ny = sy / l; B.x -= nx * (l - lim); B.y -= ny * (l - lim); float vr = v.x * nx + v.y * ny; if (vr > 0) { v.x -= nx * vr; v.y -= ny * vr; } }
                        continue;
                    }
                    var p = GPos(h.g); float dx = sh.x - p.x, dy = sh.y - p.y, ll = Hyp(dx, dy);
                    if (ll > arm) { float nx = dx / ll, ny = dy / ll, c = ll - arm; B.x -= nx * c; B.y -= ny * c; float vr = v.x * nx + v.y * ny; if (vr > 0) { v.x -= nx * vr; v.y -= ny * vr; } }
                }
            // velocity = what the constraints actually allowed (stops hidden speed building up while hanging)
            if (NGrab() > 0 || lockT != null) { v.x = (B.x - px0) / dt; v.y = (B.y - prevY) / dt; }
            // cliff faces (hitting one fast shakes the grip)
            foreach (var f in FACES)
            {
                if (B.y - 10 > f.y1 && B.y < f.y2)
                {
                    float hit = 0;
                    if (f.solidLeft && B.x < f.x + 14 && B.x > f.x - 40) { B.x = f.x + 14; if (v.x < 0) { hit = -v.x; v.x = hit > 260 ? hit * .3f : 0; } }
                    if (!f.solidLeft && B.x > f.x - 14 && B.x < f.x + 40) { B.x = f.x - 14; if (v.x > 0) { hit = v.x; v.x = hit > 260 ? -hit * .3f : 0; } }
                    if (hit > 260 && NGrab() > 0) { foreach (bool sd in Sides) if (Hd(sd).g != null) Hd(sd).grip -= Mathf.Min(30, hit * .05f); PopUp(B.x, B.y - 60, "쿵! 절벽에 부딪힘", true); }
                }
            }
            if (classic && NGrab() == 0 && B.x > 2046 && B.x < 2090 && B.y < 330 && B.y > 90) { B.x = 2046; v.x = Mathf.Min(0, v.x); }
            // the shelf is solid from below: no jumping up through it, the way on is over its edge
            if (ledgePl >= 0)
            {
                var lp = PL[ledgePl]; float under = lp.y + 48;
                if (prevY >= under && B.y < under && B.x > lp.a - 14 && B.x < lp.b + 14) { B.y = under; if (v.y < 0) v.y = 0; }
            }
            // ground
            grounded = false;
            for (int i = 0; i < PL.Length; i++)
            {
                var p = PL[i];
                if (B.x >= p.a - 14 && B.x <= p.b + 14 && B.y + 44 >= p.y && prevY + 44 <= p.y + 6 && v.y >= 0) { B.y = p.y - 44; v.y = 0; v.x *= .5f; grounded = true; pl = i; }
            }
            if (grounded && NGrab() == 0) { Land(); return; }
            if (grounded && pl > 0 && TopOnly(HL.g) && TopOnly(HR.g)) { Mantle(pl, B.x); return; }
            // grip stamina
            float spd = v.magnitude, bend = Mathf.Min(1, (ARM_MAX - arm) / (ARM_MAX - ARM_MIN));
            foreach (bool left in Sides)
            {
                var h = Hd(left);
                if (h.g == null) { h.grip = Mathf.Min(100, h.grip + 14 * dt); continue; }
                float load = (n == 2 ? .5f : 1) * (planted ? .35f : lockT != null ? .15f : hook ? .3f : 1) * (grounded ? .2f : 1) * (1 + spd / 700);
                float rate = h.g.q * (1.2f + load * 7 + bend * (planted ? 1.5f : 4));
                if (h.g.kind == GK.Hold && h.g.h.t == HT.Rest && n == 2 && (planted || grounded)) rate = -16;
                if (h.g.kind == GK.Trav && rate > 0) rate *= travGripScale;
                if (lockT != null && !held.u) rate = Mathf.Min(rate, -4);
                if (WallGust && n == 1 && rate > 0) rate *= 1 + 1.2f * wallSpec.wind;   // hanging by one hand in a gust tires fast
                h.grip = Mathf.Min(100, h.grip - rate * dt);
                if (h.grip <= 0) { h.grip = 0; Release(left, "손 풀림!", 1); }
            }
            // mantle
            if (held.u && both && arm <= 36)
                foreach (bool left in Sides)
                {
                    var g = Hd(left).g; if (g == null) continue; var p = GPos(g);
                    if (g.kind == GK.Rope && g.ri == 0 && g.r < 45) { Mantle(2, 1030); return; }
                    int pi = System.Array.FindIndex(PL, q => Mathf.Abs(p.y - q.y) < 24 && p.x >= q.a - 30 && p.x <= q.b + 30 && B.y > q.y - 70);
                    if (pi >= 0 && (g.kind == GK.Edge || (g.kind == GK.Hold && g.h.t == HT.Top))) { Mantle(pi, p.x); return; }
                }
            // death zones
            if (B.y > 1440 || (B.y > 1250 && B.x > 2230 && B.x < 2740)) { if (!Hurt(B.y > 1250 && B.x > 2230 ? "물에 빠졌어요" : "떨어졌어요")) Respawn(); }
        }
        static bool TopOnly(Grab g) => g == null || g.kind == GK.Edge || (g.kind == GK.Hold && g.h.t == HT.Top);

        void UpdRopes(float dt)
        {
            for (int ri = 0; ri < ROPES.Length; ri++)
            {
                var R = ROPES[ri]; if (R.parked) continue;
                if (s == S.Climb && HeldRope(ri)) { float th = Mathf.Atan2(B.x - R.ax, B.y - 20 - R.ay); R.om = (th - R.th) / dt; R.th = th; continue; }
                float acc = -(GRAV / R.Lc) * Mathf.Sin(R.th) - .6f * R.om; if (R.wind) acc += WindF() / 380; R.om += acc * dt; R.th += R.om * dt;
                if (R.face > 0) { float tx = R.ax + Mathf.Sin(R.th) * R.L; if (tx > R.face) { R.th = Mathf.Asin((R.face - R.ax) / R.L); R.om = -Mathf.Abs(R.om) * .3f; } }
            }
        }
        void Mantle(int pi, float px)
        {
            var p = PL[pi]; s = S.Ground; pl = pi; x = Mathf.Max(p.a, Mathf.Min(p.b, px + (classic && pi == 2 ? 30 : 0))); B = new Vector2(x, p.y - 44); v = Vector2.zero;
            HL.g = null; HR.g = null; lockT = null; hook = false; fallY = null; arm = ARM_MAX;
            PopUp(x, p.y - 90, "올라섰다!"); Arrive(pi);
        }
        void Land()
        {
            var p = PL[pl]; float h = fallY != null ? B.y - fallY.Value : 0; s = S.Ground; x = Mathf.Max(p.a, Mathf.Min(p.b, B.x)); B.y = p.y - 44; v = Vector2.zero; fallY = null; lockT = null; hook = false;
            if (h > 190) { if (Hurt("쿵! 높은 데서 떨어졌어요")) return; Respawn(); return; }
            // added for Unity: back on the swing's cliff, the rope is hooked back within reach
            // (in the browser test it stayed out over the gap and the only way on was to fall in)
            if (classic && pl == 2 && !HeldRope(1)) { ROPES[1].parked = true; ROPES[1].th = 0; ROPES[1].om = 0; }
            Arrive(pl);
        }
        void Arrive(int pi)
        {
            string n = classic ? PL[pi].n : pi == goalPl ? "P6" : ""; bool first = pi > cpPl; if (first) { cpPl = pi; cpX = x; }
            if (first && pi == ledgePl) { section = "중간 턱"; Say("중간 턱! 떨어져도 여기서 다시 시작해요", 2.6f); }
            string a = null, b = null;
            switch (n)
            {
                case "P1": a = "흔들리는 밧줄 앞"; b = "바람에 흔들려요: 밧줄이 다가올 때 잡기"; break;
                case "P2": a = "그네 앞"; b = "끝에서 ↗ 누르고 Z·X로 그네 밧줄 잡기. 양손으로 ←→ 흔들기"; break;
                case "P3": a = "하강 앞"; b = "오른쪽 끝에서 ↓ 하강"; break;
                case "P4": a = "계곡 바닥"; b = "오른쪽 줄에 매달려 건너기"; break;
                case "P5": a = "마지막 암벽 앞"; b = "중간에 발 디딜 곳 없는 오버행이 있어요"; break;
                case "P6": a = "정상"; b = "깃발까지 걸어가요"; break;
            }
            if (a != null && section != a) { section = a; Say(b, 2.4f); }
        }

        // ---------- rappel ----------
        /// <summary>How far the solid surface (wall or rock) sticks out at this height on the rappel face.</summary>
        public float RapSurface(float y) { foreach (var r in ROCKS) if (y > r.y - r.h && y < r.y + r.h) return r.p; return 0; }
        void UpdRappel(float dt)
        {
            var R = rap;
            if (R.stun > 0) R.stun -= dt;
            bool brake = held.c && R.burn <= 0;
            if (R.burn > 0) R.burn -= dt;
            if (R.stun <= 0)
            {
                if (brake) { R.v = Mathf.Max(40, R.v - 1500 * dt); R.heat += R.v * .7f * dt; }
                else if (R.out_ > 1) R.v = Mathf.Min(Mathf.Max(R.v, 260), R.v + 250 * dt);
                else R.v = Mathf.Min(560, R.v + 650 * dt);
            }
            if (!brake) R.heat = Mathf.Max(0, R.heat - 22 * dt);
            if (R.heat >= 100) { R.heat = 60; R.burn = 1.1f; PopUp(RAP_X + 60, R.y - 40, "앗 뜨거! 손이 미끄러져요", true); }
            // kick: hold ↑ longer = push off harder = fly further out (and come back harder)
            bool onWall = R.out_ <= 1 || R.onRock;
            if (onWall && held.u) R.charge = Mathf.Min(1, R.charge + dt);
            if (!held.u && R.charge > 0)
            {
                if (onWall) { R.vout = 90 + R.charge * 430; R.kick = R.charge; PopUp(RAP_X + 50, R.y - 50, R.charge > KICK_SLAM ? "너무 세다!" : R.charge > .45f ? "힘차게!" : "톡"); }
                R.charge = 0;
            }
            float prevOut = R.out_; R.vout -= 620 * dt; R.out_ = Mathf.Max(0, R.out_ + R.vout * dt); if (R.out_ == 0 && prevOut == 0) R.vout = Mathf.Max(0, R.vout);
            if (R.out_ == 0 && prevOut > 0)
            {
                if (R.vout < -(90 + KICK_SLAM * 430)) { R.v = Mathf.Min(R.v, 60); R.stun = .6f; PopUp(RAP_X + 40, R.y, "쾅!", true); R.vout = 0; if (Hurt("너무 세게 차서 벽에 쾅")) return; }
                R.vout = 0;
            }
            R.y += R.v * dt;
            foreach (var r in ROCKS)
                if (!r.hit && R.y + 30 > r.y - r.h && R.y + 30 < r.y + r.h && R.out_ < r.p + 4)
                { r.hit = true; R.v = 0; R.stun = .5f; R.vout = Mathf.Max(R.vout, 0); R.out_ = Mathf.Max(R.out_, r.p + 6); PopUp(RAP_X + 70, r.y, "쾅!", true); if (Hurt("바위에 부딪혔어요")) return; }
            // added for Unity: the rocks are solid. Beside one, the body cannot come back in past its face;
            // it bumps off (no damage) and can kick off it like off the wall.
            R.onRock = false;
            foreach (var r in ROCKS)
                if (R.y + 30 > r.y - r.h && R.y - 34 < r.y + r.h && R.out_ <= r.p + 6)
                {
                    if (R.out_ < r.p + 6) { if (R.vout < -160) { R.vout = -R.vout * .25f; PopUp(RAP_X + 70, R.y, "퉁"); } else R.vout = Mathf.Max(R.vout, 0); R.out_ = r.p + 6; }
                    R.onRock = R.vout <= 0;
                }
            B.x = RAP_X + R.out_ + 24; B.y = R.y;
            if (R.y + 44 >= RAP_Y2)
            {
                bool fast = R.v > 270; foreach (var r in ROCKS) r.hit = false; s = S.Ground; pl = 4; x = 2110; B = new Vector2(2110, 1106); rap = null;
                if (fast && Hurt("너무 빨리 내려와 쿵!")) return; Arrive(4);
            }
        }

        // ---------- main update (one fixed step; call with dt <= 1/120) ----------
        public void Step(float dt, ClimbKeys keys)
        {
            held = keys; edges.Clear();
            if (keys.z && !prev.z) edges.Add('z'); if (keys.x && !prev.x) edges.Add('x'); if (keys.c && !prev.c) edges.Add('c');
            if (keys.d && !prev.d) edges.Add('d'); if (keys.u && !prev.u) edges.Add('u');
            prev = keys;
            if (done) return;
            t += dt; UpdRopes(dt); if (msgT > 0) msgT -= dt;
            for (int i = pops.Count - 1; i >= 0; i--) { var p = pops[i]; p.t -= dt * .8f; p.y -= dt * 30; if (p.t <= 0) pops.RemoveAt(i); else pops[i] = p; }
            // wind schedule
            gustT -= dt; if (gust > 0) gust -= dt; else if (gustT <= 0 && !(warn > 0)) { warn = 1; gustDir = Rnd() < .5 ? -1 : 1; }
            if (warn > 0) { warn -= dt; if (warn <= 0) { gust = 1.6f; gustT = (classic ? 3 : 6) + (float)Rnd() * (classic ? 2 : 3); } }
            if (s == S.Ground)
            {
                var p = PL[pl]; int mx = (held.r ? 1 : 0) - (held.l ? 1 : 0); if (mx != 0) face = mx;
                x = Mathf.Max(p.a, Mathf.Min(p.b, x + mx * 230 * dt)); walk = mx != 0 ? walk + dt : 0; B = new Vector2(x, p.y - 44); grounded = true;
                foreach (bool left in Sides) { var h = Hd(left); h.grip = Mathf.Min(100, h.grip + 20 * dt); h.tgt = TargetFor(left, out var at); h.x = at.x; h.y = at.y; }
                foreach (char e in edges.ToArray())
                {
                    if (e == 'z' || e == 'x')
                    {
                        bool left = e == 'z'; var tg = Hd(left).tgt;
                        if (tg != null)
                        {
                            s = S.Climb; v = Vector2.zero; arm = ARM_MAX; SetOff(true); SetOff(false); GrabNow(left, tg);
                            edges.Clear(); edges.Add(e); UpdClimb(dt);
                            if (section == "출발" || section == "마지막 암벽 앞") Say(pl == 0 ? "양손으로 ↑ 당기고 → 한 손 떼고 방향키로 손을 홀드에 맞춰 다시 누르기" : "오버행: 양손으로 ←→ 흔들고 C 점프!", 3);
                            return;
                        }
                    }
                    if (e == 'd' && classic && p.n == "P3" && x >= 2035 && s == S.Ground)
                    {
                        s = S.Rappel; rap = new Rappel { y = RAP_Y1 + 20 }; section = "밧줄 하강";
                        Say("C 브레이크 · ↑ 누른 시간만큼 세게 벽 차기 (너무 세면 쾅!)", 2.6f);
                    }
                    if (e == 'c' && s == S.Ground) { s = S.Climb; v = new Vector2(0, -460); fallY = B.y; B.y -= 2; SetOff(true); SetOff(false); }
                }
                if ((classic ? p.n == "P6" && x >= 3150 : pl == goalPl && x >= goalX) && !done && s == S.Ground) { done = true; Say("정상 도착!", 99); }
            }
            else if (s == S.Climb) UpdClimb(dt);
            else if (s == S.Rappel) UpdRappel(dt);
        }
    }
}
