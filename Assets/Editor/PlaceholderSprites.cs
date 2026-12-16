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

        // Hero seen from behind (duel view): coat, hair, scarf tail, sword held low at the right.
        public static Texture2D HeroBack()
        {
            var c = new Canvas(32, 48);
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
            c.Rect(5, 21, 8, 29, coatShade);                  // left arm
            c.Rect(23, 21, 26, 29, coatShade);                // right arm
            c.Rect(23, 18, 26, 20, Palette.Skin);             // right hand
            c.Rect(24, 16, 25, 17, Palette.Props);            // hilt
            c.Line(25, 15, 29, 2, Palette.Blade);             // blade, held low
            return c.Save("hero_back");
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

        // Enemy facing the camera, idle guard: blade held diagonally across the body.
        public static Texture2D EnemyFront()
        {
            var c = new Canvas(40, 64);
            EnemyBody(c, true);
            var arm = Shade(Palette.EnemyPrimary, Palette.EnemySecondary, 0.4f);
            c.Rect(5, 24, 9, 34, arm);
            c.Rect(30, 24, 34, 34, arm);
            c.Rect(30, 21, 34, 23, Palette.EnemyMask);
            c.Line(32, 22, 37, 44, Palette.Blade);
            return c.Save("enemy_front");
        }

        // Enemy facing the camera with the blade raised high: the overhead wind-up (the tallest pose).
        public static Texture2D EnemyFrontOverhead()
        {
            var c = new Canvas(40, 64);
            EnemyBody(c, true);
            var arm = Shade(Palette.EnemyPrimary, Palette.EnemySecondary, 0.4f);
            c.Rect(10, 36, 14, 48, arm);                      // both arms up
            c.Rect(25, 36, 29, 48, arm);
            c.Rect(13, 48, 26, 50, Palette.EnemyMask);        // hands on the grip
            c.Line(19, 51, 19, 63, Palette.Blade);            // blade straight up
            return c.Save("enemy_front_overhead");
        }
    }
}
