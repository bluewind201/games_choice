using UnityEngine;
using UnityEngine.InputSystem;

namespace ClayClimb
{
    /// <summary>Oblique high camera (looking down at the bridge from the side), like a diorama photo.</summary>
    public class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(-2.8f, 5.6f, -7.6f);
        public Vector3 lookAhead = new Vector3(2.2f, 0.2f, 0f);
        public float smooth = 4f;
        public Climber climber;
        public UnityEngine.Rendering.Volume volume; // tilt-shift style depth of field follows the player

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
            if (volume != null && volume.sharedProfile != null &&
                volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.DepthOfField dof))
                dof.focusDistance.value = Vector3.Distance(transform.position, target.position + Vector3.up * 0.8f);
        }
    }
}
