using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ThirteenthNight.EditorTools.Art
{
    // Writes a contact sheet of generated pixel art, enlarged, so the art can be reviewed at a glance.
    public static class ArtPreview
    {
        public static string Sheet(string outPath, int scale, Color background, IList<Texture2D> textures, int perRow = 8)
        {
            int cellW = 0, cellH = 0;
            foreach (var t in textures) { cellW = Mathf.Max(cellW, t.width); cellH = Mathf.Max(cellH, t.height); }
            cellW += 4; cellH += 4;
            int cols = Mathf.Min(perRow, textures.Count);
            int rows = (textures.Count + perRow - 1) / perRow;
            int w = cols * cellW * scale, h = rows * cellH * scale;
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = background;

            for (int i = 0; i < textures.Count; i++)
            {
                var src = Readable(textures[i]);
                int cx = (i % perRow) * cellW + 2, cy = (rows - 1 - i / perRow) * cellH + 2;
                for (int y = 0; y < src.height; y++)
                    for (int x = 0; x < src.width; x++)
                    {
                        var c = src.GetPixel(x, y);
                        if (c.a <= 0f) continue;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int ox = (cx + x) * scale + sx, oy = (cy + y) * scale + sy;
                                px[oy * w + ox] = Color.Lerp(px[oy * w + ox], c, c.a);
                            }
                    }
                Object.DestroyImmediate(src);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return outPath + " " + w + "x" + h;
        }

        static Texture2D Readable(Texture2D t)
        {
            var bytes = File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(t));
            var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            copy.LoadImage(bytes);
            return copy;
        }
    }
}
