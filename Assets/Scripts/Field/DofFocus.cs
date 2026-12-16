using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThirteenthNight.Field
{
    // HD-2D tilt-shift look: keeps the depth-of-field focus on a target (the hero in the field,
    // the enemy in a duel) so the foreground and the far background blur while the action stays sharp.
    public class DofFocus : MonoBehaviour
    {
        [SerializeField] Volume volume;
        [SerializeField] Transform target;

        DepthOfField dof;

        public Transform Target { get => target; set => target = value; }

        void Start()
        {
            if (volume != null && volume.profile != null)
                volume.profile.TryGet(out dof);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (dof == null || target == null || cam == null) return;
            dof.focusDistance.value = Vector3.Distance(cam.transform.position, target.position + Vector3.up);
        }
    }
}
