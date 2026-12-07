using UnityEngine;
using UnityEngine.InputSystem;

namespace ClayClimb
{
    /// <summary>
    /// A place on the mountain where someone waits. When the hero comes near, the NPC turns to them and talks in a speech
    /// bubble; Enter (or Space) goes to the next line, and after the last line the way goes on to the next place.
    /// On a wall the course poses it (so stills and recordings show it); on the bridge it runs by itself.
    /// </summary>
    public class NpcSpot : MonoBehaviour
    {
        [Tooltip("암벽 장면: 이 코스의 주인공이 꼭대기에 서면 말을 건다")] public ClimbCourse course;
        [Tooltip("다리 장면: 이 주인공이 다리를 다 건너면 말을 건다")] public Climber climber;
        [Tooltip("샛길과 쉼터 장면: 이 장면의 주인공이 가까이 오면 말을 건다")] public TrailGame trail;
        public Transform model; public CharacterParts parts;
        public string npcName = "순자 할머니";
        [TextArea] public string[] lines = { "잘 올라왔구나!" };
        [Tooltip("이 거리 안에 들어오면 말을 건다 (m)")] public float talkRange = 2.4f;
        [Tooltip("마지막 말이 끝나면 다음 장소로 넘어간다")] public bool nextOnEnd = true;
        [Tooltip("쉼터: 말이 끝나면 하트가 가득 찬다")] public bool refill;
        public Transform bubble; public TextMesh bubbleText, nameText, hintText;
        [Tooltip("말을 걸기 전에 머리 위에 떠 있는 표시 (!)")] public Transform idleMark;
        public int line; public bool ended; public float endedFor;
        float autoT;
        float t, yaw = 215f; Vector3 home; bool homeSet;

        Vector3 Home { get { if (!homeSet) { home = transform.position; homeSet = true; } return home; } }
        /// <summary>Where the hero stands, taken from the climb itself so it is right before the body is posed.</summary>
        Vector3 HeroAt => ClimbCourse.W(course.Sim.B.x, course.Sim.B.y, 0f);
        public bool Near
        {
            get
            {
                if (climber != null) return climber.finished;
                if (trail != null) return trail.AtNpc;
                return course != null && course.Sim.s == ClimbSim.S.Ground && course.Sim.pl == course.Sim.goalPl && Mathf.Abs(HeroAt.x - Home.x) < talkRange;
            }
        }
        public bool Talking => Near && !ended;

        void Start()
        {   // what is said depends on the way so far: a proposal or the talk after the bet, a rematch, the summit's word about the outfit
            if (!Application.isPlaying) return;
            var h = Journey.Here; if (h == null) return;
            if (h.kind == "shelter" && trail != null) { lines = Journey.ShelterLines(h); refill = h.after; }
            else if (h.summit && course != null) lines = Journey.SummitLines(h);
        }
        void Update()
        {
            if (!Application.isPlaying) return;
            if (course == null) Pose(Time.deltaTime);
            if (climber != null && !climber.finished) Journey.time += Time.deltaTime;
            if (ended) endedFor += Time.deltaTime;
            var k = Keyboard.current; if (!Talking) { autoT = 0; return; }
            autoT += Time.deltaTime;
            if ((k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || (Journey.auto && autoT > 0.4f)) { autoT = 0; Advance(); }
        }
        /// <summary>The next line; after the last one the talk is over and the way goes on.</summary>
        public void Advance()
        {
            if (ended) return;
            line++;
            if (line < lines.Length) return;
            line = lines.Length - 1; ended = true;
            if (climber != null) Journey.hearts = Mathf.Max(1, climber.hearts);
            if (refill) { Journey.hearts = 0; if (trail != null) trail.hearts = 5; if (course != null) { course.Sim.hearts = 5; course.Sim.Say("쉼터에서 기운이 가득 찼어요!", 2.5f); } }
            if (nextOnEnd && Journey.HasNext) Journey.Next();
        }

        public void Pose(float dt)
        {
            t += dt;
            if (model != null)
            {
                var mo = parts != null ? parts.Get("stand") : null;
                if (mo != null && mo.clip != null) ClipPose.Sample(mo.clip, model.gameObject, Mathf.Repeat(mo.start + t * mo.speed, mo.clip.length));
                // talks with the hands while speaking, waves once the talk is over
                var say = parts != null ? parts.Get(Talking ? "talk" : Near && ended ? "wave" : "") : null;
                if (say != null && say.clip != null) ClipPose.Sample(say.clip, model.gameObject, Mathf.Repeat(say.start + t * say.speed, say.clip.length));
                // looks out over the valley until the hero comes up, then turns to them
                float want = 215f;
                if (Near && course != null) want = Mathf.Atan2(HeroAt.x - Home.x, -0.9f) * Mathf.Rad2Deg;
                if (Near && trail != null) want = Mathf.Atan2(trail.HeroPos.x - Home.x, -0.9f) * Mathf.Rad2Deg;
                yaw = dt <= 0f ? want : Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-6f * dt));
                model.position = Home; model.rotation = Quaternion.Euler(0, yaw, 0);
            }
            bool show = Talking;
            if (idleMark != null) idleMark.gameObject.SetActive(!show && !ended);
            if (bubble == null) return;
            bubble.gameObject.SetActive(show);
            if (!show) return;
            var cam = Camera.main; if (cam != null) bubble.rotation = cam.transform.rotation;
            if (nameText != null) nameText.text = npcName;
            if (bubbleText != null) bubbleText.text = Wrap(lines[Mathf.Clamp(line, 0, lines.Length - 1)], 15);
            if (hintText != null) hintText.text = line + 1 < lines.Length ? "Enter ▶" : nextOnEnd && (!Application.isPlaying || Journey.HasNext) ? "Enter ▶ 출발" : "Enter ▶";
        }
        static string Wrap(string s, int width)
        {
            var sb = new System.Text.StringBuilder(); int n = 0;
            foreach (var w in s.Split(' ')) { if (n > 0 && n + w.Length > width) { sb.Append('\n'); n = 0; } else if (n > 0) { sb.Append(' '); n++; } sb.Append(w); n += w.Length; }
            return sb.ToString();
        }
    }
}
