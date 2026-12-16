using Unity.Cinemachine;
using UnityEngine;

namespace ThirteenthNight.Feel
{
    // Sparks and camera kicks. Lives on one scene object that holds a spark ParticleSystem
    // and a Cinemachine Impulse source (cameras listen through CinemachineImpulseListener).
    // Statics are checked for destroyed objects (Unity null) on use, so they survive play-mode restarts safely.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class Fx : MonoBehaviour
    {
        [SerializeField] ParticleSystem sparks;
        [SerializeField] CinemachineImpulseSource impulse;

        static Fx instance;

        void Awake() => instance = this;

        public static void Sparks(Vector3 position, Color color, int count, float speed = 7f)
        {
            if (instance == null || instance.sparks == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                startColor = color,
                applyShapeToPosition = true
            };
            for (int i = 0; i < count; i++)
            {
                p.velocity = Random.onUnitSphere * speed * Random.Range(0.5f, 1f) + Vector3.up * 1.5f;
                p.startSize = Random.Range(0.04f, 0.09f);
                p.startLifetime = Random.Range(0.15f, 0.35f);
                instance.sparks.Emit(p, 1);
            }
        }

        public static void Kick(float force)
        {
            if (instance == null || instance.impulse == null) return;
            instance.impulse.GenerateImpulseWithForce(force);
        }
    }
}
