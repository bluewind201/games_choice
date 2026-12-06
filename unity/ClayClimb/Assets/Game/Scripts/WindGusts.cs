using UnityEngine;

namespace ClayClimb
{
    /// <summary>Sideways wind gusts with a one second warning. Stronger further along the bridge.</summary>
    public class WindGusts : MonoBehaviour
    {
        public Climber climber;
        public float Force { get; private set; }
        public bool Warning => !gusting && timer < 1f && climber != null && climber.bridge.OnBridge(climber.x);
        public int Dir { get; private set; } = 1;

        public float timer = 4f;
        bool gusting;
        float gustLeft, gustAge, power;
        System.Random rng = new System.Random(7);

        float Strength
        {
            get
            {
                if (climber == null) return 1f;
                float t = Mathf.Clamp01(climber.x / climber.bridge.length);
                return Mathf.Lerp(0.8f, 1.6f, t);
            }
        }

        void Update()
        {
            if (climber != null && climber.useKeyboard) Step(Mathf.Min(Time.deltaTime, 0.05f));
        }

        public void Step(float dt)
        {
            if (gusting)
            {
                gustLeft -= dt;
                gustAge += dt; float env = Mathf.Clamp01(gustLeft * 2f) * Mathf.Clamp01(gustAge * 3f);
                Force = Dir * power * env;
                if (gustLeft <= 0f) { gusting = false; Force = 0f; timer = 3f + (float)rng.NextDouble() * 3f; Dir = rng.NextDouble() < 0.5 ? -1 : 1; }
            }
            else
            {
                Force = 0f;
                timer -= dt;
                if (timer <= 0f)
                {
                    gusting = true;
                    gustLeft = 1.6f + (float)rng.NextDouble(); gustAge = 0f;
                    power = 9f * Strength;
                }
            }
        }
    }
}
