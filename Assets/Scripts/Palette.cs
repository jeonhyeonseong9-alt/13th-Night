using UnityEngine;

namespace ThirteenthNight
{
    // Art bible (single source of every color in the project).
    // Style: HD-2D night market. Pixel sprites stand in a dark, low-saturation 3D diorama;
    //        characters and attack cues are the brightest things in frame.
    // Mood:  just after rain. A dim cool moon from upper left; neon signs are the real light;
    //        the wet floor catches their highlights.
    // Rule:  yellow (clash) and red (no-clash, later) are reserved for combat cues.
    //        Never use them in the environment, so the cues always read.
    public static class Palette
    {
        public static readonly Color Floor = Hex("#2A2E38");          // wet asphalt
        public static readonly Color Walls = Hex("#323849");          // night concrete
        public static readonly Color HeroPrimary = Hex("#D8D2C4");    // pale trench coat
        public static readonly Color HeroSecondary = Hex("#2E3A55");  // navy scarf, trousers
        public static readonly Color Props = Hex("#3A3540");          // rusted metal
        public static readonly Color Shadow = Hex("#0F1118");         // deep blue-black
        public static readonly Color Accent = Hex("#2FE3D0");         // neon cyan (zone color)

        // Light and atmosphere, derived from the roles above.
        public static readonly Color Moon = Hex("#9FB4D9");
        public static readonly Color AmbientSky = Hex("#3A4C78");
        public static readonly Color AmbientEquator = Hex("#272D40");
        public static readonly Color AmbientGround = Hex("#12141C");
        public static readonly Color Fog = Hex("#1A2032");

        // Pixel-art detail tones for the hero placeholder.
        public static readonly Color Skin = Hex("#E9B99A");
        public static readonly Color Hair = Hex("#1B1F2B");
        public static readonly Color Blade = Hex("#B9C4D6");
        public static readonly Color Outline = Hex("#0B0D14");

        // Enemy placeholder (street enforcer): muted mauve so it stays bright but never reads as a red cue.
        public static readonly Color EnemyPrimary = Hex("#A8788A");
        public static readonly Color EnemySecondary = Hex("#3E3346");
        public static readonly Color EnemyMask = Hex("#8D96A8");

        // Yellow means "clash": the enemy's attack glint AND the clash-only part of the balance bar.
        // Never use it anywhere else, so it always reads as "answer this with a clash".
        public static readonly Color CueClash = Hex("#FFD23F");
        // Red stays reserved for a future no-clash (dodge-only) attack.
        public static readonly Color CueNoClash = Hex("#FF3B3B");

        // HUD
        public static readonly Color BalanceBlue = Hex("#3D8BFF");
        public static readonly Color HitFlash = Hex("#FFFFFF");
        public static readonly Color HudText = Hex("#E6E1D6");

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
