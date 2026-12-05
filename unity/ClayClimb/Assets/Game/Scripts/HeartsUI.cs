using UnityEngine;
using UnityEngine.UI;

namespace ClayClimb
{
    /// <summary>Five red hearts at the top left; lost hearts fade out.</summary>
    public class HeartsUI : MonoBehaviour
    {
        public Climber climber;
        public Image[] hearts;
        void Update()
        {
            if (climber == null || hearts == null) return;
            for (int i = 0; i < hearts.Length; i++)
                if (hearts[i] != null) hearts[i].color = i < climber.hearts ? Color.white : new Color(1f, 1f, 1f, 0.22f);
        }
    }
}
