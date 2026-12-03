using UnityEngine;
using UnityEngine.InputSystem;

namespace ClayClimb
{
    public struct ClimbInput
    {
        public float move;      // -1..1 (← →)
        public bool up, upDown; // ↑ held / pressed this frame
        public bool down;       // ↓ held (crouch)
        public bool left, right;// Z / X held (left / right hand on the rail)
        public bool jumpDown;   // C pressed this frame
    }

    /// <summary>
    /// Player on the rope bridge. Controls (decided 2026-12-03):
    /// ← → walk, ↓ crouch, ↑ tap the plank ahead (or climb back up while hanging),
    /// Z / X hold left / right rail, C jump.
    /// All gameplay runs in Step() so the auto test can drive it without a keyboard.
    /// </summary>
    public class Climber : MonoBehaviour
    {
        public enum State { Walk, Air, Hang, Falling }

        public RopeBridge bridge;
        public Transform body, handL, handR;
        [Header("Clay model (Meshy hero). When set, the placeholder body is hidden.")]
        public Animator anim;
        // for bridges that join two ground levels (diorama): ground is flat before/after the bridge
        public bool flatEnds; public float startY, endY;
        public float minX = -6f, maxX = 99999f;
        public Transform model;
        public Transform armL, foreArmL, handBoneL, armR, foreArmR, handBoneR;
        string animState = "";
        [Header("Parts: body + motions + equipment. The current game action picks the motion.")]
        public CharacterParts parts;
        public string action = "stand";
        public float actionT;   // seconds into the current action's clip
        public WindGusts wind;

        [Header("Tuning")]
        public float walkSpeed = 2.2f;
        public float jumpSpeed = 4.4f;
        public float jumpForward = 3.0f;
        public float gravity = 13f;

        [Header("Live state (read by HUD)")]
        public State state = State.Walk;
        public float x = -2f;          // along the bridge (bridge-local X)
        public float y;                // height (only used in the air)
        public float vx, vy;
        public float balance;          // -1..1, |1| = falls over
        public float gripL = 1f, gripR = 1f;
        public int hearts = 5;
        public int face = 1;
        public bool crouch;
        public float climbUpT;
        public float rottenT;          // time standing on a rotten plank
        public float checkpoint = -2f;
        public string message = "";
        public float messageT;
        public bool finished;
        public float playTime;
        public int falls;

        public bool HoldL { get; private set; }
        public bool HoldR { get; private set; }
        int Hands => (HoldL ? 1 : 0) + (HoldR ? 1 : 0);

        public bool useKeyboard = true;
        ClimbInput lastInput;

        public const float WobbleAt = 0.4f, BigWobbleAt = 0.65f;

        public void Say(string m, float t = 2f) { message = m; messageT = t; }

        void Update()
        {
            if (!useKeyboard) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Step(dt, ReadKeyboard());
            ApplyVisual();
        }

        public static ClimbInput ReadKeyboard()
        {
            var k = Keyboard.current;
            var i = new ClimbInput();
            if (k == null) return i;
            i.move = (k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0);
            i.up = k.upArrowKey.isPressed;
            i.upDown = k.upArrowKey.wasPressedThisFrame;
            i.down = k.downArrowKey.isPressed;
            i.left = k.zKey.isPressed;
            i.right = k.xKey.isPressed;
            i.jumpDown = k.cKey.wasPressedThisFrame;
            return i;
        }

        public void Step(float dt, ClimbInput inp)
        {
            if (finished) { bridge.Step(dt, 0); TickAction(dt); return; }
            playTime += dt;
            if (messageT > 0) messageT -= dt;
            lastInput = inp;

            float windForce = wind != null ? wind.Force : 0f;
            bridge.Step(dt, windForce * 0.6f);

            bool nearRail = bridge.OnBridge(x) && state != State.Falling;
            HoldL = inp.left && nearRail && gripL > 0f;
            HoldR = inp.right && nearRail && gripR > 0f;

            switch (state)
            {
                case State.Walk: StepWalk(dt, inp, windForce); break;
                case State.Air: StepAir(dt); break;
                case State.Hang: StepHang(dt, inp); break;
                case State.Falling: StepFalling(dt); break;
            }

            bridge.loadX = x;
            bridge.loadAmount = (state == State.Walk || state == State.Hang) && bridge.OnBridge(x) ? 1f : 0f;

            if (x > bridge.length + 2f && !finished)
            {
                finished = true;
                Say($"건넜어요! {playTime:0}초, 떨어진 횟수 {falls}", 99f);
            }
            if (x > bridge.length * 0.5f && checkpoint < bridge.length * 0.5f && state == State.Walk && bridge.StateAt(x) == RopeBridge.PlankState.Ok)
            {
                checkpoint = x;
                Say("중간 지점! 여기서부터 다시 시작해요", 1.6f);
            }
            TickAction(dt);
        }

        /// <summary>Which motion fits what the climber is doing right now.</summary>
        public string PickAction()
        {
            if (finished) return "cheer";
            switch (state)
            {
                case State.Falling: return "fall";
                case State.Air: return "jump";
                case State.Hang: return climbUpT > 0.05f ? "climb_up" : "hang";
            }
            bool moving = Mathf.Abs(lastInput.move) > 0.01f;
            bool freeHands = bridge.OnBridge(x) && !HoldL && !HoldR;
            if (crouch) return moving ? "crouch_walk" : "crouch";
            if (moving) return freeHands ? "balance_walk" : "walk";
            return freeHands && Mathf.Abs(balance) > 0.35f ? "wobble" : "stand"; // otherwise stand still
        }

        /// <summary>How fast the current motion plays (walks follow the walking speed).</summary>
        public float ActionRate()
        {
            if (action == "walk" || action == "balance_walk" || action == "crouch_walk")
                return Mathf.Lerp(0.6f, 1.1f, Mathf.Abs(lastInput.move));
            return 1f;
        }

        void TickAction(float dt)
        {
            string want = PickAction();
            if (parts != null && !parts.Has(want)) want = want.Contains("walk") ? "walk" : "stand";
            var m = parts != null ? parts.Get(want) : null;
            if (want != action) { action = want; actionT = m != null ? m.start : 0f; }
            else actionT += dt * ActionRate() * (m != null ? m.speed : 1f);
        }

        void StepWalk(float dt, ClimbInput inp, float windForce)
        {
            crouch = inp.down;
            float a = Mathf.Abs(balance);

            // --- jump ---
            if (inp.jumpDown)
            {
                if (a > BigWobbleAt) Say("크게 휘청여서 뛸 수 없어요!", 1f);
                else
                {
                    state = State.Air;
                    y = GroundY(x);
                    vy = jumpSpeed;
                    vx = face * jumpForward;
                    rottenT = 0f;
                    return;
                }
            }

            // --- movement ---
            float speed = walkSpeed;
            if (crouch) speed *= 0.4f;
            if (a > WobbleAt) speed *= 0.5f;
            if (Hands > 0) speed *= 0.75f;
            if (Mathf.Abs(inp.move) > 0.01f) face = inp.move > 0 ? 1 : -1;
            float dx = inp.move * speed * dt;
            x += dx;
            x = Mathf.Clamp(x, minX, maxX);

            // --- balance ---
            float shield = 1f;
            if (crouch) shield *= 0.7f;
            shield *= Hands == 2 ? 0.3f : Hands == 1 ? 0.6f : 1f;
            if (bridge.OnBridge(x))
            {
                balance += windForce * 0.12f * shield * dt;
                balance += bridge.swayVel * 0.25f * dt;
                // walking while already tilted makes it worse
                if (a > WobbleAt && Mathf.Abs(inp.move) > 0.01f)
                    balance += Mathf.Sign(balance) * 0.35f * dt;
                // small push on the bridge with every step
                bridge.Push(Mathf.Sin(playTime * 9f) * Mathf.Abs(inp.move) * 0.4f * dt);
            }
            float recover = crouch ? 0.4f : 0.3f;
            if (Mathf.Abs(inp.move) < 0.01f) recover += 0.15f;
            balance = Mathf.MoveTowards(balance, 0f, recover * dt);

            // grip drains while you lean on a rail, recovers slowly otherwise
            StepGrip(dt, a > WobbleAt ? 0.18f + 0.3f * a : -0.12f);

            // --- tap the plank ahead ---
            if (inp.upDown && bridge.OnBridge(x + face * 0.5f))
            {
                int i = bridge.PlankIndexAt(x + face * bridge.spacing);
                bridge.Reveal(i);
                var s = bridge.states[Mathf.Clamp(i, 0, bridge.Count - 1)];
                Say(s == RopeBridge.PlankState.Rotten ? "톡톡… 퍽! 썩은 널빤지예요" : s == RopeBridge.PlankState.Ok ? "톡톡, 단단해요" : "앞이 비었어요", 1.2f);
            }

            // --- what is under the feet ---
            if (bridge.OnBridge(x))
            {
                var st = bridge.StateAt(x);
                if (st == RopeBridge.PlankState.Missing || st == RopeBridge.PlankState.Broken)
                {
                    LoseFooting("발밑이 비었어요!");
                    return;
                }
                if (st == RopeBridge.PlankState.Rotten)
                {
                    rottenT += dt * (crouch ? 0.6f : 1f);
                    if (rottenT > 0.7f)
                    {
                        bridge.Break(bridge.PlankIndexAt(x));
                        LoseFooting("우지끈! 널빤지가 부서졌어요");
                        return;
                    }
                }
                else rottenT = 0f;
            }
            else rottenT = 0f;

            // --- fell over ---
            if (Mathf.Abs(balance) >= 1f)
            {
                if (Hands > 0)
                {
                    // caught by one hand: hang, that hand loses a lot of grip
                    if (HoldL) gripL = Mathf.Max(0f, gripL - 0.45f); else gripR = Mathf.Max(0f, gripR - 0.45f);
                    state = State.Hang; climbUpT = 0; balance = 0;
                    Say("난간에 한 손으로 매달렸어요! Z와 X를 잡고 ↑로 올라가기", 2.2f);
                }
                else Fall("균형을 잃고 떨어졌어요");
            }
        }

        void LoseFooting(string why)
        {
            if (Hands > 0)
            {
                state = State.Hang; climbUpT = 0; balance = 0;
                Say(why + " 난간에 매달렸어요", 2f);
            }
            else Fall(why);
        }

        void StepAir(float dt)
        {
            vy -= gravity * dt;
            x += vx * dt;
            y += vy * dt;
            if (vy < 0f)
            {
                bool overBridge = bridge.OnBridge(x);
                float g = GroundY(x);
                if (y <= g)
                {
                    var st = overBridge ? bridge.StateAt(x) : RopeBridge.PlankState.Ok;
                    if (st == RopeBridge.PlankState.Ok)
                    {
                        state = State.Walk;
                        if (overBridge) { bridge.Kick(1.2f); balance += Random.Range(-0.25f, 0.25f); }
                    }
                    else if (st == RopeBridge.PlankState.Rotten)
                    {
                        bridge.Break(bridge.PlankIndexAt(x));
                        Fall("쿵! 썩은 널빤지에 뛰어내렸어요");
                    }
                    else if (y < g - 1.5f) Fall("빈칸으로 떨어졌어요");
                }
            }
        }

        void StepHang(float dt, ClimbInput inp)
        {
            crouch = false;
            StepGrip(dt, Hands == 2 ? 0.08f : 0.25f);
            if (Hands == 0) { Fall("손이 미끄러졌어요"); return; }

            // shuffle along the rail with both hands
            if (Hands == 2 && Mathf.Abs(inp.move) > 0.01f) x += inp.move * 0.6f * dt;

            if (Hands == 2 && inp.up)
            {
                climbUpT += dt;
                if (climbUpT > 0.9f)
                {
                    var st = bridge.StateAt(x);
                    if (st == RopeBridge.PlankState.Ok) { state = State.Walk; Say("다시 올라왔어요", 1f); }
                    else Say("여기는 디딜 곳이 없어요. 옆으로 옮겨 가기", 1.2f);
                    climbUpT = 0f;
                }
            }
            else climbUpT = Mathf.Max(0f, climbUpT - dt);
        }

        void StepGrip(float dt, float drainPerHeldHand)
        {
            if (HoldL) gripL = Mathf.Clamp01(gripL - drainPerHeldHand * dt); else gripL = Mathf.Clamp01(gripL + 0.2f * dt);
            if (HoldR) gripR = Mathf.Clamp01(gripR - drainPerHeldHand * dt); else gripR = Mathf.Clamp01(gripR + 0.2f * dt);
            if (drainPerHeldHand < 0)
            {
                // relaxed: held hands recover slowly
                if (HoldL) gripL = Mathf.Clamp01(gripL + 0.05f * dt);
                if (HoldR) gripR = Mathf.Clamp01(gripR + 0.05f * dt);
            }
        }

        float fallT;
        void Fall(string why)
        {
            state = State.Falling;
            vy = 0f;
            y = GroundY(x);
            fallT = 0f;
            falls++;
            hearts--;
            Say(why + "  ♥-1", 1.8f);
        }

        void StepFalling(float dt)
        {
            fallT += dt;
            vy -= gravity * dt;
            y += vy * dt;
            if (fallT > 1.3f)
            {
                if (hearts <= 0) { hearts = 5; checkpoint = -2f; Say("기운이 다 빠졌어요. 처음부터!", 2.2f); }
                Respawn();
            }
        }

        public void Respawn()
        {
            state = State.Walk;
            x = checkpoint;
            balance = 0; gripL = gripR = 1f; vy = vx = 0; rottenT = 0; crouch = false;
        }

        public float GroundY(float px)
        {
            if (bridge.OnBridge(px)) return bridge.DeckWorld(px).y;
            if (flatEnds) return px < 0 ? startY : endY;
            return bridge.transform.position.y;
        }

        /// <summary>World point on the ground line before/after the bridge.</summary>
        public Vector3 OffWorld(float px)
        {
            if (!flatEnds) return bridge.transform.TransformPoint(new Vector3(px, 0, 0));
            Vector3 h = bridge.transform.right; h.y = 0; h.Normalize();
            if (px < 0) { var p = bridge.transform.position + h * px; p.y = startY; return p; }
            var e = bridge.transform.TransformPoint(new Vector3(bridge.length, 0, 0)) + h * (px - bridge.length);
            e.y = endY; return e;
        }

        public Vector3 FeetWorld()
        {
            if (state == State.Air || state == State.Falling)
            {
                Vector3 d = bridge.OnBridge(x) ? bridge.DeckWorld(x) : OffWorld(x);
                d.y = y;
                return d;
            }
            // hanging from the rails: with a hang motion the hands sit about 1.3 m above the feet
            if (state == State.Hang) return bridge.DeckWorld(x) + Vector3.down * (parts != null && parts.Has("hang") ? 0.55f : 1.1f);
            return bridge.OnBridge(x) ? bridge.DeckWorld(x) : OffWorld(x);
        }

        public void ApplyVisual()
        {
            transform.position = FeetWorld();
            // lean sideways with balance (positive balance = toward +Z side)
            Vector3 hd = bridge.transform.right; hd.y = 0;
            float heading = -Mathf.Atan2(hd.z, hd.x) * Mathf.Rad2Deg; // bridge direction on the ground
            transform.rotation = Quaternion.Euler(0, heading, 0) * Quaternion.Euler(balance * 35f, face > 0 ? 0f : 180f, 0f);
            if (body != null)
            {
                float h = crouch ? 0.6f : 1f;
                body.localScale = new Vector3(0.55f, 0.85f * h, 0.55f);
                body.localPosition = new Vector3(0, 0.85f * h, 0);
            }
            if (model != null)
            {
                // squash like clay when crouching (only when there is no crouch motion)
                bool squash = crouch && (parts == null || !parts.Has("crouch"));
                model.localScale = squash ? new Vector3(1.08f, 0.78f, 1.08f) : Vector3.one;
                if (anim != null && Application.isPlaying)
                {
                    if (action != animState)
                    {
                        var m = parts != null ? parts.Get(action) : null;
                        anim.CrossFadeInFixedTime(action, 0.15f, 0, m != null ? m.start : 0f);
                        animState = action;
                    }
                    anim.speed = ActionRate();
                }
            }
            PlaceHand(handL, HoldL, 1);
            PlaceHand(handR, HoldR, -1);
        }

        void LateUpdate()
        {
            if (model != null) PoseArms();
        }

        /// <summary>After the animation: reach an arm to the rail while that hand holds it.</summary>
        public void PoseArms()
        {
            if (!bridge.OnBridge(x)) return;
            if (HoldL || state == State.Hang) Reach(armL, foreArmL, handBoneL, bridge.RailWorld(x, 1));
            if (HoldR || state == State.Hang) Reach(armR, foreArmR, handBoneR, bridge.RailWorld(x, -1));
        }

        static void Reach(Transform arm, Transform fore, Transform hand, Vector3 target)
        {
            if (arm == null || fore == null || hand == null) return;
            Aim(arm, fore.position, target);
            Aim(fore, hand.position, target);
        }

        static void Aim(Transform bone, Vector3 childPos, Vector3 target)
        {
            Vector3 cur = childPos - bone.position, want = target - bone.position;
            if (cur.sqrMagnitude < 1e-6f || want.sqrMagnitude < 1e-6f) return;
            bone.rotation = Quaternion.FromToRotation(cur, want) * bone.rotation;
        }

        void PlaceHand(Transform hand, bool holding, int side)
        {
            if (hand == null) return;
            hand.gameObject.SetActive(model == null);
            if (holding && bridge.OnBridge(x)) hand.position = bridge.RailWorld(x, side);
            else hand.position = transform.position + transform.rotation * new Vector3(0.15f, crouch ? 0.7f : 1.05f, side * 0.35f * face);
        }
    }
}
