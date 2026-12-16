using UnityEngine;

namespace ThirteenthNight.Feel
{
    // The one owner of Time.timeScale, so hit-stops and slow-motion never fight.
    // Statics are checked for destroyed objects (Unity null) on use, so they survive play-mode restarts safely.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HitStop : MonoBehaviour
    {
        const float FrozenScale = 0.05f;
        static HitStop instance;

        float stopUntil;
        float slowUntil;
        float slowScale = 1f;

        static HitStop Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject("HitStop").AddComponent<HitStop>();
                    Time.timeScale = 1f;
                }
                return instance;
            }
        }

        // Near-freeze for `seconds` of real time. Stronger hits pass longer durations.
        public static void Freeze(float seconds)
        {
            var i = Instance;
            i.stopUntil = Mathf.Max(i.stopUntil, Time.unscaledTime + seconds);
        }

        public static void Slow(float scale, float seconds)
        {
            var i = Instance;
            i.slowScale = scale;
            i.slowUntil = Mathf.Max(i.slowUntil, Time.unscaledTime + seconds);
        }

        public static void Clear()
        {
            if (instance != null) { instance.stopUntil = 0f; instance.slowUntil = 0f; }
            Time.timeScale = 1f;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            float s = 1f;
            if (now < slowUntil) s = slowScale;
            if (now < stopUntil) s = FrozenScale;
            Time.timeScale = s;
        }

        void OnDestroy()
        {
            if (instance == this) Time.timeScale = 1f;
        }
    }
}
