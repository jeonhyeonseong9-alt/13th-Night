using UnityEngine;

namespace ThirteenthNight.Field
{
    // Keeps a pixel-sprite quad facing the camera (HD-2D style), flips it by facing,
    // and gives it a small idle breath so nothing stands like a statue.
    public class SpriteBillboard : MonoBehaviour
    {
        [SerializeField] float breathAmount = 0.02f;
        [SerializeField] float breathHz = 0.6f;

        public bool FaceRight { get; set; } = true;

        Vector3 baseScale;
        Vector3 basePos;

        void Awake()
        {
            baseScale = transform.localScale;
            basePos = transform.localPosition;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null)
                transform.rotation = cam.transform.rotation;

            float breath = 1f + Mathf.Sin(Time.time * breathHz * Mathf.PI * 2f) * breathAmount;
            float sx = Mathf.Abs(baseScale.x) * (FaceRight ? 1f : -1f);
            transform.localScale = new Vector3(sx, baseScale.y * breath, baseScale.z);
            // Keep the feet planted while the body breathes.
            transform.localPosition = basePos + Vector3.up * (baseScale.y * (breath - 1f) * 0.5f);
        }
    }
}
