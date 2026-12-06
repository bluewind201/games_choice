using UnityEngine;
using UnityEngine.InputSystem;

namespace ClayClimb
{
    /// <summary>Fixed quarter-view camera for a diorama scene. R restarts the scene.</summary>
    public class DioramaCamera : MonoBehaviour
    {
        public Climber climber;
        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.rKey.wasPressedThisFrame)
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
