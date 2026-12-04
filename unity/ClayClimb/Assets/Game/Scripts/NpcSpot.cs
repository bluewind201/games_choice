using UnityEngine;

namespace ClayClimb
{
    /// <summary>
    /// A place on the mountain where someone waits: at the top of a wall an NPC stands by a bench and a pile of stones,
    /// turns to the hero when they come near, and says what comes next (the race on the next wall).
    /// Posed by the course it belongs to, so stills and recordings show it too.
    /// </summary>
    public class NpcSpot : MonoBehaviour
    {
        public ClimbCourse course;
        public Transform model; public CharacterParts parts;
        public string npcName = "순자 할머니";
        [TextArea] public string line = "잘 올라왔구나! 다음 벽은 나랑 누가 빠른지 겨뤄 보자꾸나.";
        [Tooltip("이 거리 안에 들어오면 말을 건다 (m)")] public float talkRange = 2.4f;
        public Transform bubble; public TextMesh bubbleText;
        float t, yaw = 215f; Vector3 home; bool homeSet;

        /// <summary>Where the hero stands, taken from the climb itself so it is right before the body is posed.</summary>
        Vector3 HeroAt => ClimbCourse.W(course.Sim.B.x, course.Sim.B.y, 0f);
        public bool Near => course != null && course.Sim.s == ClimbSim.S.Ground && course.Sim.pl == course.Sim.goalPl && Mathf.Abs(HeroAt.x - Home.x) < talkRange;
        Vector3 Home { get { if (!homeSet) { home = transform.position; homeSet = true; } return home; } }

        public void Pose(float dt)
        {
            if (model == null) return;
            t += dt;
            var mo = parts != null ? parts.Get("stand") : null;
            if (mo != null && mo.clip != null) mo.clip.SampleAnimation(model.gameObject, Mathf.Repeat(mo.start + t * mo.speed, mo.clip.length));
            // looks out over the valley until the hero comes up, then turns to them
            float want = 215f;
            if (Near) { float dx = HeroAt.x - Home.x; want = Mathf.Atan2(dx, -0.9f) * Mathf.Rad2Deg; }
            yaw = dt <= 0f ? want : Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-6f * dt));
            model.position = Home; model.rotation = Quaternion.Euler(0, yaw, 0);
            if (bubble != null)
            {
                bool show = Near;
                bubble.gameObject.SetActive(show);
                if (show && bubbleText != null) bubbleText.text = npcName + "\n" + Wrap(line, 16);
            }
        }
        static string Wrap(string s, int width)
        {
            var sb = new System.Text.StringBuilder(); int n = 0;
            foreach (var w in s.Split(' ')) { if (n > 0 && n + w.Length > width) { sb.Append('\n'); n = 0; } else if (n > 0) { sb.Append(' '); n++; } sb.Append(w); n += w.Length; }
            return sb.ToString();
        }
    }
}
