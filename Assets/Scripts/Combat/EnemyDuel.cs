using System.Collections;
using ThirteenthNight.Feel;
using ThirteenthNight.Field;
using UnityEngine;

namespace ThirteenthNight.Combat
{
    public enum SwingResult { Ignored, Plain, Blocked, Clash, Fail }

    // The enemy's side of a duel: its attack chains, the clash judgment, its balance and its breaking.
    //
    // Every attack: take a stance that shows the direction -> hold -> yellow glint -> strike.
    // A chain has `clashCount` strikes. Clash all of them and the enemy breaks at once.
    // Balance: plain hits take 3 but stop at the yellow (clash-only) part; each clash won takes 10.
    // Three plain hits in a row (within 3 s) make the enemy counterattack straight away.
    public class EnemyDuel : MonoBehaviour
    {
        [SerializeField] DuelDirector director;
        [SerializeField] FighterRig rig;
        [SerializeField] HeroDuel hero;

        [Header("Chain")]
        [SerializeField] int clashCount = 4;
        [SerializeField] Vector2 idleTime = new Vector2(1.2f, 2.4f);
        [SerializeField] Vector2 firstStance = new Vector2(1.0f, 1.3f);   // the first attack: a long, clear stance
        [SerializeField] Vector2 chainStance = new Vector2(0.55f, 0.75f); // the next attacks in the chain
        [SerializeField] float counterStance = 0.6f;
        [SerializeField] float delayChance = 0.2f;                        // a delayed attack holds its stance longer
        [SerializeField] Vector2 delayExtra = new Vector2(0.25f, 0.45f);
        [SerializeField] float feintChance = 0.15f;                       // a stance with no glint, then back to guard

        [Header("Clash timing (easy for now)")]
        [SerializeField] float glintLead = 0.45f;   // glint -> strike
        [SerializeField] float windowEarly = 0.40f; // a correct clash counts from this long before the strike
        [SerializeField] float windowLate = 0.15f;  // ...until this long after it

        [Header("Balance")]
        [SerializeField] float maxBalance = 100f;
        [SerializeField] float clashOnlyPart = 30f;   // the yellow part
        [SerializeField] float plainDamage = 3f;
        [SerializeField] float clashDamage = 10f;
        [SerializeField] float regenDelay = 2f;
        [SerializeField] float regenPerSecond = 8f;
        [SerializeField] float executeTime = 5f;
        [SerializeField] float recoverBalance = 50f;  // balance after the execute time runs out

        [Header("Damage to the hero")]
        [SerializeField] int strikeDamage = 10;

        public float Balance { get; private set; }
        public float MaxBalance => maxBalance;
        public float ClashOnlyPart => clashOnlyPart;
        public bool Broken { get; private set; }
        public bool Dead { get; private set; }
        public float ExecuteRemaining { get; private set; }
        public float ExecuteTime => executeTime;
        public bool WindowOpen { get; private set; }
        public SwingDir CurrentDir { get; private set; }
        public int ClashesWon { get; private set; }
        public string State { get; private set; } = "field";
        public Vector3 LastContact { get; private set; }
        public int Counters { get; private set; }

        bool chainActive;
        bool clashed, failed, executeRequested, counterRequested;
        int plainStreak;
        float lastPlainTime = -10f, lastDamageTime = -10f;
        SwingDir lastDir1, lastDir2;

        void Start()
        {
            Balance = maxBalance;
            StartCoroutine(Brain());
        }

        void Update()
        {
            if (Dead || Broken || chainActive) return;
            if (Time.time - lastDamageTime > regenDelay)
                Balance = Mathf.Min(maxBalance, Balance + regenPerSecond * Time.deltaTime);
            if (Time.time - lastPlainTime > 3f) plainStreak = 0;
        }

        IEnumerator Brain()
        {
            while (!Dead)
            {
                if (!director.InDuel || hero.Dead) { State = "field"; yield return null; continue; }

                State = "idle";
                float idle = Random.Range(idleTime.x, idleTime.y);
                for (float t = 0f; t < idle && !counterRequested; t += Time.deltaTime)
                {
                    if (!director.InDuel) break;
                    yield return null;
                }
                if (!director.InDuel || hero.Dead) continue;

                if (!counterRequested && Random.value < feintChance)
                {
                    yield return Feint();
                    continue;
                }
                bool counter = counterRequested;
                counterRequested = false;
                if (counter) Counters++;
                yield return Chain(counter);
                if (Dead) yield break;
            }
        }

        IEnumerator Feint()
        {
            State = "feint";
            var dir = PickDir(false);
            rig.SetPose(Swing.StartPose(dir));
            rig.Blade.TweenTo(Swing.StartVec(dir) * 1.05f, 0.22f);
            yield return Wait(Random.Range(0.7f, 1.0f));
            rig.Guard(0.25f);
            yield return Wait(0.3f);
        }

        IEnumerator Chain(bool isCounter)
        {
            chainActive = true;
            plainStreak = 0;
            ClashesWon = 0;
            for (int i = 0; i < clashCount; i++)
            {
                var dir = PickDir(true);
                CurrentDir = dir;

                // 1) Stance: the pose shows where the blade will come from.
                State = "stance";
                rig.SetPose(Swing.StartPose(dir));
                rig.Blade.TweenTo(Swing.StartVec(dir) * 1.05f, 0.22f);
                float hold = i == 0 ? (isCounter ? counterStance : Random.Range(firstStance.x, firstStance.y))
                                    : Random.Range(chainStance.x, chainStance.y);
                if (Random.value < delayChance) hold += Random.Range(delayExtra.x, delayExtra.y);
                yield return Wait(hold);

                // 2) Glint: yellow flash on the blade, a small pull-back.
                State = "glint";
                rig.Blade.Glow(Palette.CueClash, glintLead + windowLate);
                rig.Blade.TweenTo(Swing.StartVec(dir) * 1.2f, 0.1f);
                Sfx.Play("glint", 0.8f);

                // 3) Strike, with the clash window around it.
                clashed = failed = false;
                float strikeAt = Time.time + glintLead;
                bool swept = false;
                while (Time.time < strikeAt + windowLate && !clashed && !failed)
                {
                    WindowOpen = Time.time >= strikeAt - windowEarly;
                    State = WindowOpen ? "window" : "glint";
                    if (!swept && Time.time >= strikeAt - 0.08f)
                    {
                        swept = true;
                        rig.Blade.TweenTo(Vector2.Lerp(Swing.StartVec(dir), Swing.EndVec(dir), 0.5f) * 0.4f, 0.08f);
                        Sfx.Play("whoosh", 0.5f, 1.1f);
                    }
                    yield return null;
                }
                WindowOpen = false;
                rig.Blade.StopGlow();

                if (clashed)
                {
                    ClashesWon++;
                    State = "clashed";
                    yield return Wait(0.28f);
                    if (Balance <= 0f) break;
                    continue;
                }

                // Missed or wrong: the strike lands.
                State = "strike";
                rig.SetPose(Swing.EndPose(dir));
                rig.Blade.TweenTo(Swing.EndVec(dir), 0.07f);
                yield return Wait(0.07f);
                hero.TakeHit(strikeDamage);
                yield return Wait(0.45f);
                rig.Guard(0.25f);
                break;
            }
            CurrentDir = SwingDir.None;
            chainActive = false;
            if (ClashesWon >= clashCount || Balance <= 0f)
                yield return BreakAndWait();
            else
                rig.Guard(0.25f);
        }

        // Called by the hero the moment a swing starts.
        public SwingResult OnHeroSwing(SwingDir dir)
        {
            if (!director.InDuel || Dead || Broken) return SwingResult.Ignored;

            if (WindowOpen)
            {
                if (dir != SwingDir.None && dir == Swing.Opposite(CurrentDir))
                {
                    clashed = true;
                    OnClash();
                    return SwingResult.Clash;
                }
                failed = true; // wrong direction (or a plain hit) during the window
                return SwingResult.Fail;
            }

            // Outside a window every swing is a plain hit.
            lastPlainTime = Time.time;
            plainStreak++;
            if (plainStreak >= 3 && !chainActive) { counterRequested = true; plainStreak = 0; }

            if (Balance <= clashOnlyPart)
            {
                Sfx.Play("blocked", 0.7f);
                Fx.Sparks(rig.Blade.PivotWorld, Palette.Props, 4, 3f);
                return SwingResult.Blocked;
            }
            Balance = Mathf.Max(clashOnlyPart, Balance - plainDamage);
            lastDamageTime = Time.time;
            rig.Body.Shake(0.05f, 0.12f);
            rig.Body.Flash(Palette.HitFlash, 0.06f);
            HitStop.Freeze(0.035f);
            Sfx.Play("flinch", 0.8f);
            return SwingResult.Plain;
        }

        void OnClash()
        {
            Balance = Mathf.Max(0f, Balance - clashDamage);
            lastDamageTime = Time.time;
            bool last = ClashesWon + 1 >= clashCount || Balance <= 0f;
            var contact = Vector3.Lerp(rig.Blade.PivotWorld, hero.Rig.Blade.PivotWorld, 0.5f) + Vector3.up * 0.3f;
            LastContact = contact;
            Fx.Sparks(contact, Palette.CueClash, last ? 40 : 22, last ? 10f : 7f);
            Fx.Sparks(contact, Palette.HitFlash, last ? 16 : 8, 5f);
            HitStop.Freeze(last ? 0.16f : 0.07f);
            Fx.Kick(last ? 0.8f : 0.3f);
            Sfx.Play("clash", 1f, 1f + 0.12f * ClashesWon); // each clash won rings a step higher
            rig.Body.Shake(last ? 0.09f : 0.04f, 0.15f);
            rig.Blade.Snap(rig.Blade.VecToward(contact));                  // the blades meet...
            StartCoroutine(KnockBack(Swing.StartVec(CurrentDir) * 0.8f));  // ...then this one is knocked back
        }

        IEnumerator KnockBack(Vector2 to)
        {
            yield return null; // hold the contact pose through the hit-stop
            rig.Blade.TweenTo(to, 0.18f);
        }

        IEnumerator BreakAndWait()
        {
            Broken = true;
            State = "broken";
            Balance = 0f;
            rig.SetPose(Pose.Low);
            rig.Blade.TweenTo(new Vector2(0.55f, -0.8f), 0.2f);
            rig.Body.Squash = 0.82f;
            Sfx.Play("break", 0.9f);
            Fx.Kick(0.5f);

            executeRequested = false;
            ExecuteRemaining = executeTime;
            while (ExecuteRemaining > 0f && !executeRequested)
            {
                ExecuteRemaining -= Time.deltaTime;
                yield return null;
            }
            if (executeRequested)
            {
                yield return Executed();
                yield break;
            }

            // Too slow: the enemy gets back up with part of its balance.
            Broken = false;
            rig.Body.Squash = 1f;
            Balance = recoverBalance;
            rig.Guard(0.3f);
            yield return Wait(0.4f);
        }

        public void RequestExecute()
        {
            if (Broken && !Dead) executeRequested = true;
        }

        IEnumerator Executed()
        {
            State = "executed";
            hero.PlayExecute();
            HitStop.Freeze(0.12f);
            HitStop.Slow(0.3f, 0.8f);
            Fx.Kick(1.2f);
            Sfx.Play("execute", 1f);
            Fx.Sparks(rig.Body.transform.position, Palette.HitFlash, 30, 9f);
            Fx.Sparks(rig.Body.transform.position, Palette.CueClash, 30, 6f);
            rig.Body.Flash(Palette.HitFlash, 0.15f);
            rig.Body.Shake(0.14f, 0.3f);
            DuelHud.FlashScreen(0.85f);
            yield return Wait(0.25f);

            // Fall over.
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                rig.Body.Tilt = Mathf.Lerp(0f, -80f, k * k);
                rig.Body.Squash = Mathf.Lerp(0.82f, 0.5f, k);
                yield return null;
            }
            Dead = true;
            Broken = false;
            State = "dead";
            rig.Blade.gameObject.SetActive(false);
            yield return Wait(0.6f);
            gameObject.SetActive(false);
            director.EndDuel(true);
        }

        SwingDir PickDir(bool remember)
        {
            SwingDir[] dirs = { SwingDir.FromTop, SwingDir.FromScreenLeft, SwingDir.FromScreenRight };
            SwingDir d;
            do d = dirs[Random.Range(0, dirs.Length)];
            while (remember && d == lastDir1 && d == lastDir2); // never three in a row
            if (remember) { lastDir2 = lastDir1; lastDir1 = d; }
            return d;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }
    }
}
