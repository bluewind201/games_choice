using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClayClimb
{
    /// <summary>
    /// The way up the Korean mountain, one place after another: the rope bridge to the lodge, then the nine walls.
    /// Hearts are carried from place to place; when they run out the climb starts again from the last shelter.
    /// </summary>
    public static class Journey
    {
        public static readonly string[] Order =
        {
            "RopeBridge_Greybox", "Wall_S1", "Race_S2", "Wall_S3", "Wall_S4", "Wall_S5", "Wall_S6", "Wall_S7", "Wall_S8", "Wall_S9",
        };
        /// <summary>Places you come back to with full hearts: the first wall after the lodge, and the first wall after each big shelter (top of walls 3 and 6).</summary>
        public static readonly string[] Shelters = { "Wall_S1", "Wall_S4", "Wall_S7" };
        /// <summary>Hearts left on the way; 0 = start the next place with full hearts.</summary>
        public static int hearts;

        static int At => System.Array.IndexOf(Order, SceneManager.GetActiveScene().name);
        public static bool HasNext { get { int i = At; return i >= 0 && i + 1 < Order.Length; } }
        public static void Next() { if (HasNext) SceneManager.LoadScene(Order[At + 1]); }
        /// <summary>The shelter you fall back to from the place you are in.</summary>
        public static string ShelterFor(string scene)
        {
            int i = System.Array.IndexOf(Order, scene); string best = Shelters[0];
            foreach (var s in Shelters) if (System.Array.IndexOf(Order, s) <= i) best = s;
            return best;
        }
        public static void BackToShelter()
        {
            hearts = 0;
            string now = SceneManager.GetActiveScene().name, to = ShelterFor(now);
            if (System.Array.IndexOf(Order, now) >= 0 && to != now) SceneManager.LoadScene(to);
        }
    }
}
