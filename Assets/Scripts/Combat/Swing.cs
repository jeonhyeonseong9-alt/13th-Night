using UnityEngine;

namespace ThirteenthNight.Combat
{
    // Where a swing STARTS, as seen on screen in the duel view.
    public enum SwingDir { None, FromTop, FromBottom, FromScreenLeft, FromScreenRight }

    // Hand positions the pixel poses are drawn with.
    public enum Pose { Guard, High, Low, Left, Right }

    public static class Swing
    {
        // A clash happens when both blades start from opposite sides and meet in the middle.
        public static SwingDir Opposite(SwingDir d) => d switch
        {
            SwingDir.FromTop => SwingDir.FromBottom,
            SwingDir.FromBottom => SwingDir.FromTop,
            SwingDir.FromScreenLeft => SwingDir.FromScreenRight,
            SwingDir.FromScreenRight => SwingDir.FromScreenLeft,
            _ => SwingDir.None
        };

        // Blade direction (screen plane, unit-ish) at the start and the end of a swing.
        public static Vector2 StartVec(SwingDir d) => d switch
        {
            SwingDir.FromTop => new Vector2(0.15f, 1f),
            SwingDir.FromBottom => new Vector2(0.15f, -1f),
            SwingDir.FromScreenLeft => new Vector2(-1f, 0.3f),
            SwingDir.FromScreenRight => new Vector2(1f, 0.3f),
            _ => GuardVec
        };

        public static Vector2 EndVec(SwingDir d) => d switch
        {
            SwingDir.FromTop => new Vector2(-0.1f, -1f),
            SwingDir.FromBottom => new Vector2(-0.1f, 1f),
            SwingDir.FromScreenLeft => new Vector2(1f, -0.35f),
            SwingDir.FromScreenRight => new Vector2(-1f, -0.35f),
            _ => GuardVec
        };

        public static Pose StartPose(SwingDir d) => d switch
        {
            SwingDir.FromTop => Pose.High,
            SwingDir.FromBottom => Pose.Low,
            SwingDir.FromScreenLeft => Pose.Left,
            SwingDir.FromScreenRight => Pose.Right,
            _ => Pose.Guard
        };

        public static Pose EndPose(SwingDir d) => d switch
        {
            SwingDir.FromTop => Pose.Low,
            SwingDir.FromBottom => Pose.High,
            SwingDir.FromScreenLeft => Pose.Right,
            SwingDir.FromScreenRight => Pose.Left,
            _ => Pose.Guard
        };

        public static readonly Vector2 GuardVec = new Vector2(0.45f, 0.9f);
    }
}
