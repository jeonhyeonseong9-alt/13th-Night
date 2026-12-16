using ThirteenthNight.Feel;
using ThirteenthNight.Field;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThirteenthNight.Combat
{
    // Builds and runs the duel HUD (uGUI + TextMeshPro):
    // - the enemy's balance bar over its head: blue part (plain hits and clashes) and
    //   the last 30% in yellow (clashes only), with a white trail that drains after a hit
    // - the hero's HP bar, the execute prompt with its countdown, a key hint,
    //   and the win / lose panel with a restart button.
    // Korean text uses the Windows "Malgun Gothic" font loaded at runtime (nothing is copied into the project).
    // Statics are checked for destroyed objects (Unity null) on use, so they survive play-mode restarts safely.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class DuelHud : MonoBehaviour
    {
        [SerializeField] DuelDirector director;
        [SerializeField] EnemyDuel enemy;
        [SerializeField] HeroDuel hero;
        [SerializeField] float barHeadHeight = 4.2f; // above the raised blade, so an overhead stance never covers it

        static DuelHud instance;
        static TMP_FontAsset font, fontBold;

        Button restartButton;
        RectTransform canvasRect, balanceRoot, yellowFill, blueFill, trailFill, hpFill, hpTrail, executeBar;
        GameObject executeRoot, hintRoot, resultRoot;
        TextMeshProUGUI resultTitle, executeLabel;
        Image flash;
        float shownBalance, trailBalance, trailHold;
        float shownHp, trailHp, hpHold;
        bool resultShown;

        void Awake()
        {
            instance = this;
            LoadFonts();
            Build();
        }

        public static void FlashScreen(float alpha)
        {
            if (instance != null && instance.flash != null)
                instance.flash.color = new Color(Palette.HitFlash.r, Palette.HitFlash.g, Palette.HitFlash.b, alpha);
        }

        static void LoadFonts()
        {
            if (font == null) font = TMP_FontAsset.CreateFontAsset("Malgun Gothic", "Regular");
            if (fontBold == null) fontBold = TMP_FontAsset.CreateFontAsset("Malgun Gothic", "Bold");
            if (font == null) font = TMP_Settings.defaultFontAsset;
            if (fontBold == null) fontBold = font;
        }

        void Build()
        {
            var canvasGo = new GameObject("DuelHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = (RectTransform)canvasGo.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Enemy balance bar
            balanceRoot = Rect("Balance", canvasRect, new Vector2(300, 18));
            var frame = Img("Frame", balanceRoot, Palette.Outline);
            Stretch(frame.rectTransform, -3, -3, 3, 3);
            var bg = Img("Back", balanceRoot, Palette.Shadow);
            Stretch(bg.rectTransform, 0, 0, 0, 0);
            float y = enemy.ClashOnlyPart / enemy.MaxBalance;
            // Empty-state tints show which part is which even when drained.
            var yEmpty = Img("YellowEmpty", balanceRoot, Color.Lerp(Palette.Shadow, Palette.CueClash, 0.22f));
            Anchor(yEmpty.rectTransform, 0, y);
            var bEmpty = Img("BlueEmpty", balanceRoot, Color.Lerp(Palette.Shadow, Palette.BalanceBlue, 0.22f));
            Anchor(bEmpty.rectTransform, y, 1);
            trailFill = Img("Trail", balanceRoot, Palette.HitFlash).rectTransform;
            yellowFill = Img("Yellow", balanceRoot, Palette.CueClash).rectTransform;
            blueFill = Img("Blue", balanceRoot, Palette.BalanceBlue).rectTransform;
            var divider = Img("Divider", balanceRoot, Palette.Outline);
            Anchor(divider.rectTransform, y, y);
            divider.rectTransform.sizeDelta = new Vector2(3, 0);

            executeRoot = Rect("Execute", balanceRoot, new Vector2(300, 60)).gameObject;
            var er = (RectTransform)executeRoot.transform;
            er.anchoredPosition = new Vector2(0, -48);
            executeLabel = Text("Label", er, "처형   L", 30, Palette.HudText, true);
            ((RectTransform)executeLabel.transform).anchoredPosition = new Vector2(0, 6);
            var eBack = Img("TimeBack", er, Palette.Shadow);
            eBack.rectTransform.sizeDelta = new Vector2(200, 6);
            eBack.rectTransform.anchoredPosition = new Vector2(0, -22);
            executeBar = Img("Time", eBack.rectTransform, Palette.HudText).rectTransform;
            Anchor(executeBar, 0, 1);

            // Hero HP (bottom-left)
            var hpRoot = Rect("HP", canvasRect, new Vector2(420, 22));
            hpRoot.anchorMin = hpRoot.anchorMax = new Vector2(0, 0);
            hpRoot.pivot = new Vector2(0, 0);
            hpRoot.anchoredPosition = new Vector2(70, 60);
            var hpFrame = Img("Frame", hpRoot, Palette.Outline);
            Stretch(hpFrame.rectTransform, -3, -3, 3, 3);
            Stretch(Img("Back", hpRoot, Palette.Shadow).rectTransform, 0, 0, 0, 0);
            hpTrail = Img("Trail", hpRoot, Palette.HitFlash).rectTransform;
            hpFill = Img("Fill", hpRoot, Palette.HeroPrimary).rectTransform;
            var hpLabel = Text("Label", hpRoot, "체력", 24, Palette.HudText, true);
            var hl = (RectTransform)hpLabel.transform;
            hl.anchorMin = hl.anchorMax = new Vector2(0, 0.5f);
            hl.anchoredPosition = new Vector2(-36, 0);
            hl.sizeDelta = new Vector2(70, 30);

            // Key hint (bottom-center, duel only)
            hintRoot = Rect("Hint", canvasRect, new Vector2(1400, 40)).gameObject;
            var hr = (RectTransform)hintRoot.transform;
            hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0);
            hr.anchoredPosition = new Vector2(0, 40);
            var hint = Text("Text", hr, "위에서 오면  S+J      왼쪽에서 오면  D+J      오른쪽에서 오면  A+J      평타  J      처형  L", 24, Palette.HudText, false);
            hint.alpha = 0.75f;
            hint.characterSpacing = 2f;

            // Result panel
            resultRoot = Rect("Result", canvasRect, Vector2.zero).gameObject;
            var rr = (RectTransform)resultRoot.transform;
            Stretch(rr, 0, 0, 0, 0);
            var dim = Img("Dim", rr, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.72f));
            Stretch(dim.rectTransform, 0, 0, 0, 0);
            resultTitle = Text("Title", rr, "", 120, Palette.HudText, true);
            var rt = (RectTransform)resultTitle.transform;
            rt.anchoredPosition = new Vector2(0, 120);
            rt.sizeDelta = new Vector2(900, 160);
            var btnImg = Img("Restart", rr, Palette.HeroSecondary);
            btnImg.rectTransform.sizeDelta = new Vector2(340, 84);
            btnImg.rectTransform.anchoredPosition = new Vector2(0, -60);
            var btn = btnImg.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = Color.Lerp(Palette.HeroSecondary, Palette.HudText, 0.25f);
            colors.pressedColor = Color.Lerp(Palette.HeroSecondary, Palette.Shadow, 0.4f);
            btn.colors = colors;
            btn.onClick.AddListener(Restart);
            restartButton = btn;
            Text("Label", btnImg.rectTransform, "다시 시작", 40, Palette.HudText, true);
            var enterHint = Text("EnterHint", rr, "Enter", 24, Palette.HudText, false);
            ((RectTransform)enterHint.transform).anchoredPosition = new Vector2(0, -130);
            enterHint.alpha = 0.6f;
            resultRoot.SetActive(false);

            // Full-screen flash (execution)
            flash = Img("Flash", canvasRect, new Color(1, 1, 1, 0));
            Stretch(flash.rectTransform, 0, 0, 0, 0);
            flash.raycastTarget = false;

            shownBalance = trailBalance = enemy.MaxBalance;
            shownHp = trailHp = hero.MaxHp;
        }

        public static void Restart()
        {
            HitStop.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            bool duel = director.InDuel;
            var cam = Camera.main;

            // Balance bar follows the enemy's head.
            bool showBar = duel && enemy != null && enemy.isActiveAndEnabled && !enemy.Dead;
            balanceRoot.gameObject.SetActive(showBar);
            if (showBar && cam != null)
            {
                var sp = cam.WorldToScreenPoint(enemy.transform.position + Vector3.up * barHeadHeight);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local);
                balanceRoot.anchoredPosition = local;

                Drain(enemy.Balance, ref shownBalance, ref trailBalance, ref trailHold, dt);
                float max = enemy.MaxBalance, part = enemy.ClashOnlyPart, y = part / max;
                Anchor(yellowFill, 0, y * Mathf.Clamp01(shownBalance / part));
                Anchor(blueFill, y, y + (1 - y) * Mathf.Clamp01((shownBalance - part) / (max - part)));
                Anchor(trailFill, 0, Mathf.Clamp01(trailBalance / max));

                executeRoot.SetActive(enemy.Broken);
                if (enemy.Broken)
                {
                    Anchor(executeBar, 0, Mathf.Clamp01(enemy.ExecuteRemaining / enemy.ExecuteTime));
                    executeLabel.alpha = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                }
            }

            Drain(hero.Hp, ref shownHp, ref trailHp, ref hpHold, dt);
            Anchor(hpFill, 0, shownHp / hero.MaxHp);
            Anchor(hpTrail, 0, trailHp / hero.MaxHp);

            hintRoot.SetActive(duel && !hero.Dead);

            if (director.Finished && !resultShown)
            {
                resultShown = true;
                resultRoot.SetActive(true);
                resultTitle.text = director.Won ? "승리" : "패배";
                // Keyboard only: the button starts selected, so Enter presses it.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
            }

            if (flash.color.a > 0f)
                flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, Mathf.Max(0f, flash.color.a - dt * 3.5f));
        }

        // Bars ease toward the value; a white trail holds briefly, then drains (never snaps).
        static void Drain(float target, ref float shown, ref float trail, ref float hold, float dt)
        {
            if (target < shown) { if (trail < shown) trail = shown; hold = 0.35f; }
            shown = Mathf.MoveTowards(shown, target, Mathf.Max(30f, Mathf.Abs(target - shown) * 10f) * dt);
            if (trail < shown) trail = shown;
            if (hold > 0f) hold -= dt;
            else trail = Mathf.MoveTowards(trail, shown, 60f * dt);
        }

        // ---- small uGUI helpers ----
        static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, bool bold)
        {
            var rt = Rect(name, parent, Vector2.zero);
            Stretch(rt, 0, 0, 0, 0);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold ? fontBold : font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.outlineColor = Palette.Outline;
            t.outlineWidth = 0.18f;
            t.raycastTarget = false;
            return t;
        }

        static void Stretch(RectTransform rt, float l, float b, float r, float t)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(r, t);
        }

        static void Anchor(RectTransform rt, float from, float to)
        {
            rt.anchorMin = new Vector2(from, 0);
            rt.anchorMax = new Vector2(Mathf.Max(from, to), 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
