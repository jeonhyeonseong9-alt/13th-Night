using UnityEngine;

namespace ThirteenthNight
{
    // Art bible (single source of every color in the project).
    // Style: HD-2D medieval fantasy with a touch of the early modern (iron street lamps, glass windows,
    //        hanging shop signs). Pixel sprites stand in a 3D diorama whose surfaces are pixel textures.
    // Mood:  a sunny late morning in a town square. Warm sun from the upper left (behind the camera's left),
    //        cool blue-grey shade, a light warm haze, shafts of light between the houses.
    // Shape: half-timbered houses (dark beams on cream plaster), jettied upper floors, steep blue slate
    //        and terracotta roofs, dormers, chimneys, green shutters, flower boxes, banners, a stone tower.
    // Rule:  the saturated yellow is reserved for the clash cue, and the bright glowing red for a later
    //        no-clash cue. Environment reds are deep wine and terracotta, golds are muted brass,
    //        flowers are pink, white and violet, so the cues always read.
    public static class Palette
    {
        // ---- Light and atmosphere ----
        public static readonly Color Sun = Hex("#FFE3B8");
        public static readonly Color AmbientSky = Hex("#A9C0DE");
        public static readonly Color AmbientEquator = Hex("#B9AE9C");
        public static readonly Color AmbientGround = Hex("#6E5E4C");
        public static readonly Color Fog = Hex("#D8D2C2");
        public static readonly Color Sky = Hex("#C9D9E8");
        public static readonly Color LightShaft = Hex("#FFE9C4");
        public static readonly Color Shadow = Hex("#1E1A22");     // deepest tone (UI back, blob shadows)
        public static readonly Color Outline = Hex("#241A1C");    // warm near-black for UI outlines

        // ---- Town materials ----
        public static readonly Color Plaster = Hex("#E8DCC0");
        public static readonly Color PlasterWarm = Hex("#EAD2A8");
        public static readonly Color Timber = Hex("#5A3A26");
        public static readonly Color StoneLight = Hex("#C9BBA0");
        public static readonly Color Stone = Hex("#A3967F");
        public static readonly Color StoneDark = Hex("#6F6555");
        public static readonly Color Cobble = Hex("#AFA28A");
        public static readonly Color Mortar = Hex("#5E5446");
        public static readonly Color RoofSlate = Hex("#4F7390");
        public static readonly Color RoofTerracotta = Hex("#A8613F");
        public static readonly Color Wood = Hex("#8A5E3B");
        public static readonly Color WoodDark = Hex("#5B3D28");
        public static readonly Color Iron = Hex("#3E3D45");
        public static readonly Color Brass = Hex("#A98B52");
        public static readonly Color Glass = Hex("#3F5770");
        public static readonly Color Shutter = Hex("#4E7A52");
        public static readonly Color ShutterBlue = Hex("#4A6A8E");
        public static readonly Color Leaf = Hex("#5E8A3C");
        public static readonly Color LeafDark = Hex("#3E6430");
        public static readonly Color Grass = Hex("#7A9A48");
        public static readonly Color Banner = Hex("#7E2633");       // deep wine, never the cue red
        public static readonly Color Cloth = Hex("#E9E1CC");
        public static readonly Color FlowerPink = Hex("#E88AA4");
        public static readonly Color FlowerWhite = Hex("#F4EEE2");
        public static readonly Color FlowerViolet = Hex("#9A7AC8");
        public static readonly Color Water = Hex("#6FA6C4");

        // ---- Hero: hero in a red cape ----
        public static readonly Color Cape = Hex("#B8323A");         // crimson cloth (matte, not the glowing cue red)
        public static readonly Color Steel = Hex("#A8B2BE");
        public static readonly Color Leather = Hex("#6B4630");
        public static readonly Color Tunic = Hex("#E2D6BC");
        public static readonly Color Trousers = Hex("#463B44");
        public static readonly Color HeroHair = Hex("#7A4A2A");
        public static readonly Color Skin = Hex("#F0C4A0");

        // ---- Enemy: royal guard knight ----
        public static readonly Color KnightSteel = Hex("#9AA3B0");
        public static readonly Color KnightTabard = Hex("#2F4C7E");
        public static readonly Color KnightTrim = Hex("#D9DCE2");
        public static readonly Color Chainmail = Hex("#7D838E");
        public static readonly Color Plume = Hex("#E9ECF2");
        public static readonly Color Visor = Hex("#1B1B24");

        // ---- Villagers ----
        public static readonly Color VillagerGreen = Hex("#5E7F4E");
        public static readonly Color VillagerBrown = Hex("#7A5638");
        public static readonly Color VillagerPlum = Hex("#6A4A66");
        public static readonly Color VillagerTeal = Hex("#3F7A7A");
        public static readonly Color VillagerOchre = Hex("#B0844A");
        public static readonly Color HairDark = Hex("#3A2A26");
        public static readonly Color HairGrey = Hex("#B8B4AE");
        public static readonly Color HairAuburn = Hex("#9A4E2E");

        // ---- Weapons ----
        public static readonly Color Blade = Hex("#C9D2DE");
        public static readonly Color Hilt = Hex("#4A3426");

        // ---- Combat cues ----
        // Yellow means "clash": the enemy's attack glint AND the clash-only part of the balance bar.
        public static readonly Color CueClash = Hex("#FFD23F");
        // Red stays reserved for a future no-clash (dodge-only) attack.
        public static readonly Color CueNoClash = Hex("#FF3B3B");

        // ---- HUD ----
        public static readonly Color BalanceBlue = Hex("#3D8BFF");
        public static readonly Color HitFlash = Hex("#FFFFFF");
        public static readonly Color HudText = Hex("#F2EBDD");
        public static readonly Color HudPanel = Hex("#3A2E2A");    // restart button

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
