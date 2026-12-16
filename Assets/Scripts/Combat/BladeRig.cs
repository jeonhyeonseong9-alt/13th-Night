using System.Collections;
using ThirteenthNight.Field;
using UnityEngine;

namespace ThirteenthNight.Combat
{
    // The blade as its own camera-facing quad, pivoting on the fighter's hands.
    // Its direction is a 2D vector in the screen plane; a swing toward the opponent passes
    // through a short (foreshortened) blade in the middle, which is where two blades meet.
    public class BladeRig : MonoBehaviour
    {
        [SerializeField] SpriteBillboard body;
        [SerializeField] Vector2 bodyPixels = new Vector2(32, 48);
        [SerializeField] float length = 1.3f;
        [SerializeField] float width = 0.2f;
        [SerializeField] float minLength = 0.25f;

        Vector2 handPx;
        Vector2 vec = Swing.GuardVec;
        Renderer rend;
        MaterialPropertyBlock block;
        Coroutine tween;
        Color glowColor;
        float glowUntil;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public Vector2 Vec => vec;
        public Vector3 PivotWorld { get; private set; }
        public Vector3 TipWorld { get; private set; }

        void Awake()
        {
            rend = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
        }

        public void SetHand(Vector2 pixel) => handPx = pixel;

        public void Snap(Vector2 v)
        {
            if (tween != null) StopCoroutine(tween);
            tween = null;
            vec = v;
        }

        // Gameplay tween on scaled time, so hit-stop freezes it.
        public void TweenTo(Vector2 target, float duration)
        {
            if (!isActiveAndEnabled) { vec = target; return; }
            if (tween != null) StopCoroutine(tween);
            tween = StartCoroutine(TweenRoutine(target, duration));
        }

        IEnumerator TweenRoutine(Vector2 target, float duration)
        {
            var from = vec;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                vec = Vector2.Lerp(from, target, t / duration);
                yield return null;
            }
            vec = target;
            tween = null;
        }

        public void Glow(Color color, float duration)
        {
            glowColor = color;
            glowUntil = Time.time + duration;
        }

        public void StopGlow() => glowUntil = 0f;

        // The blade direction (full length) that points from the hands at a world point, as seen on screen.
        public Vector2 VecToward(Vector3 world)
        {
            var cam = Camera.main;
            if (cam == null) return vec;
            Vector2 d = cam.WorldToScreenPoint(world) - cam.WorldToScreenPoint(PivotWorld);
            return d.sqrMagnitude < 1f ? vec : d.normalized;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || body == null) return;
            var ct = cam.transform;
            float mpp = PoseLayout.MetersPerPixel;
            var center = body.transform.position;
            var pivot = center
                + ct.right * ((handPx.x - bodyPixels.x * 0.5f) * mpp)
                + ct.up * ((handPx.y - bodyPixels.y * 0.5f) * mpp * body.Squash)
                - ct.forward * 0.05f;

            float len = Mathf.Max(minLength, vec.magnitude * length);
            float angle = Mathf.Atan2(-vec.x, vec.y) * Mathf.Rad2Deg;
            var rot = ct.rotation * Quaternion.Euler(0f, 0f, angle);
            transform.SetPositionAndRotation(pivot + rot * Vector3.up * (len * 0.5f), rot);
            transform.localScale = new Vector3(width, len, 1f);
            PivotWorld = pivot;
            TipWorld = pivot + rot * Vector3.up * len;

            if (block == null) { rend = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); } // after a script reload in Play
            rend.GetPropertyBlock(block);
            bool glowing = Time.time < glowUntil;
            // A quick pulse so the glint reads as a flash, not a steady light.
            // Kept moderate: brighter values tone-map toward white and lose the yellow.
            float pulse = glowing ? 1.3f + 0.5f * Mathf.Sin(Time.time * 40f) : 0f;
            block.SetColor(EmissionId, glowing ? glowColor * pulse : Color.black);
            rend.SetPropertyBlock(block);
        }
    }
}
