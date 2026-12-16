using UnityEngine;

namespace ThirteenthNight.Field
{
    public enum SpriteView { Side, Front, Back }

    // A pixel-sprite quad that faces the camera (HD-2D style).
    // It shows a side, front or back image (or any pose image), flips the side image by facing,
    // keeps its feet on the ground and breathes a little so it never stands like a statue.
    // Feel hooks: Shake (runs on unscaled time, so it vibrates during hit-stop), Flash, Squash, Tilt.
    public class SpriteBillboard : MonoBehaviour
    {
        [SerializeField] Texture2D sideTex;
        [SerializeField] Texture2D frontTex;
        [SerializeField] Texture2D backTex;
        [SerializeField] Texture2D[] walkFrames;          // side-view walk cycle (optional)
        [SerializeField] float walkFps = 9f;
        [SerializeField] SpriteView startView = SpriteView.Side;
        [SerializeField] float metersPerPixel = 0.03f;
        [SerializeField] float breathAmount = 0.02f;
        [SerializeField] float breathHz = 0.6f;

        public bool FaceRight { get; set; } = true;
        public bool Moving { get; set; }
        public SpriteView View { get; private set; } = SpriteView.Side;
        public float Squash { get; set; } = 1f;   // vertical scale multiplier (kneel, fall)
        public float Tilt { get; set; }           // roll in degrees (fall over)
        public Vector2 Size => size;

        Renderer rend;
        Texture2D current;
        MaterialPropertyBlock block;
        Vector2 size = Vector2.one;
        float shakeAmp, shakeUntil;
        Color flashColor;
        float flashUntil;

        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            rend = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            SetView(startView);
        }

        public void SetView(SpriteView view)
        {
            View = view;
            var tex = view == SpriteView.Front ? frontTex : view == SpriteView.Back ? backTex : sideTex;
            SetTexture(tex != null ? tex : sideTex);
        }

        // Shows any image (e.g. a duel pose) at its own pixel size.
        public void SetTexture(Texture2D tex)
        {
            if (tex == null || rend == null) return;
            current = tex;
            size = new Vector2(tex.width, tex.height) * metersPerPixel;
            rend.GetPropertyBlock(block);
            block.SetTexture(BaseMapId, tex);
            rend.SetPropertyBlock(block);
        }

        public void Shake(float amplitude, float duration)
        {
            shakeAmp = Mathf.Max(amplitude, Time.unscaledTime < shakeUntil ? shakeAmp : 0f);
            shakeUntil = Mathf.Max(shakeUntil, Time.unscaledTime + duration);
        }

        public void Flash(Color color, float duration)
        {
            flashColor = color;
            flashUntil = Time.unscaledTime + duration;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            // A script reload during Play clears non-serialized fields without calling Awake again.
            if (block == null) { rend = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); SetTexture(current != null ? current : sideTex); }
            transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, Tilt);

            // Walk cycle in the side view; the idle image otherwise.
            if (View == SpriteView.Side && sideTex != null)
            {
                var want = Moving && walkFrames != null && walkFrames.Length > 0
                    ? walkFrames[(int)(Time.time * walkFps) % walkFrames.Length] : sideTex;
                if (want != current) SetTexture(want);
            }

            float breath = Moving ? 1f : 1f + Mathf.Sin(Time.time * breathHz * Mathf.PI * 2f) * breathAmount;
            float h = size.y * breath * Squash;
            bool flip = View == SpriteView.Side && !FaceRight;
            transform.localScale = new Vector3(size.x * (flip ? -1f : 1f), h, 1f);

            Vector3 shake = Vector3.zero;
            if (Time.unscaledTime < shakeUntil)
                shake = cam.transform.right * Random.Range(-shakeAmp, shakeAmp)
                      + cam.transform.up * Random.Range(-shakeAmp, shakeAmp) * 0.5f;
            transform.localPosition = new Vector3(0f, h * 0.5f, 0f) + shake;

            rend.GetPropertyBlock(block);
            block.SetColor(EmissionId, Time.unscaledTime < flashUntil ? flashColor * 1.5f : Color.black);
            rend.SetPropertyBlock(block);
        }
    }
}
