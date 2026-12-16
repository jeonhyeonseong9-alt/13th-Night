using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThirteenthNight.EditorTools
{
    // Draws the placeholder pixel sprites from code (palette colors only) and imports them crisp.
    // Hero: 32x48 px. Enemy: 40x64 px (room for the raised blade above its head).
    public static class PlaceholderSprites
    {
        public const string Dir = "Assets/Art/Placeholders";

        class Canvas
        {
            public readonly int W, H;
            public readonly Color[] Px;
            public Canvas(int w, int h) { W = w; H = h; Px = new Color[w * h]; }

            public void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < W && y >= 0 && y < H) Px[y * W + x] = c;
            }

            // A 2-pixel-thick straight stroke from (x0,y0) to (x1,y1).
            public void Line(int x0, int y0, int x1, int y1, Color c)
            {
                int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
                for (int i = 0; i <= steps; i++)
                {
                    float t = steps == 0 ? 0f : (float)i / steps;
                    int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                    Rect(x, y, x + 1, y, c);
                }
            }

            public Texture2D Save(string name)
            {
                // 1-pixel outline around the silhouette.
                var outlined = (Color[])Px.Clone();
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (Px[y * W + x].a > 0f) continue;
                        bool edge = (x > 0 && Px[y * W + x - 1].a > 0f) || (x < W - 1 && Px[y * W + x + 1].a > 0f)
                                 || (y > 0 && Px[(y - 1) * W + x].a > 0f) || (y < H - 1 && Px[(y + 1) * W + x].a > 0f);
                        if (edge) outlined[y * W + x] = Palette.Outline;
                    }

                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.SetPixels(outlined);
                tex.Apply();
                string path = Dir + "/" + name + ".png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Default;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }

        static Color Shade(Color a, Color b, float t) => Color.Lerp(a, b, t);

        // Hero seen from the side, facing right, single-edged sword lowered forward.
        public static Texture2D HeroSide()
        {
            var c = new Canvas(32, 48);
            var coatShade = Shade(Palette.HeroPrimary, Palette.HeroSecondary, 0.35f);
            c.Rect(12, 0, 14, 1, Palette.Outline);
            c.Rect(17, 0, 19, 1, Palette.Outline);
            c.Rect(12, 2, 14, 12, Palette.HeroSecondary);
            c.Rect(17, 2, 19, 12, Palette.HeroSecondary);
            c.Rect(9, 10, 22, 17, Palette.HeroPrimary);
            c.Rect(9, 10, 10, 17, coatShade);
            c.Rect(10, 18, 21, 30, Palette.HeroPrimary);
            c.Rect(10, 18, 11, 30, coatShade);
            c.Rect(10, 19, 21, 20, Palette.HeroSecondary);
            c.Rect(11, 29, 20, 32, Palette.HeroSecondary);
            c.Rect(7, 24, 10, 30, Palette.HeroSecondary);
            c.Rect(12, 33, 19, 40, Palette.Skin);
            c.Rect(11, 38, 20, 43, Palette.Hair);
            c.Rect(11, 33, 13, 39, Palette.Hair);
            c.Rect(19, 41, 21, 42, Palette.Hair);
            c.Rect(17, 36, 17, 37, Palette.Outline);
            c.Rect(20, 21, 22, 28, coatShade);
            c.Rect(21, 19, 23, 21, Palette.Skin);
            c.Rect(22, 20, 24, 22, Palette.Props);
            c.Line(24, 21, 30, 5, Palette.Blade);
            return c.Save("hero_side");
        }

        static void EnemyBody(Canvas c, bool front)
        {
            var coatShade = Shade(Palette.EnemyPrimary, Palette.EnemySecondary, 0.4f);
            c.Rect(12, 0, 16, 1, Palette.Outline);            // boots
            c.Rect(23, 0, 27, 1, Palette.Outline);
            c.Rect(13, 2, 16, 15, Palette.EnemySecondary);    // legs
            c.Rect(23, 2, 26, 15, Palette.EnemySecondary);
            c.Rect(10, 14, 29, 22, Palette.EnemyPrimary);     // coat skirt
            c.Rect(11, 23, 28, 36, Palette.EnemyPrimary);     // torso, broad shoulders
            c.Rect(9, 32, 30, 36, Palette.EnemyPrimary);
            c.Rect(11, 23, 13, 36, coatShade);
            c.Rect(11, 24, 28, 25, Palette.EnemySecondary);   // belt
            c.Rect(15, 37, 24, 46, Palette.EnemySecondary);   // hood
            if (front)
            {
                c.Rect(16, 38, 23, 44, Palette.EnemyMask);    // mask
                c.Rect(17, 41, 18, 41, Palette.Outline);      // eye slits
                c.Rect(21, 41, 22, 41, Palette.Outline);
            }
            else
            {
                c.Rect(20, 38, 23, 44, Palette.EnemyMask);    // mask in profile, facing right
                c.Rect(22, 41, 23, 41, Palette.Outline);
            }
        }

        // Enemy in profile for the field, facing right, blade resting low.
        public static Texture2D EnemySide()
        {
            var c = new Canvas(40, 64);
            EnemyBody(c, false);
            c.Rect(27, 22, 30, 31, Shade(Palette.EnemyPrimary, Palette.EnemySecondary, 0.4f)); // arm
            c.Rect(28, 20, 31, 22, Palette.EnemyMask);       // gauntlet
            c.Line(31, 21, 38, 4, Palette.Blade);
            return c.Save("enemy_side");
        }

        static readonly string[] PoseNames = { "guard", "high", "low", "left", "right" };

        static void Arm(Canvas c, Vector2 shoulder, Vector2 hand, Color sleeve)
        {
            c.Line((int)shoulder.x - 1, (int)shoulder.y, (int)hand.x - 1, (int)hand.y, sleeve);
            c.Line((int)shoulder.x, (int)shoulder.y - 1, (int)hand.x, (int)hand.y - 1, sleeve);
        }

        // Hero seen from behind (duel view), no blade: the blade is a separate swinging sprite.
        static void HeroBackBody(Canvas c)
        {
            var coatShade = Shade(Palette.HeroPrimary, Palette.HeroSecondary, 0.35f);
            c.Rect(11, 0, 14, 1, Palette.Outline);
            c.Rect(17, 0, 20, 1, Palette.Outline);
            c.Rect(11, 2, 14, 12, Palette.HeroSecondary);
            c.Rect(17, 2, 20, 12, Palette.HeroSecondary);
            c.Rect(8, 10, 23, 17, Palette.HeroPrimary);       // coat tail
            c.Rect(15, 10, 16, 17, coatShade);                // back vent
            c.Rect(9, 18, 22, 30, Palette.HeroPrimary);       // back
            c.Rect(9, 18, 10, 30, coatShade);
            c.Rect(9, 19, 22, 20, Palette.HeroSecondary);     // belt
            c.Rect(10, 29, 21, 32, Palette.HeroSecondary);    // scarf
            c.Rect(14, 22, 17, 29, Palette.HeroSecondary);    // scarf tail down the back
            c.Rect(11, 33, 20, 43, Palette.Hair);             // back of the head
            c.Rect(10, 35, 10, 38, Palette.Skin);             // ears
            c.Rect(21, 35, 21, 38, Palette.Skin);
        }

        public static Texture2D[] HeroBackPoses()
        {
            var sleeve = Shade(Palette.HeroPrimary, Palette.HeroSecondary, 0.35f);
            var result = new Texture2D[5];
            for (int p = 0; p < 5; p++)
            {
                var c = new Canvas(32, 48);
                HeroBackBody(c);
                var hand = Combat.PoseLayout.HeroHands[p];
                // In the guard pose only the sword arm shows; otherwise both hands hold the grip.
                if (p != 0) Arm(c, Combat.PoseLayout.HeroShoulderL, hand, sleeve);
                Arm(c, Combat.PoseLayout.HeroShoulderR, hand, sleeve);
                c.Rect((int)hand.x - 1, (int)hand.y - 1, (int)hand.x + 1, (int)hand.y + 1, Palette.Skin);
                result[p] = c.Save("hero_back_" + PoseNames[p]);
            }
            return result;
        }

        public static Texture2D[] EnemyFrontPoses()
        {
            var sleeve = Shade(Palette.EnemyPrimary, Palette.EnemySecondary, 0.4f);
            var result = new Texture2D[5];
            for (int p = 0; p < 5; p++)
            {
                var c = new Canvas(40, 64);
                EnemyBody(c, true);
                var hand = Combat.PoseLayout.EnemyHands[p];
                Arm(c, Combat.PoseLayout.EnemyShoulderL, hand, sleeve);
                Arm(c, Combat.PoseLayout.EnemyShoulderR, hand, sleeve);
                c.Rect((int)hand.x - 2, (int)hand.y - 1, (int)hand.x + 2, (int)hand.y + 1, Palette.EnemyMask); // gauntlets
                result[p] = c.Save("enemy_front_" + PoseNames[p]);
            }
            return result;
        }

        // The blade alone, pointing up from the hilt at the bottom (4 x 30 px).
        public static Texture2D Blade()
        {
            var c = new Canvas(4, 30);
            c.Rect(0, 0, 3, 3, Palette.Props);                // grip
            c.Rect(0, 4, 3, 4, Palette.EnemyMask);            // guard
            c.Rect(1, 5, 2, 28, Palette.Blade);               // single-edged blade
            c.Rect(1, 5, 1, 27, Shade(Palette.Blade, Palette.HudText, 0.5f)); // edge highlight
            c.Rect(2, 29, 2, 29, Palette.Blade);              // tip
            return c.Save("blade");
        }
    }
}
