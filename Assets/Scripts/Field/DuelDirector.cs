using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThirteenthNight.Field
{
    // Switches between the field and a duel.
    // Field: the hero walks freely in the oblique quarter view.
    // Duel:  positions are fixed (like a turn-based battle stage). The two fighters line up
    //        along the depth axis, the hero with their back to the camera and the enemy facing it,
    //        and the duel camera frames the enemy's whole body so every swing direction reads.
    public class DuelDirector : MonoBehaviour
    {
        [SerializeField] HeroMover hero;
        [SerializeField] SpriteBillboard heroSprite;
        [SerializeField] Transform enemy;
        [SerializeField] SpriteBillboard enemySprite;
        [SerializeField] CinemachineCamera duelCam;
        [SerializeField] DofFocus dofFocus;

        [Header("Engage")]
        [SerializeField] float engageDistance = 2.6f;
        [SerializeField] float rearmDistance = 5f;

        [Header("Duel stage")]
        // The hero stands off to the left so it never covers the enemy's swing arcs.
        [SerializeField] float heroZ = -1.6f;
        [SerializeField] float heroLateral = -1.3f;
        [SerializeField] float enemyZ = 1.4f;
        [SerializeField] float enemyLateral = 0.6f;
        [SerializeField] float lineUpTime = 0.45f;
        // From the enemy's duel spot: well back and raised, so the enemy's whole body,
        // raised blade and side arcs fit in frame with the hero small at the lower left.
        [SerializeField] Vector3 cameraOffset = new Vector3(0.4f, 5.0f, -11f);
        [SerializeField] float lookHeight = 1.4f;

        public bool InDuel { get; private set; }

        bool armed = true;
        Vector3 enemyHome;
        CharacterController heroController;

        void Start()
        {
            enemyHome = enemy.position;
            heroController = hero.GetComponent<CharacterController>();
            duelCam.gameObject.SetActive(false);
        }

        void Update()
        {
            var h = hero.transform.position;
            var e = enemy.position;
            float dx = Mathf.Abs(h.x - e.x), dz = Mathf.Abs(h.z - e.z);

            if (!InDuel)
            {
                enemySprite.FaceRight = h.x > e.x;
                if (!armed && (dx > rearmDistance || dz > rearmDistance)) armed = true;
                if (armed && dx < engageDistance && dz < 2f) StartCoroutine(Enter());
            }
            else
            {
                // Temporary until combat exists: Esc leaves the duel.
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame) Exit();
            }
        }

        public IEnumerator Enter()
        {
            InDuel = true;
            armed = false;
            hero.enabled = false;
            if (heroController != null) heroController.enabled = false;

            float cx = (hero.transform.position.x + enemy.position.x) * 0.5f;
            var heroSpot = new Vector3(cx + heroLateral, 0f, heroZ);
            var enemySpot = new Vector3(cx + enemyLateral, 0f, enemyZ);

            // Place the duel camera behind and above both fighters, aimed at the enemy's chest.
            var camPos = enemySpot + cameraOffset;
            var look = new Vector3(enemySpot.x, lookHeight, enemyZ);
            duelCam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(look - camPos));
            duelCam.gameObject.SetActive(true);

            heroSprite.SetView(SpriteView.Back);
            enemySprite.SetView(SpriteView.Front);
            if (dofFocus != null) dofFocus.Target = enemy;

            var h0 = hero.transform.position;
            var e0 = enemy.position;
            for (float t = 0f; t < lineUpTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / lineUpTime);
                hero.transform.position = Vector3.Lerp(h0, heroSpot, k);
                enemy.position = Vector3.Lerp(e0, enemySpot, k);
                yield return null;
            }
            hero.transform.position = heroSpot;
            enemy.position = enemySpot;
        }

        public void Exit()
        {
            StopAllCoroutines();
            InDuel = false;
            duelCam.gameObject.SetActive(false);
            heroSprite.SetView(SpriteView.Side);
            enemySprite.SetView(SpriteView.Side);
            if (dofFocus != null) dofFocus.Target = hero.transform;
            enemy.position = enemyHome;
            if (heroController != null) heroController.enabled = true;
            hero.enabled = true;
        }
    }
}
