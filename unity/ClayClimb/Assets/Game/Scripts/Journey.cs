using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClayClimb
{
    /// <summary>
    /// The way up the Korean mountain, one place after another: the rope bridge to the lodge, three walls with Sunja,
    /// the rope course, three windy walls with the vlogger, three overhanging walls with the rescue ranger, the summit.
    /// Hearts and the clock are carried from place to place; when hearts run out the climb starts again from the last shelter.
    /// </summary>
    public static class Journey
    {
        public static readonly string[] Order =
        {
            "RopeBridge_Greybox", "Wall_S1", "Race_S2", "Wall_S3", "ClimbCourse", "Wall_S4", "Race_S5", "Wall_S6", "Wall_S7", "Race_S8", "Wall_S9",
        };
        /// <summary>Places you come back to with full hearts: the first wall after the lodge, and the first place after each big shelter (top of walls 3 and 6).</summary>
        public static readonly string[] Shelters = { "Wall_S1", "ClimbCourse", "Wall_S7" };
        /// <summary>Hearts left on the way; 0 = start the next place with full hearts.</summary>
        public static int hearts;
        /// <summary>Seconds of play since the bridge.</summary>
        public static float time;
        /// <summary>The way walks itself (talks go on, flags lead to the next place): for the automatic test and for demos.</summary>
        public static bool auto;

        static int At => System.Array.IndexOf(Order, SceneManager.GetActiveScene().name);
        public static bool OnTheWay => At >= 0;
        public static bool HasNext { get { int i = At; return i >= 0 && i + 1 < Order.Length; } }
        public static bool AtSummit => At == Order.Length - 1;
        public static void Next() { if (HasNext) SceneManager.LoadScene(Order[At + 1]); }
        public static void Restart() { hearts = 0; time = 0; SceneManager.LoadScene(Order[0]); }
        /// <summary>The shelter you fall back to from the place you are in.</summary>
        public static string ShelterFor(string scene)
        {
            int i = System.Array.IndexOf(Order, scene); string best = Shelters[0];
            foreach (var s in Shelters) if (System.Array.IndexOf(Order, s) <= i) best = s;
            return best;
        }
        /// <summary>Out of hearts. True = another place is being loaded.</summary>
        public static bool BackToShelter()
        {
            hearts = 0;
            string now = SceneManager.GetActiveScene().name, to = ShelterFor(now);
            if (System.Array.IndexOf(Order, now) < 0 || to == now) return false;
            SceneManager.LoadScene(to); return true;
        }
        public static string Clock(float t) => Mathf.FloorToInt(t / 60) + ":" + Mathf.FloorToInt(t % 60).ToString("00");
    }
}
