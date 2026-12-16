using UnityEngine;

namespace ThirteenthNight.Combat
{
    // Pixel coordinates (x from the left, y from the bottom) of the duel pose sprites.
    // The sprite generator draws the arms to these hands, and the blade pivots on them at runtime.
    public static class PoseLayout
    {
        public const float MetersPerPixel = 0.045f;

        public static readonly Vector2 HeroSize = new Vector2(32, 48);     // hero seen from behind
        public static readonly Vector2 EnemySize = new Vector2(40, 64);    // enemy seen from the front

        // Index by (int)Pose: Guard, High, Low, Left, Right
        public static readonly Vector2[] HeroHands =
        {
            new Vector2(24, 19), new Vector2(16, 46), new Vector2(22, 12), new Vector2(3, 31), new Vector2(29, 31)
        };
        public static readonly Vector2 HeroShoulderL = new Vector2(9, 30);
        public static readonly Vector2 HeroShoulderR = new Vector2(22, 30);

        public static readonly Vector2[] EnemyHands =
        {
            new Vector2(20, 28), new Vector2(20, 53), new Vector2(20, 16), new Vector2(4, 39), new Vector2(35, 39)
        };
        public static readonly Vector2 EnemyShoulderL = new Vector2(11, 35);
        public static readonly Vector2 EnemyShoulderR = new Vector2(28, 35);
    }
}
