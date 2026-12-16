using UnityEngine;

namespace ThirteenthNight.Field
{
    // Turns a flat sprite prop (tree crown, bush, flowers) to face the active camera.
    // uprightOnly keeps it vertical and only turns it around Y (trunks, banners).
    public class Billboard : MonoBehaviour
    {
        [SerializeField] bool uprightOnly;

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (uprightOnly)
            {
                var f = cam.transform.forward;
                f.y = 0f;
                if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(f);
            }
            else transform.rotation = cam.transform.rotation;
        }
    }
}
