using UnityEngine;
using UnityEngine.InputSystem;

namespace ThirteenthNight.Field
{
    // Octopath-style field movement: WASD moves left/right (X) and into/out of the screen (Z).
    public class HeroMover : MonoBehaviour
    {
        [SerializeField] float speedX = 4.5f;
        [SerializeField] float speedZ = 3.5f;
        [SerializeField] float accel = 30f;
        [SerializeField] Vector2 boundsX = new Vector2(-17f, 17f);
        [SerializeField] Vector2 boundsZ = new Vector2(-3f, 3.5f);
        [SerializeField] SpriteBillboard visual;

        Vector3 velocity;
        CharacterController controller;

        public Vector3 Velocity => velocity;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        // Movement is switched off during a duel; don't carry old momentum out of it.
        void OnDisable()
        {
            velocity = Vector3.zero;
        }

        void Update()
        {
            var kb = Keyboard.current;
            Vector2 input = Vector2.zero;
            if (kb != null)
            {
                if (kb.aKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed) input.x += 1f;
                if (kb.sKey.isPressed) input.y -= 1f;
                if (kb.wKey.isPressed) input.y += 1f;
            }
            if (input.sqrMagnitude > 1f) input.Normalize();

            var target = new Vector3(input.x * speedX, 0f, input.y * speedZ);
            velocity = Vector3.MoveTowards(velocity, target, accel * Time.deltaTime);

            var start = transform.position;
            var p = start + velocity * Time.deltaTime;
            p.x = Mathf.Clamp(p.x, boundsX.x, boundsX.y);
            p.z = Mathf.Clamp(p.z, boundsZ.x, boundsZ.y);
            var delta = p - start;
            delta.y = 0f;
            // Props block the hero; without a controller it simply slides through.
            if (controller != null) controller.Move(delta);
            else transform.position = start + delta;

            if (visual != null && Mathf.Abs(input.x) > 0.01f)
                visual.FaceRight = input.x > 0f;
        }
    }
}
