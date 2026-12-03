using UnityEngine;
using UnityEngine.InputSystem;

namespace ClayClimb
{
    /// <summary>Oblique high camera (looking down at the bridge from the side), like a diorama photo.</summary>
    public class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(-3.5f, 7.5f, -10f);
        public Vector3 lookAhead = new Vector3(2.5f, -0.5f, 0f);
        public float smooth = 4f;
        public Climber climber;

        void LateUpdate()
        {
            if (target == null) return;
            Snap(Time.deltaTime);
            var k = Keyboard.current;
            if (k != null && k.rKey.wasPressedThisFrame && climber != null)
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        public void Snap(float dt)
        {
            Vector3 want = target.position + offset;
            transform.position = dt <= 0 ? want : Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-smooth * dt));
            transform.rotation = Quaternion.LookRotation(target.position + lookAhead - transform.position, Vector3.up);
        }
    }
}
