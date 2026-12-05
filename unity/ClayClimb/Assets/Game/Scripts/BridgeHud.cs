using UnityEngine;

namespace ClayClimb
{
    /// <summary>Gray-box HUD (IMGUI): hearts, balance bar, hand grip, wind warning, messages.</summary>
    public class BridgeHud : MonoBehaviour
    {
        public Climber climber;
        public WindGusts wind;
        public bool showHearts = true; // off when the Canvas hearts are used
        GUIStyle big, small;
        Texture2D white;

        void OnGUI()
        {
            if (climber == null) return;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                big.normal.textColor = Color.white;
                small = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                small.normal.textColor = Color.white;
                white = Texture2D.whiteTexture;
            }
            float W = Screen.width, H = Screen.height;

            // hearts
            if (showHearts) GUI.Label(new Rect(20, 16, 400, 36), new string('♥', Mathf.Max(0, climber.hearts)) + new string('♡', Mathf.Max(0, 5 - climber.hearts)), big);

            // balance bar
            float bw = 420, bx = (W - bw) / 2, by = H - 70;
            Bar(new Rect(bx, by, bw, 18), new Color(0, 0, 0, .5f));
            float a = Mathf.Abs(climber.balance);
            Color c = a > Climber.BigWobbleAt ? new Color(1f, .3f, .25f) : a > Climber.WobbleAt ? new Color(1f, .75f, .2f) : new Color(.4f, .9f, .5f);
            float mid = bx + bw / 2;
            float len = climber.balance * bw / 2;
            Bar(new Rect(len >= 0 ? mid : mid + len, by, Mathf.Abs(len), 18), c);
            Bar(new Rect(mid - 1, by - 4, 2, 26), Color.white);
            GUI.Label(new Rect(bx, by - 28, bw, 26), "균형", small);

            // grip
            Grip(new Rect(bx - 150, by - 4, 120, 26), "Z 왼손", climber.gripL, climber.HoldL);
            Grip(new Rect(bx + bw + 30, by - 4, 120, 26), "X 오른손", climber.gripR, climber.HoldR);

            // wind
            if (wind != null && wind.Warning)
                GUI.Label(new Rect(0, 70, W, 40), wind.Dir > 0 ? "바람이 와요!  ←←←  (Z/X 난간 잡기, ↓ 웅크리기)" : "바람이 와요!  →→→  (Z/X 난간 잡기, ↓ 웅크리기)", big);
            else if (wind != null && Mathf.Abs(wind.Force) > 0.5f)
                GUI.Label(new Rect(0, 70, W, 40), "휘이잉~", big);

            if (climber.messageT > 0 || climber.finished)
                GUI.Label(new Rect(0, H * 0.3f, W, 50), climber.message, big);

            GUI.Label(new Rect(20, H - 34, W - 40, 30), "← → 걷기   ↓ 웅크리기   ↑ 앞 널빤지 톡톡 / 매달렸을 때 올라가기   Z X 난간 잡기   C 점프   R 처음부터", small);
        }

        void Bar(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }

        void Grip(Rect r, string label, float v, bool held)
        {
            Bar(new Rect(r.x, r.y + 20, r.width, 8), new Color(0, 0, 0, .5f));
            Bar(new Rect(r.x, r.y + 20, r.width * v, 8), v < .3f ? new Color(1f, .3f, .25f) : new Color(.5f, .8f, 1f));
            var s = new GUIStyle(small) { fontSize = 15 };
            s.normal.textColor = held ? new Color(1f, .9f, .4f) : Color.white;
            GUI.Label(new Rect(r.x, r.y - 2, r.width, 22), label + (held ? " 잡음" : ""), s);
        }
    }
}
