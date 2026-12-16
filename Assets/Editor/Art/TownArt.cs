using System.Collections.Generic;
using UnityEngine;
using static ThirteenthNight.EditorTools.Art.Px;

namespace ThirteenthNight.EditorTools.Art
{
    // Pixel textures for the town, drawn from code at 20 texels per metre (characters are ~33 px/m,
    // so the town reads a little coarser, like a painted diorama).
    public static class TownArt
    {
        public const int PPM = 20;
        static string Dir => PixelCanvas.TownDir;

        // ------------------------------------------------------------------ tiling surfaces

        // Rounded cobblestones (Voronoi cells with mortar gaps), tiles every 4.8 m.
        public static Texture2D Cobble()
        {
            const int S = 96, G = 12;
            var c = new PixelCanvas(S, S);
            var pts = new Vector2[G * G];
            var tint = new float[G * G];
            float cell = (float)S / G;
            for (int gy = 0; gy < G; gy++)
                for (int gx = 0; gx < G; gx++)
                {
                    int i = gy * G + gx;
                    pts[i] = new Vector2((gx + 0.2f + Hash(gx, gy, 1) * 0.6f) * cell, (gy + 0.2f + Hash(gx, gy, 2) * 0.6f) * cell);
                    tint[i] = Hash(gx, gy, 3);
                }
            var baseR = Ramp.Of(Palette.Cobble);
            var warm = Ramp.Of(Color.Lerp(Palette.Cobble, Palette.PlasterWarm, 0.2f));
            var cool = Ramp.Of(Color.Lerp(Palette.Cobble, Palette.StoneDark, 0.15f));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d1 = 1e9f, d2 = 1e9f; int best = 0; Vector2 bestP = default;
                    int gx0 = (int)(x / cell), gy0 = (int)(y / cell);
                    for (int oy = -2; oy <= 2; oy++)
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            int gx = (gx0 + ox + G) % G, gy = (gy0 + oy + G) % G;
                            var p = pts[gy * G + gx] + new Vector2(Mathf.Floor((float)(gx0 + ox) / G) * S, Mathf.Floor((float)(gy0 + oy) / G) * S);
                            float d = (p - new Vector2(x + 0.5f, y + 0.5f)).sqrMagnitude;
                            if (d < d1) { d2 = d1; d1 = d; best = gy * G + gx; bestP = p; }
                            else if (d < d2) d2 = d;
                        }
                    float edge = Mathf.Sqrt(d2) - Mathf.Sqrt(d1);
                    var r = tint[best] < 0.3f ? warm : tint[best] > 0.75f ? cool : baseR;
                    Color col;
                    if (edge < 1.1f) col = Color.Lerp(Palette.Mortar, Palette.Cobble, 0.3f);
                    else
                    {
                        var rel = (new Vector2(x + 0.5f, y + 0.5f) - bestP).normalized;
                        float lit = Vector2.Dot(rel, new Vector2(-0.6f, 0.8f));
                        if (edge < 2.2f) col = lit > 0.45f ? r.Lit : lit < -0.45f ? Color.Lerp(r.Dark, r.Mid, 0.4f) : r.Mid;
                        else col = Hash(x, y, 9) < 0.08f ? r.Lit : r.Mid;
                    }
                    c.Set(x, y, col);
                }
            return c.Save(Dir, "cobble", tile: true, mips: true);
        }

        // Large dressed stone slabs (terraces, steps, the fountain rim), tiles every 3.2 m.
        public static Texture2D Slabs()
        {
            const int S = 64;
            var c = new PixelCanvas(S, S);
            Blocks(c, 16, 10, Palette.StoneLight, 21, true);
            return c.Save(Dir, "slabs", tile: true, mips: true);
        }

        // Rough castle stone blocks, tiles every 3.2 m.
        public static Texture2D StoneWall()
        {
            const int S = 64;
            var c = new PixelCanvas(S, S);
            Blocks(c, 12, 8, Palette.Stone, 31, false);
            return c.Save(Dir, "stonewall", tile: true, mips: true);
        }

        static void Blocks(PixelCanvas c, int bw, int bh, Color stone, int seed, bool flat)
        {
            var mortar = Ramp.Of(Palette.Mortar).Mid;
            for (int y = 0; y < c.H; y++)
            {
                int row = y / bh, ly = y % bh;
                int off = (row % 2) * (bw / 2) + (int)(Hash(row, 0, seed) * 3);
                for (int x = 0; x < c.W; x++)
                {
                    int lx = (x + off) % bw;
                    int col = (x + off) / bw;
                    var r = Ramp.Of(Vary(stone, 0.07f, Hash(col, row, seed)));
                    Color px;
                    if (ly == 0 || lx == 0) px = mortar;
                    else if (ly == bh - 1 || lx == 1) px = r.Hi;
                    else if (ly == 1 || lx == bw - 1) px = r.Dark;
                    else px = Hash(x, y, seed + 5) < (flat ? 0.05f : 0.14f) ? (Hash(x, y, seed + 6) < 0.5f ? r.Lit : r.Dark) : r.Mid;
                    c.Set(x, y, px);
                }
            }
        }

        // Cream plaster with faint mottling, tiles every 1.6 m.
        public static Texture2D Plaster(string name, Color baseColor)
        {
            var c = new PixelCanvas(32, 32);
            var r = Ramp.Of(baseColor, 0.4f);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float n = Hash(x / 3, y / 3, 41) * 0.6f + Hash(x, y, 42) * 0.4f;
                    c.Set(x, y, n > 0.82f ? r.Lit : n < 0.12f ? r.Dark : r.Mid);
                }
            return c.Save(Dir, name, tile: true, mips: true);
        }

        // Roof tiles in overlapping rows (slate or terracotta), tiles every 1.6 m.
        public static Texture2D RoofTiles(string name, Color tileColor, bool round)
        {
            var c = new PixelCanvas(32, 32);
            const int rowH = 6, tileW = 6;
            for (int y = 0; y < 32; y++)
            {
                int row = y / rowH, ly = y % rowH;
                int off = (row % 2) * (tileW / 2);
                for (int x = 0; x < 32; x++)
                {
                    int lx = (x + off) % tileW, col = (x + off) / tileW;
                    var r = Ramp.Of(Vary(tileColor, 0.09f, Hash(col, row, 7)));
                    Color px;
                    bool bottomEdge = ly == 0 || (round && ly == 1 && (lx == 0 || lx == tileW - 1));
                    if (bottomEdge) px = r.Line;
                    else if (lx == 0) px = r.Dark;
                    else if (ly == 1 || (round && ly == 2 && lx > 1 && lx < tileW - 1)) px = r.Hi;
                    else if (ly == rowH - 1) px = r.Dark;   // shadow under the row above
                    else px = lx == tileW - 1 ? r.Dark : r.Mid;
                    c.Set(x, y, px);
                }
            }
            return c.Save(Dir, name, tile: true, mips: true);
        }

        // Vertical wooden planks with grain and nails, tiles every 1.6 m.
        public static Texture2D Planks(string name, Color wood)
        {
            var c = new PixelCanvas(32, 32);
            for (int x = 0; x < 32; x++)
            {
                int plank = x / 6, lx = x % 6;
                var r = Ramp.Of(Vary(wood, 0.08f, Hash(plank, 0, 51)));
                for (int y = 0; y < 32; y++)
                {
                    Color px = lx == 0 ? r.Line : lx == 1 ? r.Lit : lx == 5 ? r.Dark : r.Mid;
                    if (lx > 1 && lx < 5 && Hash(plank, y / 4, 52) < 0.18f && (y % 4 == 0)) px = r.Dark;   // grain
                    if ((y == 3 || y == 28) && lx == 3) px = Palette.Iron;                                 // nails
                    c.Set(x, y, px);
                }
            }
            return c.Save(Dir, name, tile: true, mips: true);
        }

        public static Texture2D Water()
        {
            var c = new PixelCanvas(32, 32);
            var r = Ramp.Of(Palette.Water);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float w = Mathf.Sin((x + y * 0.5f) * 0.6f) + Mathf.Sin((x * 0.4f - y) * 0.5f);
                    c.Set(x, y, w > 1.4f ? r.Hi : w > 0.8f ? r.Lit : w < -1.2f ? r.Dark : r.Mid);
                }
            return c.Save(Dir, "water", tile: true, mips: true);
        }

        // ------------------------------------------------------------------ facades

        public enum Floor { Ground, Upper }

        public class Facade
        {
            public float Width, Height;
            public bool Timber = true;          // half-timbered (dark beams on plaster)
            public bool Stone;                  // dressed stone instead of plaster
            public int Floors = 1;              // upper part: number of storeys in this texture
            public int Windows = 2;             // per storey
            public float DoorAt = -1f;          // ground: door centre as a fraction of the width (-1 = none)
            public bool ShopWindow;             // ground: a wide display window
            public Color Shutter = Palette.Shutter;
            public Color Plaster = Palette.Plaster;
            public int Seed;
            // Filled in by the painter (metres, from the bottom-left of the facade):
            public readonly List<Rect> WindowRects = new List<Rect>();
            public Rect DoorRect, ShopRect;
        }

        public static Texture2D GroundFacade(Facade f, string name)
        {
            int w = Mathf.RoundToInt(f.Width * PPM), h = Mathf.RoundToInt(f.Height * PPM);
            var c = new PixelCanvas(w, h);
            if (f.Stone) Wall(c, Palette.Stone, f.Seed);
            else
            {
                PlasterFill(c, f.Plaster, f.Seed);
                var plinth = new PixelCanvas(w, 8);
                Blocks(plinth, 12, 8, Palette.StoneDark, f.Seed, false);
                for (int y = 0; y < 8; y++) for (int x = 0; x < w; x++) c.Set(x, y, plinth.Get(x, y));
                if (f.Timber)
                {
                    Beam(c, 0, 0, 3, h - 1); Beam(c, w - 4, 0, w - 1, h - 1);
                    Beam(c, 0, h - 4, w - 1, h - 1);
                }
            }

            // Layout: a door, an optional shop window, the rest windows.
            var slots = new List<(int x0, int x1, string kind)>();
            int doorW = 26, winW = 20, shopW = 44;
            if (f.DoorAt >= 0f)
            {
                int dx = Mathf.Clamp(Mathf.RoundToInt(f.DoorAt * w) - doorW / 2, 6, w - doorW - 6);
                slots.Add((dx, dx + doorW, "door"));
            }
            if (f.ShopWindow)
            {
                int sx = f.DoorAt < 0.5f ? w - shopW - 8 : 8;
                slots.Add((sx, sx + shopW, "shop"));
            }
            // Fill remaining space with windows.
            for (int i = 0; i < f.Windows; i++)
            {
                float t = (i + 0.5f) / f.Windows;
                int wx = Mathf.RoundToInt(t * w) - winW / 2;
                bool clash = false;
                foreach (var s in slots) if (wx < s.x1 + 10 && wx + winW > s.x0 - 10) clash = true;
                if (!clash && wx > 6 && wx + winW < w - 6) slots.Add((wx, wx + winW, "win"));
            }
            foreach (var s in slots)
            {
                if (s.kind == "door") { Door(c, s.x0, 4, doorW, 46, f.Stone); f.DoorRect = MRect(s.x0, 4, doorW, 46); }
                else if (s.kind == "shop") { ShopWindow(c, s.x0, 14, shopW, 28); f.ShopRect = MRect(s.x0, 14, shopW, 28); }
                else
                {
                    Window(c, s.x0 + 4, 20, winW - 8, 24, f.Shutter, f.Stone || !f.Timber);
                    f.WindowRects.Add(MRect(s.x0 + 4, 20, winW - 8, 24));
                }
            }
            return c.Save(Dir, name, mips: true);
        }

        public static Texture2D UpperFacade(Facade f, string name)
        {
            int w = Mathf.RoundToInt(f.Width * PPM), h = Mathf.RoundToInt(f.Height * PPM);
            var c = new PixelCanvas(w, h);
            if (f.Stone) Wall(c, Palette.StoneLight, f.Seed);
            else PlasterFill(c, f.Plaster, f.Seed);
            int storeyH = h / Mathf.Max(1, f.Floors);
            for (int s = 0; s < f.Floors; s++)
            {
                int y0 = s * storeyH, y1 = (s == f.Floors - 1) ? h - 1 : y0 + storeyH - 1;
                var posts = new List<int> { 0 };
                var windows = new List<int>();
                for (int i = 0; i < f.Windows; i++)
                {
                    float t = (i + 0.5f) / f.Windows;
                    int wx = Mathf.RoundToInt(t * w);
                    windows.Add(wx);
                }
                int winW = 18, winH = 24, sill = y0 + 12;
                if (f.Timber && !f.Stone)
                {
                    // Frame: sill beam with joist ends (the jetty), top plate, corner posts, posts by each window.
                    Beam(c, 0, y0, w - 1, y0 + 3);
                    for (int jx = 3; jx < w - 3; jx += 12) c.Rect(jx, y0, jx + 2, y0 + 2, Ramp.Of(Palette.Timber).Line);
                    Beam(c, 0, y1 - 3, w - 1, y1);
                    foreach (var wx in windows) { posts.Add(wx - winW / 2 - 10); posts.Add(wx + winW / 2 + 7); }
                    posts.Add(w - 4);
                    posts.Sort();
                    foreach (var px in posts) Beam(c, px, y0, px + 3, y1);
                    // Braces in the panels between posts: crosses in wide panels, single diagonals otherwise.
                    for (int i = 0; i + 1 < posts.Count; i++)
                    {
                        int a = posts[i] + 4, b = posts[i + 1] - 1;
                        if (b - a < 6) continue;
                        bool isWindowPanel = false;
                        foreach (var wx in windows) if (wx > a && wx < b) isWindowPanel = true;
                        if (isWindowPanel)
                        {
                            // Short braces under the window (a "parapet" pattern).
                            Diagonal(c, a, y0 + 4, (a + b) / 2, sill - 2);
                            Diagonal(c, b, y0 + 4, (a + b) / 2, sill - 2);
                            Beam(c, a, sill - 3, b, sill - 1);
                        }
                        else if (b - a > 14) { Diagonal(c, a, y0 + 4, b, y1 - 4); Diagonal(c, b, y0 + 4, a, y1 - 4); }
                        else Diagonal(c, (i % 2 == 0) ? a : b, y0 + 4, (i % 2 == 0) ? b : a, y1 - 4);
                    }
                }
                else if (!f.Stone)
                {
                    Beam(c, 0, y0, w - 1, y0 + 2);
                }
                foreach (var wx in windows)
                {
                    Window(c, wx - winW / 2, sill, winW, winH, f.Shutter, f.Stone || !f.Timber);
                    f.WindowRects.Add(MRect(wx - winW / 2, sill, winW, winH));
                }
            }
            return c.Save(Dir, name, mips: true);
        }

        // The triangular gable end (only the triangle part of the texture is shown by the mesh).
        public static Texture2D Gable(string name, float width, float height, bool timber, Color plaster, Color shutter, bool window)
        {
            int w = Mathf.RoundToInt(width * PPM), h = Mathf.RoundToInt(height * PPM);
            var c = new PixelCanvas(w, h);
            PlasterFill(c, plaster, w);
            int cx = w / 2;
            if (timber)
            {
                Beam(c, 0, 0, w - 1, 3);
                int collar = h / 3;
                Beam(c, 0, collar, w - 1, collar + 3);
                Beam(c, cx - 2, 0, cx + 1, h - 1);
                Diagonal(c, cx - w / 4, 4, cx - 2, collar);
                Diagonal(c, cx + w / 4, 4, cx + 2, collar);
                Diagonal(c, cx - w / 5, collar + 4, cx - 2, h * 2 / 3);
                Diagonal(c, cx + w / 5, collar + 4, cx + 2, h * 2 / 3);
            }
            if (window)
            {
                int ww = 12, wh = 16, wy = timber ? h / 3 + 6 : h / 4;
                Window(c, cx - ww / 2 - (timber ? 9 : 0), wy, ww, wh, shutter, false);
                if (timber) Window(c, cx + 3, wy, ww, wh, shutter, false);
            }
            return c.Save(Dir, name, mips: true);
        }

        static Rect MRect(int x, int y, int w, int h) => new Rect((float)x / PPM, (float)y / PPM, (float)w / PPM, (float)h / PPM);

        static void PlasterFill(PixelCanvas c, Color plaster, int seed)
        {
            var r = Ramp.Of(plaster, 0.4f);
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float n = Hash(x / 3, y / 3, seed) * 0.6f + Hash(x, y, seed + 1) * 0.4f;
                    // Weathering: slightly darker toward the bottom.
                    float stain = (1f - (float)y / c.H) * 0.25f;
                    c.Set(x, y, n > 0.84f ? r.Lit : n < 0.12f + stain ? r.Dark : r.Mid);
                }
        }

        static void Wall(PixelCanvas c, Color stone, int seed) => Blocks(c, 14, 7, stone, seed, false);

        static void Beam(PixelCanvas c, int x0, int y0, int x1, int y1)
        {
            var r = Ramp.Of(Palette.Timber);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    bool top = y == y1, left = x == x0, bottom = y == y0, right = x == x1;
                    Color px = (bottom || right) ? r.Dark : (top || left) ? r.Lit : (Hash(x, y, 61) < 0.15f ? r.Dark : r.Mid);
                    c.Set(x, y, px);
                }
        }

        static void Diagonal(PixelCanvas c, int x0, int y0, int x1, int y1)
        {
            var r = Ramp.Of(Palette.Timber);
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / Mathf.Max(1, steps);
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                c.Set(x - 1, y, r.Lit); c.Set(x, y, r.Mid); c.Set(x + 1, y, r.Mid); c.Set(x + 2, y, r.Dark);
            }
        }

        // A casement window: stone or timber surround, leaded diamond panes, plank shutters, a sill.
        static void Window(PixelCanvas c, int x0, int y0, int w, int h, Color shutter, bool stoneSurround)
        {
            var frame = stoneSurround ? Ramp.Of(Palette.StoneLight) : Ramp.Of(Palette.Timber);
            var glass = Ramp.Of(Palette.Glass);
            var sh = Ramp.Of(shutter);
            // Shutters, opened to the sides.
            int sw = w / 2 - 1;
            for (int side = 0; side < 2; side++)
            {
                int sx0 = side == 0 ? x0 - sw - 1 : x0 + w + 1;
                for (int y = y0; y < y0 + h; y++)
                    for (int x = sx0; x < sx0 + sw; x++)
                    {
                        int lx = x - sx0;
                        Color px = lx == 0 || y == y0 ? sh.Line : (lx % 3 == 0 ? sh.Dark : sh.Mid);
                        if (y == y0 + h - 1 || lx == sw - 1) px = sh.Line;
                        if (y == y0 + h / 4 || y == y0 + h * 3 / 4) px = sh.Dark;       // battens
                        c.Set(x, y, px);
                    }
            }
            // Frame
            c.Rect(x0 - 1, y0 - 1, x0 + w, y0 + h, frame.Mid);
            c.Rect(x0 - 1, y0 + h, x0 + w, y0 + h, frame.Hi);
            c.Rect(x0 + w, y0 - 1, x0 + w, y0 + h, frame.Dark);
            // Glass with leaded diamond lattice and a sky reflection.
            for (int y = y0; y < y0 + h - 1; y++)
                for (int x = x0; x < x0 + w - 1; x++)
                {
                    int lx = x - x0, ly = y - y0;
                    bool lead = ((lx + ly) % 4 == 0) || ((lx - ly + 400) % 4 == 0);
                    bool refl = (lx - ly) > w / 3 && (lx - ly) < w / 3 + 3;
                    Color px = lead ? glass.Line : refl ? glass.Hi : (ly > h * 0.6f ? glass.Lit : glass.Mid);
                    c.Set(x, y, px);
                }
            // Mullion and transom
            c.Rect(x0 + w / 2 - 1, y0, x0 + w / 2, y0 + h - 1, frame.Mid);
            c.Rect(x0, y0 + h * 2 / 3, x0 + w - 1, y0 + h * 2 / 3, frame.Mid);
            // Sill
            var sill = Ramp.Of(Palette.StoneLight);
            c.Rect(x0 - 3, y0 - 3, x0 + w + 2, y0 - 2, sill.Mid);
            c.Rect(x0 - 3, y0 - 2, x0 + w + 2, y0 - 2, sill.Hi);
            c.Rect(x0 - 3, y0 - 4, x0 + w + 2, y0 - 4, sill.Dark);
        }

        // Arched plank door in a stone surround, iron strap hinges and a ring handle.
        static void Door(PixelCanvas c, int x0, int y0, int w, int h, bool stoneWall)
        {
            var arch = Ramp.Of(Palette.StoneLight);
            int cx = x0 + w / 2, r = w / 2, springY = y0 + h - r;
            bool InArch(int x, int y, int pad) =>
                x >= x0 - pad && x < x0 + w + pad && y >= y0 && (y < springY || Sq(x + 0.5f - cx) + Sq(y + 0.5f - springY) <= Sq(r + pad));
            // Stone voussoirs
            for (int y = y0; y < y0 + h + 4; y++)
                for (int x = x0 - 3; x < x0 + w + 3; x++)
                    if (InArch(x, y, 3) && !InArch(x, y, 0))
                    {
                        float ang = Mathf.Atan2(y - springY, x - cx);
                        bool joint = y >= springY && Mathf.Abs(Mathf.Repeat(ang * 7f / Mathf.PI, 1f) - 0.5f) > 0.45f;
                        bool jointLow = y < springY && (y - y0) % 7 == 0;
                        c.Set(x, y, joint || jointLow ? Palette.Mortar : (x < cx ? arch.Lit : arch.Mid));
                    }
            // Planks
            var wood = Ramp.Of(Palette.WoodDark);
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                {
                    if (!InArch(x, y, 0)) continue;
                    int lx = x - x0;
                    Color px = lx % 5 == 0 ? wood.Line : lx % 5 == 1 ? wood.Lit : wood.Mid;
                    if (y < springY - 2 && y > y0 + 2 && (y - y0) % 13 == 0 && lx > 1 && lx < w - 1) px = Palette.Iron;   // straps
                    c.Set(x, y, px);
                }
            // Ring handle and the step
            int hy = y0 + h / 2 - 4;
            c.Set(cx + 5, hy, Palette.Brass); c.Set(cx + 6, hy - 1, Palette.Brass); c.Set(cx + 4, hy - 1, Palette.Brass); c.Set(cx + 5, hy - 2, Palette.Brass);
            var step = Ramp.Of(Palette.StoneLight);
            c.Rect(x0 - 4, y0 - 4, x0 + w + 3, y0 - 1, step.Mid);
            c.Rect(x0 - 4, y0 - 1, x0 + w + 3, y0 - 1, step.Hi);
        }

        static float Sq(float v) => v * v;
        static float S(float t) => t * t * (3f - 2f * t);

        // A wide display window with small panes (shops).
        static void ShopWindow(PixelCanvas c, int x0, int y0, int w, int h)
        {
            var frame = Ramp.Of(Palette.WoodDark);
            var glass = Ramp.Of(Palette.Glass);
            c.Rect(x0 - 2, y0 - 2, x0 + w + 1, y0 + h + 1, frame.Mid);
            c.Rect(x0 - 2, y0 + h + 1, x0 + w + 1, y0 + h + 1, frame.Hi);
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                {
                    int lx = x - x0, ly = y - y0;
                    bool bar = lx % 11 == 10 || ly % 9 == 8;
                    bool refl = ((lx - ly + 100) % 22) < 2;
                    c.Set(x, y, bar ? frame.Mid : refl ? glass.Hi : (ly > h / 2 ? glass.Lit : glass.Mid));
                }
            // Goods on the sill inside: loaves and jars.
            for (int i = 0; i < w - 6; i += 6)
            {
                var g = Ramp.Of(i % 12 == 0 ? Palette.VillagerOchre : Palette.Brass);
                c.Rect(x0 + 2 + i, y0 + 1, x0 + 5 + i, y0 + 4, g.Mid);
                c.Rect(x0 + 2 + i, y0 + 4, x0 + 5 + i, y0 + 4, g.Hi);
            }
            var sill = Ramp.Of(Palette.StoneLight);
            c.Rect(x0 - 4, y0 - 5, x0 + w + 3, y0 - 3, sill.Mid);
            c.Rect(x0 - 4, y0 - 3, x0 + w + 3, y0 - 3, sill.Hi);
        }

        // Timbered side wall pattern for the gable sides, tiles every 2.4 m.
        public static Texture2D TimberSide(Color plaster)
        {
            var c = new PixelCanvas(48, 52);
            PlasterFill(c, plaster, 77);
            Beam(c, 0, 0, 47, 3);
            Beam(c, 0, 48, 47, 51);
            Beam(c, 0, 0, 3, 51);
            Beam(c, 24, 0, 27, 51);
            Diagonal(c, 4, 4, 23, 47);
            Diagonal(c, 28, 47, 47, 4);
            return c.Save(Dir, "timber_side", tile: true, mips: true);
        }

        // ------------------------------------------------------------------ sprites (alpha cut-out)

        // A tree crown of overlapping leaf clumps; lower clumps sit in front and are a little darker.
        public static Texture2D Foliage(string name, int w, int h, int seed, Color leaf)
        {
            var c = new PixelCanvas(w, h);
            var clumps = new List<(float x, float y, float r)>();
            for (int i = 0; i < w * h / 160; i++)
            {
                float a = Hash(i, 0, seed) * Mathf.PI * 2f, d = Mathf.Sqrt(Hash(i, 1, seed));
                float x = w * 0.5f + Mathf.Cos(a) * d * (w * 0.5f - 7f);
                float y = h * 0.52f + Mathf.Sin(a) * d * (h * 0.5f - 7f);
                clumps.Add((x, y, 5f + Hash(i, 2, seed) * 4f));
            }
            clumps.Sort((p, q) => q.y.CompareTo(p.y));   // top (back) first
            foreach (var k in clumps)
            {
                float shade = Mathf.InverseLerp(h * 0.9f, h * 0.1f, k.y) * 0.35f;
                var r = Ramp.Of(Color.Lerp(leaf, Palette.LeafDark, shade));
                var m = c.NewMask().Ellipse(k.x, k.y, k.r, k.r * 0.85f);
                c.Paint(m, r, 2);
                // Leaf speckle
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (m[x, y] && m[x - 1, y] && m[x + 1, y] && Hash(x, y, seed + 9) < 0.12f)
                            c.Set(x, y, Hash(x, y, seed + 10) < 0.5f ? r.Hi : r.Dark);
            }
            return c.Save(Dir, name);
        }

        public static Texture2D Trunk()
        {
            var c = new PixelCanvas(16, 48);
            var r = Ramp.Of(Palette.WoodDark);
            c.Paint(c.NewMask().Poly(V(5, 48), V(11, 48), V(12, 8), V(15, 0), V(1, 0), V(4, 8)), r, 4);
            for (int y = 4; y < 46; y += 5) c.Line(6, y, 8, y + 2, r.Dark);
            return c.Save(Dir, "trunk");
        }

        // Flowers spilling over a window box.
        public static Texture2D Flowers(string name, int seed)
        {
            var c = new PixelCanvas(32, 14);
            c.Paint(c.NewMask().Ellipse(8, 5, 8, 5).Ellipse(17, 6, 9, 6).Ellipse(25, 5, 7, 5).Rect(1, 0, 30, 3), Ramp.Of(Palette.Leaf), 2);
            Color[] petals = { Palette.FlowerPink, Palette.FlowerWhite, Palette.FlowerViolet };
            for (int i = 0; i < 16; i++)
            {
                int x = 2 + (int)(Hash(i, 0, seed) * 28), y = 3 + (int)(Hash(i, 1, seed) * 9);
                var p = Ramp.Of(petals[(int)(Hash(i, 2, seed) * 3) % 3]);
                c.Set(x, y, p.Hi); c.Set(x + 1, y, p.Mid); c.Set(x, y - 1, p.Mid); c.Set(x + 1, y - 1, p.Dark);
            }
            return c.Save(Dir, name);
        }

        public static Texture2D Bush(string name, int seed) => Foliage(name, 48, 30, seed, Palette.Leaf);

        // A hanging banner: deep wine cloth, brass trim, cream emblem, swallow-tail hem.
        public static Texture2D Banner()
        {
            var c = new PixelCanvas(20, 52);
            var cloth = Ramp.Of(Palette.Banner);
            var m = c.NewMask().Poly(V(1, 50), V(19, 50), V(19, 4), V(10, 10), V(1, 4));
            c.Paint(m, cloth, 3);
            for (int y = 8; y < 49; y++) { if (m[6, y]) c.Set(6, y, cloth.Dark); if (m[13, y]) c.Set(13, y, cloth.Lit); }
            var brass = Ramp.Of(Palette.Brass);
            c.Rect(1, 45, 19, 46, brass.Mid); c.Rect(1, 46, 19, 46, brass.Hi);
            // Emblem: a crowned shield
            var cream = Ramp.Of(Palette.Cloth);
            c.Paint(c.NewMask().Poly(V(5, 38), V(15, 38), V(15, 28), V(10, 22), V(5, 28)), cream, 1);
            c.Rect(9, 25, 10, 36, cloth.Mid); c.Rect(7, 31, 12, 32, cloth.Mid);
            c.Set(6, 40, brass.Mid); c.Set(10, 41, brass.Mid); c.Set(14, 40, brass.Mid); c.Rect(6, 39, 14, 39, brass.Mid);
            c.Rect(0, 50, 19, 51, Ramp.Of(Palette.Iron).Mid);   // rod
            return c.Save(Dir, "banner");
        }

        // A round hanging shop sign with an emblem.
        public static Texture2D Sign(string name, string emblem)
        {
            var c = new PixelCanvas(22, 22);
            c.Paint(c.NewMask().Ellipse(11, 11, 10.5f, 10.5f), Ramp.Of(Palette.Iron), 1);
            c.Paint(c.NewMask().Ellipse(11, 11, 8.5f, 8.5f), Ramp.Of(Palette.ShutterBlue), 2);
            var b = Ramp.Of(Palette.Brass);
            var cr = Ramp.Of(Palette.Cloth);
            switch (emblem)
            {
                case "mug":
                    c.Paint(c.NewMask().Rect(7, 6, 13, 15), b, 1);
                    c.Paint(c.NewMask().Rect(7, 14, 13, 16), cr, 0);
                    c.Paint(c.NewMask().Capsule(1f, V(14, 13), V(16, 11), V(14, 8)), b, 0);
                    break;
                case "bread":
                    c.Paint(c.NewMask().Ellipse(11, 10, 6.5f, 3.6f), Ramp.Of(Palette.VillagerOchre), 1);
                    c.Line(8, 9, 9, 11, Ramp.Of(Palette.VillagerOchre).Dark); c.Line(11, 9, 12, 11, Ramp.Of(Palette.VillagerOchre).Dark);
                    break;
                default: // sword: the smith
                    c.Paint(c.NewMask().Capsule(0.9f, V(11, 5), V(11, 17)), Ramp.Of(Palette.Blade), 0);
                    c.Paint(c.NewMask().Rect(7, 8, 15, 9), b, 0);
                    break;
            }
            return c.Save(Dir, name);
        }

        // Striped awning cloth with a scalloped hem, tiles across every 0.8 m.
        public static Texture2D Awning()
        {
            var c = new PixelCanvas(16, 20);
            var a = Ramp.Of(Palette.Shutter);
            var b = Ramp.Of(Palette.Cloth);
            for (int y = 0; y < 20; y++)
                for (int x = 0; x < 16; x++)
                {
                    var r = x < 8 ? a : b;
                    if (y < 4)
                    {
                        int lx = x % 8;
                        float dx = lx + 0.5f - 4f, dy = y + 0.5f - 4f;
                        if (dx * dx + dy * dy > 16f) continue;
                    }
                    c.Set(x, y, y < 2 ? r.Dark : y > 17 ? r.Lit : (x % 8 == 0 ? r.Dark : r.Mid));
                }
            return c.Save(Dir, "awning", tile: true);
        }

        public static Texture2D Ivy()
        {
            var c = new PixelCanvas(32, 64);
            for (int i = 0; i < 42; i++)
            {
                float x = 16 + (Hash(i, 0, 91) - 0.5f) * 26f * (0.4f + (float)i / 60f);
                float y = 64 - i * 1.4f - Hash(i, 1, 91) * 4f;
                c.Paint(c.NewMask().Ellipse(x, y, 2.6f, 2.2f), Ramp.Of(Hash(i, 2, 91) < 0.5f ? Palette.Leaf : Palette.LeafDark), 1);
            }
            return c.Save(Dir, "ivy");
        }

        public static Texture2D Barrel()
        {
            var c = new PixelCanvas(20, 26);
            var w = Ramp.Of(Palette.Wood);
            for (int y = 0; y < 26; y++)
                for (int x = 0; x < 20; x++)
                {
                    int bulge = (int)(Mathf.Sin(y / 25f * Mathf.PI) * 2f);
                    if (x < 2 - bulge || x > 17 + bulge) continue;
                    Color px = x < 6 ? w.Lit : x > 14 ? w.Dark : w.Mid;
                    if (x % 4 == 0) px = w.Dark;
                    if (y == 3 || y == 4 || y == 21 || y == 22) px = x < 8 ? Ramp.Of(Palette.Iron).Lit : Ramp.Of(Palette.Iron).Mid;
                    c.Set(x, y, px);
                }
            return c.Save(Dir, "barrel");
        }

        // Soft light shaft (alpha gradient across, fading at both ends).
        public static Texture2D Shaft()
        {
            var c = new PixelCanvas(64, 128);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 64; x++)
                {
                    float u = Mathf.Abs(x + 0.5f - 32f) / 32f;
                    float v = (y + 0.5f) / 128f;
                    // (Mathf.SmoothStep interpolates between two values; it is not GLSL's smoothstep.)
                    float a = (1f - S(u)) * S(Mathf.Clamp01(v / 0.3f)) * S(Mathf.Clamp01((1f - v) / 0.3f));
                    var col = Palette.LightShaft; col.a = a;
                    c.Set(x, y, col);
                }
            return c.Save(Dir, "shaft");
        }
    }
}
