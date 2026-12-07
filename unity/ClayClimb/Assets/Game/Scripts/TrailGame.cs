using UnityEngine;
using UnityEngine.InputSystem;

namespace ClayClimb
{
    /// <summary>
    /// The short stretches between the rock walls: a stair race against someone, a log over a stream, stepping stones,
    /// and the side path that ends at a shelter. One component, one kind per scene; the builder lays the scene out and
    /// fills the fields. Hearts and the clock come from, and go back to, the Journey.
    /// </summary>
    public class TrailGame : MonoBehaviour
    {
        public enum Kind { Stairs, Log, Stones, Shelter }
        public Kind kind;
        [Tooltip("1 = 쉬움, 2 = 어려움")] public float difficulty = 1f;
        public string title = "", rivalName = "", intro = "";
        public Transform hero, rival, cam;
        public CharacterParts heroParts, rivalParts;
        public NpcSpot npc;
        [Tooltip("계단: 각 단의 윗면 / 돌 건너기: 출발 둑, 돌들, 도착 둑")] public Vector3[] steps;
        [Tooltip("돌 건너기: steps와 같은 순서의 돌 (둑은 null)")] public Rigidbody[] stones;
        [Tooltip("돌 건너기: 0 = 든든한 돌, 1 = 밟으면 가라앉는 돌, 2 = 좌우로 떠다니는 돌")] public int[] stoneKind;
        [Tooltip("통나무: 축을 따라 구르는 몸")] public Rigidbody log;
        public Vector3 logA, logB;
        [Tooltip("걸어 들어오는 곳과 나가는 곳")] public Vector3 startAt, endAt;
        [Tooltip("카메라가 주인공을 보는 자리 (주인공 기준)")] public Vector3 camOffset = new Vector3(-1.2f, 2.6f, -11f);
        public float camLook = 1.0f;

        public int hearts = 5;
        public bool done; public float doneFor;
        // common
        float t, walkX, msgT; string msg = "", hint = ""; bool init;
        // a bet: played once. Stairs: first to the top. Log and stones: across without falling in.
        bool bet, noFall, fell; string prize; float climbT;
        Vector3 heroPos; float heroYaw = 90f; string heroAct = "stand"; float heroClock;
        // stairs
        public int step, rivalStep; float hop, rivalHop, breath, pause, rivalProg, napT, lastKeyT; int lastKey; bool started, napping;
        // log
        public float prog, lean; float leanV, gustT, gust, fallT;
        // stones
        public int at; float jumpT = -1f, standT, splashT; Vector3 jumpFrom, jumpTo; bool jumpMiss; Vector3[] rest; float[] phase;

        public bool AtNpc => npc != null && Mathf.Abs(heroPos.x - npc.transform.position.x) < npc.talkRange && (kind == Kind.Shelter || done);
        public Vector3 HeroPos => heroPos;

        void Start() { Init(); }
        void Init()
        {
            if (init) return; init = true;
            Physics.simulationMode = SimulationMode.FixedUpdate;
            hearts = Journey.hearts > 0 ? Journey.hearts : 5;
            var here = Journey.Here; if (here != null) { bet = here.bet; noFall = here.noFall; prize = here.itemName; if (here.after) title = here.title; }
            heroPos = startAt; walkX = startAt.x;
            if (stones != null && steps != null)
            {
                rest = new Vector3[stones.Length]; phase = new float[stones.Length];
                for (int i = 0; i < stones.Length; i++) { if (stones[i] != null) rest[i] = stones[i].position; phase[i] = i * 1.7f; }
            }
            if (kind == Kind.Stairs && steps != null && steps.Length > 0) heroPos = steps[0];
            if (kind == Kind.Stones && steps != null && steps.Length > 0) heroPos = steps[0];
            if (kind == Kind.Log) heroPos = startAt;
            if (bet && noFall) intro = "내기: 한 번도 안 빠지고 건너면 승리!";
            hint = kind == Kind.Stairs ? "Z · X 번갈아 = 한 칸   C = 심호흡 (초록 구간)" : kind == Kind.Log ? "→ 건너기   ↑ ↓ 중심 잡기" : kind == Kind.Stones ? "Space = 다음 돌로 뛰기 (이끼 돌은 가라앉고, 흰 돌은 떠다녀요)" : "→ 걷기   Enter = 대화";
            if (intro.Length > 0) { Say(intro, 5f); return; }
            Say(kind == Kind.Stairs ? "Z · X 를 번갈아 눌러 한 칸씩! 숨이 차면 C" : kind == Kind.Log ? "→ 로 건너고 ↑ ↓ 로 중심을 잡으세요" : kind == Kind.Stones ? "Space 로 다음 돌로 뛰세요" : "→ 로 걸어가세요", 4f);
        }
        void Say(string s, float sec = 2.2f) { msg = s; msgT = sec; }

        void Update()
        {
            if (!Application.isPlaying) return;
            Init();
            float dt = Mathf.Min(Time.deltaTime, 0.05f); t += dt; msgT -= dt;
            Journey.time += dt;
            var k = Keyboard.current; bool auto = Journey.auto;
            bool Dn(Key key) => k != null && k[key].wasPressedThisFrame;
            bool Hold(Key key) => k != null && k[key].isPressed;
            if (done) { doneFor += dt; AfterDone(dt, Dn(Key.Enter) || Dn(Key.NumpadEnter) || Dn(Key.Space), Hold(Key.RightArrow) || Hold(Key.D) || auto); }
            else switch (kind)
            {
                case Kind.Stairs: Stairs(dt, Dn(Key.Z) || Dn(Key.J) || Dn(Key.LeftArrow), Dn(Key.X) || Dn(Key.K) || Dn(Key.RightArrow), Dn(Key.C) || Dn(Key.L) || Dn(Key.Space), auto); break;
                case Kind.Log: Log(dt, Hold(Key.RightArrow) || Hold(Key.D), (Hold(Key.UpArrow) || Hold(Key.W) ? 1 : 0) - (Hold(Key.DownArrow) || Hold(Key.S) ? 1 : 0), auto); break;
                case Kind.Stones: Stones(dt, Dn(Key.Space) || Dn(Key.RightArrow) || Dn(Key.Z), auto); break;
                case Kind.Shelter: Walk(dt, (Hold(Key.RightArrow) || Hold(Key.D) || auto ? 1 : 0) - (Hold(Key.LeftArrow) || Hold(Key.A) ? 1 : 0)); break;
            }
            Pose(dt);
        }

        // ---------------------------------------------------------------- after the game: walk on, talk, next place
        void Finish(string words, bool won = true)
        {
            done = true; doneFor = 0; Journey.hearts = hearts; walkX = heroPos.x;
            if (bet) { Journey.Result(won); if (won) words = prize != null ? "내기 승리! '" + prize + "' 획득!" : "내기 승리!"; }
            Say(words, 3.5f);
        }
        void AfterDone(float dt, bool enter, bool right)
        {
            if (kind == Kind.Shelter) return;
            if (kind == Kind.Stairs && step < steps.Length - 1)
            {   // the loser of a stair bet still has to walk up the rest
                hop = Mathf.Max(0, hop - dt * 6f); climbT += dt;
                if (climbT > 0.16f) { climbT = 0; step++; hop = 1f; }
                heroPos = steps[step] + Vector3.up * (Mathf.Sin(hop * Mathf.PI) * 0.12f); heroAct = Pick(heroParts, "stairs_up", "run"); heroYaw = 90f; doneFor = 0;
                return;
            }
            // walk off to the right, where the path goes on
            if (heroPos.x < endAt.x - 0.05f && (right || doneFor > 1.2f))
            {
                heroPos = Vector3.MoveTowards(heroPos, endAt, 2.2f * dt); heroAct = "walk"; heroYaw = 90f;
            }
            else if (heroPos.x >= endAt.x - 0.05f) heroAct = "stand";
            if (npc != null) return;                                   // the talk leads on
            if ((enter || (Journey.auto && doneFor > 1.0f)) && Journey.HasNext) Journey.Next();
        }
        /// <summary>True = out of hearts, and the last shelter is being loaded.</summary>
        bool LoseHeart(string why)
        {
            hearts--; fell = true; Say(why + "  하트 -1", 2.2f);
            if (hearts > 0) return false;
            Journey.hearts = 0;
            if (Journey.BackToShelter()) return true;
            hearts = 5; return false;
        }

        // ---------------------------------------------------------------- the side path to a shelter
        void Walk(float dt, int dir)
        {
            float stopX = npc != null ? npc.transform.position.x - 1.1f : endAt.x;
            if (npc != null && npc.Talking) dir = 0;
            float nx = Mathf.Clamp(heroPos.x + dir * 2.4f * dt, startAt.x, stopX);
            heroAct = Mathf.Abs(nx - heroPos.x) > 1e-4f ? "walk" : "stand"; if (dir != 0) heroYaw = dir > 0 ? 90f : -90f;
            heroPos = new Vector3(nx, Mathf.Lerp(startAt.y, endAt.y, Mathf.InverseLerp(startAt.x, endAt.x, nx)), startAt.z);
        }

        // ---------------------------------------------------------------- the stair race
        void Stairs(float dt, bool z, bool x, bool c, bool auto)
        {
            int top = steps.Length - 1;
            if (auto)
            {   // the test player: steady feet, breathes in the green
                z = x = c = false;
                if (breath > 62f && pause <= 0) c = true;
                else if (t - lastKeyT > 0.13f && pause <= 0) { if (lastKey == 1) x = true; else z = true; }
            }
            if (!started) { if (z || x) { started = true; Say("출발!", 1f); } else { heroAct = "stand"; return; } }
            hop = Mathf.Max(0, hop - dt * 6f);
            breath = Mathf.Max(0, breath - 5f * dt);
            if (pause > 0) { pause -= dt; heroAct = Pick(heroParts, "pant", "crouch"); }
            else
            {
                heroAct = hop > 0 ? Pick(heroParts, "stairs_up", "run") : "stand";
                int key = z ? 1 : x ? 2 : 0;
                if (key != 0)
                {
                    lastKeyT = t;
                    if (key == lastKey) { pause = 0.45f; Say("같은 발을 두 번! 번갈아 누르세요", 1.2f); }
                    else
                    {
                        lastKey = key; step = Mathf.Min(top, step + 1); hop = 1f; breath += 5.2f + 0.6f * difficulty;
                        if (breath >= 100f) { breath = 55f; pause = 1.7f; Say("헉헉... 숨이 찼어요! 초록 구간에서 C", 1.8f); }
                    }
                }
                if (c)
                {
                    if (breath >= 55f && breath <= 88f) { breath = 8f; pause = 0.25f; Say("후우~ 심호흡!", 0.9f); }
                    else { pause = 0.5f; Say("아직 숨 쉴 때가 아니에요", 0.9f); }
                }
            }
            // the rival: quick, proud, and sleepy when far ahead (the hare)
            rivalHop = Mathf.Max(0, rivalHop - dt * 6f);
            if (napping) { napT -= dt; if (napT <= 0 || rivalStep - step < 2) { napping = false; Say(rivalName + ": 어이쿠, 깜빡 졸았네!", 1.5f); } }
            else
            {
                rivalProg += (2.5f + 0.75f * difficulty) * dt * (1f + 0.12f * Mathf.Sin(t * 0.7f));
                if (rivalProg >= 1f) { rivalProg -= 1f; rivalStep = Mathf.Min(top, rivalStep + 1); rivalHop = 1f; }
                if (rivalStep - step >= 6 && rivalStep < top - 3) { napping = true; napT = 3.2f - 0.6f * difficulty; Say(rivalName + ": 한참 뒤에 있구먼. 잠깐 눈 좀 붙일까...", 2f); }
            }
            heroPos = steps[step] + Vector3.up * (Mathf.Sin(hop * Mathf.PI) * 0.12f); heroYaw = 90f;
            if (step >= top) Finish("이겼다! " + rivalName + ": 허허, 요즘 젊은 사람 대단하구먼!");
            else if (rivalStep >= top)
            {
                if (LoseHeart(rivalName + "에게 졌어요.")) return;
                if (bet) { Finish(rivalName + ": 으하하, 내가 이겼다! 내기는 내기야.  하트 -1", false); return; }
                step = 0; rivalStep = 0; rivalProg = 0; breath = 0; pause = 0; lastKey = 0; started = false; napping = false;
            }
        }

        // ---------------------------------------------------------------- the log over the stream
        void Log(float dt, bool walk, int leanIn, bool auto)
        {
            if (fallT > 0)
            {   // in the water: back to the bank
                fallT -= dt; heroAct = Pick(heroParts, "splash", "fall");
                heroPos += Vector3.down * (heroAct == "splash" ? 0.9f : 2.5f) * dt;
                if (fallT <= 0) { prog = -0.12f; lean = 0; leanV = 0; if (log != null) { log.angularVelocity = Vector3.zero; } }
                return;
            }
            Vector3 axis = (logB - logA).normalized;
            float roll = 0f;
            if (log != null) roll = Vector3.Dot(log.angularVelocity, axis);          // how fast the log turns under the feet
            if (auto) { walk = Mathf.Abs(lean) < 0.45f; float feel = lean + leanV * 0.35f; leanIn = feel > 0.06f ? 1 : feel < -0.06f ? -1 : 0; }
            bool onLog = prog > 0f && prog < 1f;
            if (walk) prog += (onLog ? 0.115f : 0.2f) * dt * (1f - 0.5f * Mathf.Abs(lean));
            if (onLog)
            {
                gustT -= dt; if (gustT <= 0) { gustT = 1.1f + Random.value * 1.4f; gust = (Random.value - 0.5f) * 1.6f * difficulty; }
                // an upside-down pendulum: a lean grows by itself, the log's turning pushes it, the keys pull it back
                float acc = lean * 1.5f * difficulty + roll * 0.5f + gust * 0.45f + (walk ? Mathf.Sin(t * 5.1f) * 0.4f * difficulty : 0f) - leanIn * 3.2f;
                leanV += acc * dt; leanV *= Mathf.Exp(-1.6f * dt); lean += leanV * dt;
                if (log != null) log.AddTorque(axis * (lean * 3f + leanV * 1.2f), ForceMode.Acceleration);    // the feet push the log round
                heroAct = Mathf.Abs(lean) > 0.55f ? "wobble" : walk ? "balance_walk" : "stand";
                if (Mathf.Abs(lean) > 1f) { fallT = 1.3f; LoseHeart("풍덩! 통나무에서 떨어졌어요."); return; }
            }
            else { lean = Mathf.MoveTowards(lean, 0, dt * 3f); leanV = 0; heroAct = walk ? "walk" : "stand"; }
            Vector3 a = logA, b = logB;
            if (prog <= 0f) heroPos = Vector3.Lerp(startAt, a, Mathf.InverseLerp(-0.12f, 0f, prog));
            else if (prog >= 1f) { heroPos = b; Finish(bet && fell ? "건너긴 했지만 물에 빠졌으니 내기는 졌어요..." : "통나무를 건넜어요!", !fell); }
            else heroPos = Vector3.Lerp(a, b, prog) + Vector3.forward * (-lean * 0.16f);
            heroYaw = 90f;
        }
        void FixedUpdate()
        {
            if (!Application.isPlaying || !init) return;
            if (stones == null || rest == null) return;
            for (int i = 0; i < stones.Length; i++)
            {
                var rb = stones[i]; if (rb == null) continue;
                int sk = stoneKind != null && i < stoneKind.Length ? stoneKind[i] : 0;
                Vector3 want = rest[i];
                if (sk == 2) want.x += Mathf.Sin(Time.time * (0.9f + 0.25f * difficulty) + phase[i]) * 0.55f;
                if (sk == 1 && at == i && jumpT < 0) want.y -= Mathf.Clamp01((standT - 0.5f) / 1.4f) * 0.9f;       // sinks under the feet
                want.y += Mathf.Sin(Time.time * 1.3f + phase[i]) * 0.025f;
                rb.AddForce((want - rb.position) * 60f - rb.linearVelocity * 9f, ForceMode.Acceleration);            // floats on a soft spring
                rb.AddTorque(-rb.angularVelocity * 3f + Vector3.Cross(rb.transform.up, Vector3.up) * 20f, ForceMode.Acceleration);
            }
        }

        // ---------------------------------------------------------------- stepping stones
        Vector3 Top(int i) => stones != null && i < stones.Length && stones[i] != null ? stones[i].position + (steps[i] - rest[i]) : steps[i];
        void Stones(float dt, bool jump, bool auto)
        {
            int last = steps.Length - 1;
            if (splashT > 0)
            {
                splashT -= dt; heroAct = Pick(heroParts, "splash", "fall"); heroPos += Vector3.down * (heroAct == "splash" ? 0.9f : 2.5f) * dt;
                if (splashT <= 0) { at = 0; heroPos = steps[0]; standT = 0; }
                return;
            }
            if (jumpT >= 0)
            {
                jumpT += dt / 0.42f; float u = Mathf.Clamp01(jumpT);
                heroPos = Vector3.Lerp(jumpFrom, jumpTo, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.55f); heroAct = Pick(heroParts, "hop", "jump");
                if (u >= 1f)
                {
                    jumpT = -1f;
                    if (jumpMiss) { splashT = 1.2f; LoseHeart("풍덩! 돌을 놓쳤어요."); return; }
                    at++; standT = 0;
                    if (stones[at] != null) stones[at].AddForce(Vector3.down * 2.6f, ForceMode.VelocityChange);         // the stone dips as the feet land
                    if (at >= last) Finish(bet && fell ? "건너긴 했지만 물에 빠졌으니 내기는 졌어요..." : "개울을 건넜어요!", !fell);
                }
                return;
            }
            standT += dt; heroAct = "stand"; heroYaw = 90f;
            heroPos = Top(at);
            int sk = stoneKind != null && at < stoneKind.Length ? stoneKind[at] : 0;
            if (sk == 1 && standT > 1.9f) { splashT = 1.2f; LoseHeart("돌이 가라앉았어요!"); return; }
            if (at < last)
            {
                Vector3 next = Top(at + 1); float reach = 1.55f, off = Mathf.Abs((next.x - heroPos.x) - reach);
                // the hop always covers the same distance: a drifting stone has to be under it
                bool good = off < 0.42f;
                if (auto) jump = good && standT > 0.25f;
                if (jump)
                {
                    jumpFrom = heroPos; jumpMiss = !good;
                    jumpTo = good ? next : new Vector3(heroPos.x + reach, next.y - 0.5f, heroPos.z);
                    jumpT = 0f; heroClock = 0f;
                }
            }
        }

        // ---------------------------------------------------------------- bodies and camera
        public void Pose(float dt)
        {
            heroClock += dt * (heroAct == "balance_walk" ? 0.6f : 1f);   // small careful steps on the log
            if (hero != null)
            {
                hero.position = heroPos;
                float roll = kind == Kind.Log && !done ? -lean * 22f : 0f;
                hero.rotation = Quaternion.Euler(roll, heroYaw, 0);
                Sample(hero, heroParts, heroAct, heroClock);
                Grounded(hero, heroParts, heroAct, ref heroFeet, ref heroSole);
            }
            if (rival != null && steps != null && kind == Kind.Stairs && steps.Length > 0)
            {
                int rs = Mathf.Clamp(rivalStep, 0, steps.Length - 1);
                rival.position = steps[rs] + new Vector3(0, Mathf.Sin(rivalHop * Mathf.PI) * 0.12f, 1.0f);
                rival.rotation = Quaternion.Euler(0, done && rivalStep < steps.Length - 1 ? 200f : napping ? 250f : 90f, 0);
                Sample(rival, rivalParts, napping ? Pick(rivalParts, "nap", "crouch") : done ? (rivalStep >= steps.Length - 1 ? "cheer" : Pick(rivalParts, "sad", "stand")) : rivalHop > 0 ? Pick(rivalParts, "stairs_up", "run") : "stand", heroClock);
            }
            if (cam != null)
            {
                Vector3 focus = heroPos; focus.z = startAt.z;
                Vector3 want = focus + camOffset;
                cam.position = dt <= 0f ? want : Vector3.Lerp(cam.position, want, 1f - Mathf.Exp(-4f * dt));
                cam.rotation = Quaternion.LookRotation(focus + Vector3.up * camLook - (focus + camOffset), Vector3.up);
            }
        }
        Transform[] heroFeet; float heroSole = float.NaN;
        /// <summary>Some motions carry the body higher than the standing one: keep the lower foot where it is when standing.</summary>
        static void Grounded(Transform body, CharacterParts parts, string act, ref Transform[] feet, ref float sole)
        {
            if (act == "jump" || act == "fall" || act == "down" || act == "splash" || act == "sit" || act == "nap" || act == "hop") return;
            if (feet == null)
            {
                var list = new System.Collections.Generic.List<Transform>();
                foreach (var tr in body.GetComponentsInChildren<Transform>()) if (tr.name.EndsWith("LeftFoot") || tr.name.EndsWith("RightFoot")) list.Add(tr);
                feet = list.ToArray();
            }
            if (feet.Length == 0) return;
            float Low(Transform[] f) { float m = float.MaxValue; foreach (var x in f) m = Mathf.Min(m, x.position.y); return m; }
            if (float.IsNaN(sole))
            {   // how high the foot bone sits above the ground when simply standing
                var st = parts != null ? parts.Get("stand") : null; if (st == null || st.clip == null) return;
                var keepPos = body.position; var keepRot = body.rotation;
                ClipPose.Sample(st.clip, body.gameObject, st.start); sole = Low(feet) - body.position.y;
                var mo = parts.Get(act) ?? st; if (mo.clip != null) ClipPose.Sample(mo.clip, body.gameObject, mo.start);
                body.position = keepPos; body.rotation = keepRot;
                return;
            }
            float off = Low(feet) - body.position.y - sole;
            if (Mathf.Abs(off) > 0.01f) body.position += Vector3.down * off;
        }
        /// <summary>A motion if this body has it, otherwise the older one that stood in for it.</summary>
        static string Pick(CharacterParts parts, string want, string orElse) => parts != null && parts.Has(want) ? want : orElse;
        static void Sample(Transform body, CharacterParts parts, string act, float clock)
        {
            if (parts == null) return;
            var st = parts.Get("stand");
            var mo = parts.Get(act) ?? st; if (mo == null || mo.clip == null) return;
            if (mo != st && st != null && st.clip != null) ClipPose.Sample(st.clip, body.gameObject, st.start);   // some motions move only part of the body
            float tt = mo.start + clock * mo.speed;
            ClipPose.Sample(mo.clip, body.gameObject, mo.loop || act == "stand" || act == "walk" || act == "run" || act == "balance_walk" ? Mathf.Repeat(tt, mo.clip.length) : Mathf.Min(tt, mo.clip.length - 0.01f));
        }
        /// <summary>For stills: put the game at a moment worth looking at.</summary>
        public void Preview(float u)
        {
            init = true; hearts = 5;
            if (stones != null && rest == null) { rest = new Vector3[stones.Length]; phase = new float[stones.Length]; for (int i = 0; i < stones.Length; i++) if (stones[i] != null) rest[i] = stones[i].position; }
            switch (kind)
            {
                case Kind.Stairs: step = Mathf.RoundToInt(u * (steps.Length - 1)); rivalStep = Mathf.Min(steps.Length - 1, step + 2); heroPos = steps[step]; heroAct = "run"; heroClock = 0.2f; breath = 64f; started = true; break;
                case Kind.Log: prog = u; lean = 0.3f; heroPos = Vector3.Lerp(logA, logB, u); heroAct = "balance_walk"; heroClock = 0.3f; break;
                case Kind.Stones: at = Mathf.RoundToInt(u * (steps.Length - 1)); heroPos = steps[at]; heroAct = "stand"; break;
                case Kind.Shelter: heroPos = npc != null ? npc.transform.position + Vector3.left * 1.2f : endAt; heroPos.y = endAt.y; heroPos.z = startAt.z; heroAct = "stand"; break;
            }
            Pose(0f); Pose(0f);
        }

        // ---------------------------------------------------------------- what the player reads
        GUIStyle big, small; Texture2D px;
        void OnGUI()
        {
            if (!Application.isPlaying) return;
            if (px == null) { px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply(); }
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; big.normal.textColor = new Color(0.25f, 0.16f, 0.1f);
                small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleLeft }; small.normal.textColor = new Color(0.25f, 0.16f, 0.1f);
            }
            float W = Screen.width, H = Screen.height;
            void Bar(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, px); GUI.color = o; }
            Bar(new Rect(16, 14, 470, 44), new Color(1f, 0.97f, 0.88f, 0.85f));
            string hs = ""; for (int i = 0; i < 5; i++) hs += i < hearts ? "♥" : "♡";
            GUI.Label(new Rect(28, 16, 460, 40), title + "   " + hs + "   " + Journey.Clock(Journey.time), small);
            GUI.Label(new Rect(28, 60, 900, 30), hint, small);
            if (msgT > 0 && msg.Length > 0) { Bar(new Rect(W / 2 - 380, H - 120, 760, 56), new Color(1f, 0.97f, 0.88f, 0.9f)); GUI.Label(new Rect(W / 2 - 380, H - 120, 760, 56), msg, big); }
            if (kind == Kind.Stairs && !done)
            {   // the breath gauge with its green stretch, and who is where
                Rect g = new Rect(W / 2 - 260, 100, 520, 26);
                Bar(g, new Color(0.3f, 0.2f, 0.15f, 0.6f));
                Bar(new Rect(g.x + g.width * 0.55f, g.y, g.width * 0.33f, g.height), new Color(0.45f, 0.75f, 0.3f, 0.9f));
                Bar(new Rect(g.x, g.y + 5, g.width * Mathf.Clamp01(breath / 100f), g.height - 10), new Color(0.95f, 0.45f, 0.2f, 0.95f));
                GUI.Label(new Rect(g.x, g.y + 28, 520, 30), $"숨   ·   나 {step}/{steps.Length - 1}   {rivalName} {rivalStep}/{steps.Length - 1}", small);
            }
            if (kind == Kind.Log && !done && prog > 0 && prog < 1)
            {
                Rect g = new Rect(W / 2 - 200, 100, 400, 22);
                Bar(g, new Color(0.3f, 0.2f, 0.15f, 0.6f)); Bar(new Rect(g.x + 140, g.y, 120, g.height), new Color(0.45f, 0.75f, 0.3f, 0.9f));
                Bar(new Rect(g.x + 200 + Mathf.Clamp(lean, -1, 1) * 195f - 5, g.y - 4, 10, g.height + 8), new Color(0.95f, 0.45f, 0.2f, 1f));
                GUI.Label(new Rect(g.x, g.y + 24, 400, 30), "↑ 안쪽으로   ↓ 바깥쪽으로", small);
            }
            if (done && npc == null && kind != Kind.Shelter && Journey.HasNext) GUI.Label(new Rect(W / 2 - 300, H - 60, 600, 40), "Enter 다음 길로", big);
        }
    }
}
