using UnityEngine;

namespace ThirteenthNight.Combat
{
    // Pixel coordinates (x from the left, y from the bottom) of the duel pose sprites.
    // The sprite generator draws the arms to these hands, and the blade pivots on them at runtime.
    public static class PoseLayout
    {
        // World size of one sprite pixel. Characters are about 2 m tall (64-76 px).
        public const float MetersPerPixel = 0.03f;

        public static readonly Vector2 HeroSize = new Vector2(48, 68);     // hero seen from behind
        public static readonly Vector2 EnemySize = new Vector2(56, 76);    // knight seen from the front

        // Index by (int)Pose: Guard, High, Low, Left, Right
        public static readonly Vector2[] HeroHands =
        {
            new Vector2(35, 26), new Vector2(24, 65), new Vector2(32, 13), new Vector2(5, 40), new Vector2(43, 40)
        };
        public static readonly Vector2 HeroShoulderL = new Vector2(15, 44);
        public static readonly Vector2 HeroShoulderR = new Vector2(33, 44);

        public static readonly Vector2[] EnemyHands =
        {
            new Vector2(28, 36), new Vector2(28, 73), new Vector2(28, 20), new Vector2(4, 56), new Vector2(52, 56)
        };
        public static readonly Vector2 EnemyShoulderL = new Vector2(15, 50);
        public static readonly Vector2 EnemyShoulderR = new Vector2(41, 50);
    }
}
