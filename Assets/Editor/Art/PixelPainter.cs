using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThirteenthNight.EditorTools.Art
{
    // A tone ramp derived from one mid color with pixel-art hue shifting:
    // lights lean warm (toward yellow-orange), shadows lean cool (toward blue-violet).
    public struct Ramp
    {
        public Color Hi, Lit, Mid, Dark, Line;

        public static Ramp Of(Color mid, float contrast = 1f)
        {
            Color.RGBToHSV(mid, out float h, out float s, out float v);
            return new Ramp
            {
                Hi = Tone(h, s, v, 0.05f * contrast, 0.80f, 0.20f * contrast),
                Lit = Tone(h, s, v, 0.025f * contrast, 0.92f, 0.10f * contrast),
                Mid = mid,
                Dark = Tone(h, s, v, -0.04f * contrast, 1.10f, -0.20f * contrast, true),
                Line = Tone(h, s, v, -0.07f * contrast, 1.18f, -0.48f * contrast, true),
            };
        }

        // warmShift > 0 moves the hue toward 0.11 (warm), < 0 toward 0.68 (cool).
        static Color Tone(float h, float s, float v, float shift, float sMul, float dv, bool scaleV = false)
        {
            float target = shift >= 0f ? 0.11f : 0.68f;
            float d = Mathf.Repeat(target - h + 0.5f, 1f) - 0.5f;
            float nh = Mathf.Repeat(h + Mathf.Clamp(d, -Mathf.Abs(shift), Mathf.Abs(shift)), 1f);
            float nv = scaleV ? v * (1f + dv) : v + dv;
            var c = Color.HSVToRGB(nh, Mathf.Clamp01(s * sMul), Mathf.Clamp01(nv));
            c.a = 1f;
            return c;
        }
    }

    // A shape on the pixel grid (y grows upward, like texture rows).
    public class Mask
    {
        public readonly int W, H;
        public readonly bool[] On;
        public Mask(int w, int h) { W = w; H = h; On = new bool[w * h]; }

        public bool this[int x, int y] => x >= 0 && y >= 0 && x < W && y < H && On[y * W + x];
        public void Set(int x, int y, bool v = true) { if (x >= 0 && y >= 0 && x < W && y < H) On[y * W + x] = v; }

        public Mask Rect(int x0, int y0, int x1, int y1)
        {
            for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++) Set(x, y);
            return this;
        }

        public Mask Ellipse(float cx, float cy, float rx, float ry)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y);
                }
            return this;
        }

        // Filled polygon (even-odd rule), points in pixel units.
        public Mask Poly(params Vector2[] p)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    bool inside = false;
                    for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                        if ((p[i].y > py) != (p[j].y > py) &&
                            px < (p[j].x - p[i].x) * (py - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                            inside = !inside;
                    if (inside) Set(x, y);
                }
            return this;
        }

        // A thick stroke through the points with radius r (limbs, poles, beams).
        public Mask Capsule(float r, params Vector2[] pts)
        {
            for (int s = 0; s + 1 < pts.Length; s++)
            {
                var a = pts[s];
                var b = pts[s + 1];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        var q = new Vector2(x + 0.5f, y + 0.5f);
                        var ab = b - a;
                        float t = ab.sqrMagnitude < 1e-4f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                        if ((a + ab * t - q).sqrMagnitude <= r * r) Set(x, y);
                    }
            }
            return this;
        }

        public Mask Subtract(Mask o)
        {
            for (int i = 0; i < On.Length; i++) if (o.On[i]) On[i] = false;
            return this;
        }

        public Mask Intersect(Mask o)
        {
            for (int i = 0; i < On.Length; i++) On[i] &= o.On[i];
            return this;
        }
    }

    // A pixel canvas with cel-shaded part painting. Each part gets a darker border line,
    // a warm rim on its upper-left and a cool band on its lower-right, which is what makes
    // small pixel figures read as solid objects lit by the sun.
    public class PixelCanvas
    {
        public const string CharDir = "Assets/Art/Characters";
        public const string TownDir = "Assets/Art/Town";

        public readonly int W, H;
        public readonly Color[] Px;

        public PixelCanvas(int w, int h) { W = w; H = h; Px = new Color[w * h]; }

        public Mask NewMask() => new Mask(W, H);

        public Color Get(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? Px[y * W + x] : Color.clear;

        public void Set(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            Px[y * W + x] = c;
        }

        public void Fill(Color c) { for (int i = 0; i < Px.Length; i++) Px[i] = c; }

        public void Rect(int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++) Set(x, y, c);
        }

        public void Line(float x0, float y0, float x1, float y1, Color c)
        {
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : (float)i / steps;
                Set(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), c);
            }
        }

        // Paints a part. darkBand: width of the shadow band on the lower-right.
        public void Paint(Mask m, Ramp r, int darkBand = 2, bool outline = true, int litBand = 2)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!m[x, y]) continue;
                    Color c;
                    bool border = !m[x - 1, y] || !m[x + 1, y] || !m[x, y - 1] || !m[x, y + 1];
                    if (outline && border) c = r.Line;
                    else if (!m[x - 2, y] || !m[x, y + 2] || !m[x - 1, y + 1]) c = r.Hi;
                    else if (Out(m, x, y, darkBand, 1, -1)) c = r.Dark;
                    else if (Out(m, x, y, litBand + 1, -1, 1)) c = r.Lit;
                    else c = r.Mid;
                    Px[y * W + x] = c;
                }
        }

        // Paints a flat part with only a border (for small details).
        public void PaintFlat(Mask m, Color fill, Color line)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!m[x, y]) continue;
                    bool border = !m[x - 1, y] || !m[x + 1, y] || !m[x, y - 1] || !m[x, y + 1];
                    Px[y * W + x] = border ? line : fill;
                }
        }

        static bool Out(Mask m, int x, int y, int band, int sx, int sy)
        {
            for (int k = 1; k <= band; k++)
                if (!m[x + sx * k, y] || !m[x, y + sy * k]) return true;
            return false;
        }

        // Darkens existing pixels inside the mask (cast shadows, folds).
        public void Shade(Mask m, float amount, Color tint)
        {
            for (int i = 0; i < Px.Length; i++)
                if (m.On[i] && Px[i].a > 0f)
                {
                    var c = Color.Lerp(Px[i], tint, amount);
                    c.a = Px[i].a;
                    Px[i] = c;
                }
        }

        // Saves as PNG and imports it crisp. Tiling textures get Repeat and mipmaps.
        public Texture2D Save(string dir, string name, bool tile = false, bool mips = false)
        {
            Directory.CreateDirectory(dir);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(Px);
            tex.Apply();
            string path = dir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = mips;
            imp.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }

    public static class Px
    {
        public static Vector2 V(float x, float y) => new Vector2(x, y);

        // Deterministic hash noise in [0,1).
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        public static Color Vary(Color c, float amount, float n)
        {
            float k = 1f + (n - 0.5f) * 2f * amount;
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        }

        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
    }
}
