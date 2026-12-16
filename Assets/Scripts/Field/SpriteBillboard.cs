using UnityEngine;

namespace ThirteenthNight.Field
{
    public enum SpriteView { Side, Front, Back }

    // A pixel-sprite quad that faces the camera (HD-2D style).
    // It shows a side, front or back image, flips the side image by facing,
    // keeps its feet on the ground, and breathes a little so it never stands like a statue.
    public class SpriteBillboard : MonoBehaviour
    {
        [SerializeField] Texture2D sideTex;
        [SerializeField] Texture2D frontTex;
        [SerializeField] Texture2D backTex;
        [SerializeField] float metersPerPixel = 0.045f;
        [SerializeField] float breathAmount = 0.02f;
        [SerializeField] float breathHz = 0.6f;

        public bool FaceRight { get; set; } = true;
        public SpriteView View { get; private set; } = SpriteView.Side;

        Renderer rend;
        MaterialPropertyBlock block;
        Vector2 size = Vector2.one;

        void Awake()
        {
            rend = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            SetView(SpriteView.Side);
        }

        public void SetView(SpriteView view)
        {
            View = view;
            var tex = view == SpriteView.Front ? frontTex : view == SpriteView.Back ? backTex : sideTex;
            SetTexture(tex != null ? tex : sideTex);
        }

        // Shows any image (e.g. an attack pose) at its own pixel size.
        public void SetTexture(Texture2D tex)
        {
            if (tex == null || rend == null) return;
            size = new Vector2(tex.width, tex.height) * metersPerPixel;
            rend.GetPropertyBlock(block);
            block.SetTexture("_BaseMap", tex);
            rend.SetPropertyBlock(block);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null)
                transform.rotation = cam.transform.rotation;

            float breath = 1f + Mathf.Sin(Time.time * breathHz * Mathf.PI * 2f) * breathAmount;
            bool flip = View == SpriteView.Side && !FaceRight;
            transform.localScale = new Vector3(size.x * (flip ? -1f : 1f), size.y * breath, 1f);
            transform.localPosition = new Vector3(0f, size.y * breath * 0.5f, 0f);
        }
    }
}
