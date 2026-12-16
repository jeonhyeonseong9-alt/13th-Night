using System.Collections;
using ThirteenthNight.Feel;
using ThirteenthNight.Field;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThirteenthNight.Combat
{
    // The hero's side of a duel. Positions are locked, so WASD picks the swing direction:
    //   hold S + J  -> swing from below   (answers an overhead strike)
    //   hold D + J  -> swing from the right (answers a strike coming from screen-left)
    //   hold A + J  -> swing from the left  (answers a strike coming from screen-right)
    //   hold W + J  -> swing from above   (reserved for enemies with an uppercut)
    //   J alone     -> plain hit (wears down balance)
    //   L           -> execute a broken enemy
    public class HeroDuel : MonoBehaviour
    {
        [SerializeField] DuelDirector director;
        [SerializeField] FighterRig rig;
        [SerializeField] EnemyDuel enemy;
        [SerializeField] int maxHp = 100;
        [SerializeField] float swingTime = 0.35f;   // a swing locks out the next one this long
        [SerializeField] float stunTime = 0.5f;
        [SerializeField] float chordGrace = 0.06f;  // J first, direction a moment later still counts

        public int Hp { get; private set; }
        public int MaxHp => maxHp;
        public bool Dead { get; private set; }
        public FighterRig Rig => rig;
        public SwingResult LastResult { get; private set; }
        public SwingDir LastSwing { get; private set; }

        float busyUntil, stunnedUntil;
        bool pendingPlain;
        float pendingSince;
        bool knocking;
        Vector3 anchor;

        void Awake() => Hp = maxHp;

        void Update()
        {
            if (!director.InDuel || Dead) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.lKey.wasPressedThisFrame) enemy.RequestExecute();
            if (Time.time < busyUntil || Time.time < stunnedUntil) { pendingPlain = false; return; }

            if (pendingPlain)
            {
                var late = HeldDir(kb);
                if (late != SwingDir.None) { pendingPlain = false; DoSwing(late); return; }
                if (Time.unscaledTime - pendingSince > chordGrace) { pendingPlain = false; DoSwing(SwingDir.None); return; }
            }

            if (kb.jKey.wasPressedThisFrame)
            {
                var d = HeldDir(kb);
                if (d != SwingDir.None) DoSwing(d);
                else { pendingPlain = true; pendingSince = Time.unscaledTime; }
            }
        }

        static SwingDir HeldDir(Keyboard kb)
        {
            if (kb.sKey.isPressed) return SwingDir.FromBottom;
            if (kb.dKey.isPressed) return SwingDir.FromScreenRight;
            if (kb.aKey.isPressed) return SwingDir.FromScreenLeft;
            if (kb.wKey.isPressed) return SwingDir.FromTop;
            return SwingDir.None;
        }

        // Also used by tests to drive the hero without a keyboard.
        public SwingResult DoSwing(SwingDir dir)
        {
            busyUntil = Time.time + swingTime;
            LastSwing = dir;
            var result = enemy.OnHeroSwing(dir);
            LastResult = result;
            StopAllCoroutines();
            StartCoroutine(AnimateSwing(dir, result));
            return result;
        }

        IEnumerator AnimateSwing(SwingDir dir, SwingResult result)
        {
            Sfx.Play("whoosh", 0.6f, dir == SwingDir.None ? 1.3f : 1f);
            if (dir == SwingDir.None)
            {
                // Plain hit: a short thrust toward the enemy.
                rig.SetPose(Pose.Guard);
                rig.Blade.TweenTo(new Vector2(0.15f, 0.35f), 0.05f);
                yield return Wait(0.08f);
                rig.Guard(0.18f);
                yield break;
            }

            rig.SetPose(Swing.StartPose(dir));
            if (result == SwingResult.Clash)
            {
                // Straight into the contact pose: both blades meet where the sparks fly.
                rig.Blade.Snap(rig.Blade.VecToward(enemy.LastContact));
                yield return Wait(0.06f);
                rig.Blade.TweenTo(Swing.StartVec(dir) * 0.8f, 0.14f); // knocked back
                yield return Wait(0.16f);
            }
            else
            {
                rig.Blade.Snap(Swing.StartVec(dir));
                yield return Wait(0.03f);
                rig.SetPose(Swing.EndPose(dir));
                rig.Blade.TweenTo(Swing.EndVec(dir), 0.08f);
                yield return Wait(0.16f);
            }
            rig.Guard(0.15f);
        }

        public void TakeHit(int damage)
        {
            if (Dead) return;
            Hp = Mathf.Max(0, Hp - damage);
            stunnedUntil = Time.time + stunTime;
            rig.Body.Shake(0.12f, 0.22f);
            rig.Body.Flash(Palette.HitFlash, 0.08f);
            HitStop.Freeze(0.06f);
            Fx.Kick(0.6f);
            Sfx.Play("hit", 1f);
            StopAllCoroutines();
            StartCoroutine(Knockback());
            if (Hp <= 0) StartCoroutine(Die());
        }

        IEnumerator Knockback()
        {
            rig.Guard(0.1f);
            if (!knocking) anchor = transform.position; // a second hit mid-knockback keeps the duel spot
            knocking = true;
            var home = anchor;
            var back = home + Vector3.back * 0.5f;
            for (float t = 0f; t < 0.08f; t += Time.deltaTime) { transform.position = Vector3.Lerp(home, back, t / 0.08f); yield return null; }
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { transform.position = Vector3.Lerp(back, home, t / 0.35f); yield return null; }
            transform.position = home;
            knocking = false;
        }

        IEnumerator Die()
        {
            Dead = true;
            yield return Wait(0.3f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                float k = t / 0.5f;
                rig.Body.Tilt = Mathf.Lerp(0f, 80f, k * k);
                rig.Body.Squash = Mathf.Lerp(1f, 0.6f, k);
                yield return null;
            }
            rig.Blade.gameObject.SetActive(false);
            yield return Wait(0.4f);
            director.EndDuel(false);
        }

        public void PlayExecute()
        {
            StopAllCoroutines();
            StartCoroutine(ExecuteSwing());
        }

        IEnumerator ExecuteSwing()
        {
            rig.SetPose(Pose.Right);
            rig.Blade.Snap(Swing.StartVec(SwingDir.FromScreenRight) * 1.2f);
            yield return Wait(0.05f);
            rig.SetPose(Pose.Left);
            rig.Blade.TweenTo(Swing.EndVec(SwingDir.FromScreenRight) * 1.2f, 0.06f);
            yield return Wait(0.9f);
            rig.Guard(0.3f);
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }
    }
}
