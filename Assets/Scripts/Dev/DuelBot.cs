using System.Collections.Generic;
using ThirteenthNight.Combat;
using ThirteenthNight.Field;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ThirteenthNight.Dev
{
    // Play-mode test driver. Not placed in the scene; a test adds it while playing.
    // It plays the duel through the real keyboard path (queued key events), so the
    // input code is tested too, and it can pause the Editor at chosen moments for screenshots.
    //   Perfect: answers every attack with the right direction + J, a reaction delay after the glint
    //   Wrong:   answers with a wrong direction
    //   Plain:   presses J alone every `plainEvery` seconds
    //   Idle:    walks into the duel and does nothing
    public class DuelBot : MonoBehaviour
    {
        public enum Mode { Perfect, Wrong, Plain, Idle }

        public Mode mode = Mode.Perfect;
        public float reaction = 0.18f;
        public float plainEvery = 0.5f;
        public bool executeWhenBroken = true;
        public float executeDelay = 0.6f;
        public string pauseOn = "";   // comma list: stance,glint,clash,clash4,broken,executed,hit,result

        public string Log { get; private set; } = "";
        public int Clashes, Hits, Plains;

        DuelDirector director;
        EnemyDuel enemy;
        HeroDuel hero;
        string lastState = "";
        float glintAt = -1f, brokenAt = -1f, nextPlain;
        bool answered, releaseNext, executed, resultSeen;
        readonly HashSet<string> paused = new HashSet<string>();
        int heroHp;

        void Start()
        {
            // The bot runs while the Game view usually has no focus; without this the Input System drops the
            // queued key events. Runtime-only: the project has no Input Settings asset, so nothing is saved.
            var s = InputSystem.settings;
            if (string.IsNullOrEmpty(UnityEditorPath(s)))
            {
                oldBackground = s.backgroundBehavior;
                oldEditor = s.editorInputBehaviorInPlayMode;
                changedInput = true;
                s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            }
            director = FindAnyObjectByType<DuelDirector>();
            enemy = FindAnyObjectByType<EnemyDuel>();
            hero = FindAnyObjectByType<HeroDuel>();
            heroHp = hero.Hp;
        }

        void Update()
        {
            if (releaseNext) { Press(); releaseNext = false; }

            if (!director.InDuel && !director.Finished)
            {
                // Walk right toward the enemy.
                if (Keyboard.current != null && !Keyboard.current.dKey.isPressed) Press(Key.D);
                return;
            }
            if (Keyboard.current != null && Keyboard.current.dKey.isPressed && !releaseNext && glintAt < 0f && !answered)
                Press();

            if (director.Finished)
            {
                if (!resultSeen) { resultSeen = true; Note("result " + (director.Won ? "won" : "lost")); Pause("result"); }
                return;
            }

            string s = enemy.State;
            if (s != lastState)
            {
                if (s == "stance") { answered = false; glintAt = -1f; Note("stance " + enemy.CurrentDir + " balance " + enemy.Balance.ToString("0") + " counters " + enemy.Counters); Pause("stance"); }
                if (s == "glint" && lastState != "window") { glintAt = Time.time; Note("glint " + enemy.CurrentDir); Pause("glint"); }
                if (s == "clashed") { Clashes++; Note("clash #" + enemy.ClashesWon + " balance " + enemy.Balance.ToString("0")); Pause(enemy.ClashesWon >= 4 ? "clash4" : "clash"); }
                if (s == "broken") { brokenAt = Time.time; Note("broken"); Pause("broken"); }
                if (s == "executed") { Note("executed"); Pause("executed"); }
                if (s == "idle" && lastState == "broken") Note("recovered balance " + enemy.Balance.ToString("0"));
                lastState = s;
            }
            if (hero.Hp < heroHp) { Hits++; heroHp = hero.Hp; Note("hero hit hp " + hero.Hp); Pause("hit"); }

            if (enemy.Broken && executeWhenBroken && !executed && Time.time - brokenAt > executeDelay)
            {
                executed = true;
                Press(Key.L);
                releaseNext = true;
                return;
            }

            switch (mode)
            {
                case Mode.Perfect:
                case Mode.Wrong:
                    if (glintAt >= 0f && !answered && Time.time - glintAt >= reaction)
                    {
                        answered = true;
                        var want = Swing.Opposite(enemy.CurrentDir);
                        if (mode == Mode.Wrong) want = want == SwingDir.FromBottom ? SwingDir.FromScreenLeft : SwingDir.FromBottom;
                        Press(KeyFor(want), Key.J);
                        releaseNext = true;
                        Note("press " + want);
                    }
                    break;
                case Mode.Plain:
                    if (Time.time >= nextPlain && !enemy.Broken)
                    {
                        nextPlain = Time.time + plainEvery;
                        Press(Key.J);
                        releaseNext = true;
                        Plains++;
                        Note("plain J balance before " + enemy.Balance.ToString("0"));
                    }
                    break;
            }
        }

        static Key KeyFor(SwingDir d) => d switch
        {
            SwingDir.FromBottom => Key.S,
            SwingDir.FromScreenRight => Key.D,
            SwingDir.FromScreenLeft => Key.A,
            _ => Key.W
        };

        InputSettings.BackgroundBehavior oldBackground;
        InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        bool changedInput;

        void OnDestroy()
        {
            if (!changedInput) return;
            InputSystem.settings.backgroundBehavior = oldBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
        }

        static string UnityEditorPath(Object o)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.GetAssetPath(o);
#else
            return null;
#endif
        }

        static void Press(params Key[] keys)
        {
            if (Keyboard.current == null) return;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        }

        void Note(string line)
        {
            Log += $"[{Time.time:0.00}] {line}\n";
            Debug.Log("[DuelBot] " + line);
        }

        void Pause(string tag)
        {
            if (paused.Contains(tag)) return;
            foreach (var p in pauseOn.Split(','))
                if (p.Trim() == tag) { paused.Add(tag); Debug.Break(); Note("paused at " + tag); return; }
        }
    }
}
