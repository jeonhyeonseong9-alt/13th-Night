using System.Collections.Generic;
using ThirteenthNight.EditorTools.Art;
using ThirteenthNight.Field;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThirteenthNight.EditorTools
{
    // Builds the town square from code: houses with real shapes (jettied upper floors, front and side
    // gables, dormers, chimneys, bargeboards, window boxes, banners, signs, awnings), a stone tower and
    // town wall, a fountain, trees, a market stall, lamps, and a blurred foreground balustrade.
    // The camera looks north (+Z); the play area is around the origin, the house fronts are at Z = 5.
    public class TownBuilder
    {
        const string MatDir = "Assets/Art/Materials/Town";
        const float RoofTile = 1.6f;

        readonly Transform root;
        readonly Dictionary<Texture2D, Material> matCache = new Dictionary<Texture2D, Material>();
        readonly Dictionary<string, Material> colorMats = new Dictionary<string, Material>();

        Texture2D cobble, slabs, stone, plaster, plasterWarm, slate, terracotta, planks, water, timberSide, banner,
                  awning, ivy, barrel, trunk, shaft;
        Texture2D[] flowers, crowns, bushes;
        readonly Dictionary<string, Texture2D> signs = new Dictionary<string, Texture2D>();

        public static Transform Build()
        {
            var b = new TownBuilder(new GameObject("Town").transform);
            b.MakeTextures();
            b.Ground();
            b.FrontRow();
            b.BackRow();
            b.Tower();
            b.Fountain(new Vector3(-6.5f, 0f, 0.6f));
            b.Props();
            b.Foreground();
            b.Shafts();
            return b.root;
        }

        TownBuilder(Transform root) { this.root = root; }

        // ------------------------------------------------------------------ textures and materials

        void MakeTextures()
        {
            AssetDatabase.DeleteAsset(MatDir);
            System.IO.Directory.CreateDirectory(MatDir);
            cobble = TownArt.Cobble();
            slabs = TownArt.Slabs();
            stone = TownArt.StoneWall();
            plaster = TownArt.Plaster("plaster", Palette.Plaster);
            plasterWarm = TownArt.Plaster("plaster_warm", Palette.PlasterWarm);
            slate = TownArt.RoofTiles("roof_slate", Palette.RoofSlate, false);
            terracotta = TownArt.RoofTiles("roof_terracotta", Palette.RoofTerracotta, true);
            planks = TownArt.Planks("planks", Palette.Wood);
            water = TownArt.Water();
            timberSide = TownArt.TimberSide(Palette.Plaster);
            banner = TownArt.Banner();
            awning = TownArt.Awning();
            ivy = TownArt.Ivy();
            barrel = TownArt.Barrel();
            trunk = TownArt.Trunk();
            shaft = TownArt.Shaft();
            flowers = new[] { TownArt.Flowers("flowers0", 1), TownArt.Flowers("flowers1", 2), TownArt.Flowers("flowers2", 3) };
            crowns = new[]
            {
                TownArt.Foliage("crown0", 96, 72, 11, Palette.Leaf),
                TownArt.Foliage("crown1", 80, 64, 12, Color.Lerp(Palette.Leaf, Palette.Grass, 0.4f)),
                TownArt.Foliage("crown2", 64, 52, 13, Palette.Leaf),
            };
            bushes = new[] { TownArt.Bush("bush0", 21), TownArt.Bush("bush1", 22) };
            foreach (var s in new[] { "mug", "bread", "sword" }) signs[s] = TownArt.Sign("sign_" + s, s);
        }

        Material Mat(Texture2D tex, bool cutout = false, float smooth = 0.05f)
        {
            if (matCache.TryGetValue(tex, out var m)) return m;
            m = new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial) { name = tex.name };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", (float)CullMode.Off);
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            AssetDatabase.CreateAsset(m, MatDir + "/" + tex.name + ".mat");
            matCache[tex] = m;
            return m;
        }

        Material Solid(string name, Color color, float smooth = 0.1f)
        {
            if (colorMats.TryGetValue(name, out var m)) return m;
            m = new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, MatDir + "/" + name + ".mat");
            colorMats[name] = m;
            return m;
        }

        Material TimberMat => Solid("timber", Ramp.Of(Palette.Timber).Mid);
        Material IronMat => Solid("iron", Palette.Iron, 0.35f);
        Material StoneMat => Solid("stone", Palette.Stone);
        Material StoneLightMat => Solid("stone_light", Palette.StoneLight);
        Material WoodMat => Solid("wood", Palette.Wood);

        // ------------------------------------------------------------------ mesh helpers

        class Kit
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            // Corners a,b,c,d go around the face; `outward` fixes the winding so normals face out.
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 outward)
            {
                Poly(new[] { a, b, c, d }, new[] { ua, ub, uc, ud }, outward);
            }

            public void Poly(Vector3[] p, Vector2[] u, Vector3 outward)
            {
                int i0 = v.Count;
                v.AddRange(p);
                uv.AddRange(u);
                var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
                // Unity's front faces wind clockwise; its normal is Cross(p1-p0, p2-p0) for (p0,p1,p2).
                bool flip = Vector3.Dot(n, outward) < 0f;
                for (int i = 1; i + 1 < p.Length; i++)
                {
                    if (flip) { t.Add(i0); t.Add(i0 + i + 1); t.Add(i0 + i); }
                    else { t.Add(i0); t.Add(i0 + i); t.Add(i0 + i + 1); }
                }
            }

            public bool Empty => v.Count == 0;

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        // One kit per material under a parent; flushed into child objects.
        class Batch
        {
            readonly Dictionary<Material, Kit> kits = new Dictionary<Material, Kit>();
            public Kit this[Material m] { get { if (!kits.TryGetValue(m, out var k)) kits[m] = k = new Kit(); return k; } }

            public void Flush(Transform parent, string name)
            {
                foreach (var kv in kits)
                {
                    if (kv.Value.Empty) continue;
                    var go = new GameObject(name + "_" + kv.Key.name);
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = kv.Value.Build(go.name);
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = kv.Key;
                    r.shadowCastingMode = ShadowCastingMode.TwoSided;
                }
                kits.Clear();
            }
        }

        // A rectangle face from its bottom-left corner. Tiled UVs when tile > 0, else 0..1.
        static void Face(Kit k, Vector3 bl, Vector3 right, Vector3 up, float w, float h, Vector3 outward, float tile = 0f, Vector2 uvOffset = default)
        {
            Vector2 s = tile > 0f ? new Vector2(w / tile, h / tile) : Vector2.one;
            var o = uvOffset;
            k.Quad(bl, bl + right * w, bl + right * w + up * h, bl + up * h,
                   o, o + new Vector2(s.x, 0), o + s, o + new Vector2(0, s.y), outward);
        }

        GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool collider = false, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot ?? Quaternion.identity;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // A square beam between two points (bargeboards, braces, brackets).
        void Beam(Transform parent, Vector3 a, Vector3 b, float thick, float depth, Material mat)
        {
            var dir = b - a;
            var rot = Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, dir.normalized)) * Quaternion.Euler(0, 0, 0);
            rot = Quaternion.FromToRotation(Vector3.right, dir.normalized);
            Box("Beam", parent, (a + b) * 0.5f, new Vector3(dir.magnitude, thick, depth), mat, false, rot);
        }

        // A flat cut-out sprite; `face` turns it toward the camera every frame.
        GameObject Sprite(string name, Transform parent, Texture2D tex, Vector3 bottomCenter, float height, bool face, bool upright = false, float width = -1f)
        {
            float w = width > 0f ? width : height * tex.width / tex.height;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCenter;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Quad";
            q.transform.SetParent(go.transform, false);
            q.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            q.transform.localScale = new Vector3(w, height, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat(tex, true);
            r.shadowCastingMode = ShadowCastingMode.TwoSided;
            if (face)
            {
                var bb = go.AddComponent<Billboard>();
                if (upright)
                {
                    var so = new SerializedObject(bb);
                    so.FindProperty("uprightOnly").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                // Editor-time facing so the scene view looks right before Play.
                go.transform.rotation = Quaternion.Euler(upright ? 0f : 35f, 0f, 0f);
            }
            return go;
        }

        // ------------------------------------------------------------------ ground

        void Ground()
        {
            var batch = new Batch();
            Face(batch[Mat(cobble)], new Vector3(-45f, 0f, -16f), Vector3.right, Vector3.forward, 90f, 70f, Vector3.up, 3.0f);
            // Dressed-stone walk along the house fronts, slightly raised.
            Face(batch[Mat(slabs)], new Vector3(-45f, 0.02f, 3.8f), Vector3.right, Vector3.forward, 90f, 1.4f, Vector3.up, 3.2f);
            // A ring of slabs around the fountain.
            batch.Flush(root, "Ground");
            var gr = root.Find("Ground_" + cobble.name);
            if (gr != null) gr.gameObject.AddComponent<MeshCollider>();
        }

        // ------------------------------------------------------------------ houses

        public class House
        {
            public float X, Z = 5f, W = 6f, D = 6f, Ground = 3f, FloorH = 2.6f, Jetty = 0.35f, RoofH = 3f;
            public int Floors = 1, Windows = 2, GroundWindows = 2, Banners, Dormers;
            public bool FrontGable = true, Timber = true, StoneGround, StoneUpper, Shop, Chimney = true, Slate = true;
            public bool WindowBoxes = true, Simple;
            public float DoorAt = 0.3f;
            public string Sign;
            public Color Plaster = Palette.Plaster, Shutter = Palette.Shutter;
            public int Seed;
        }

        int houseCount;

        void FrontRow()
        {
            var houses = new[]
            {
                new House { X = -33f, W = 7f, FrontGable = false, Floors = 1, Windows = 3, Slate = false, Dormers = 2, Seed = 1 },
                new House { X = -26.2f, W = 6f, Floors = 2, Windows = 2, RoofH = 3.2f, Shutter = Palette.ShutterBlue, Seed = 2, Sign = "sword", DoorAt = 0.7f },
                new House { X = -19.6f, W = 7f, FrontGable = false, StoneGround = true, Floors = 1, Windows = 3, Dormers = 1, Plaster = Palette.PlasterWarm, Seed = 3 },
                new House { X = -12.6f, W = 6.4f, Floors = 1, Windows = 2, Slate = false, Shop = true, DoorAt = 0.2f, Sign = "bread", Seed = 4, RoofH = 3.4f },
                // The tavern: a broad hall with two banners and the mug sign.
                new House { X = -4.4f, W = 9.4f, Floors = 2, Windows = 4, FrontGable = false, StoneGround = true, Banners = 2, DoorAt = 0.5f,
                            GroundWindows = 2, Sign = "mug", Dormers = 2, Seed = 5, RoofH = 3.6f },
                new House { X = 4.4f, W = 6f, Floors = 2, Windows = 2, RoofH = 3.4f, Seed = 6, Plaster = Palette.PlasterWarm, DoorAt = 0.65f },
                new House { X = 11f, W = 6.6f, FrontGable = false, Floors = 1, Windows = 3, Slate = false, Shop = true, DoorAt = 0.85f, Dormers = 1, Seed = 7,
                            Shutter = Palette.ShutterBlue },
                new House { X = 17.2f, W = 5.4f, Floors = 2, Windows = 2, Seed = 8, StoneGround = true, RoofH = 3f },
                new House { X = 30f, W = 7f, Floors = 1, FrontGable = false, Windows = 3, Seed = 9, Slate = false },
                new House { X = 37f, W = 6f, Floors = 2, Windows = 2, Seed = 10 },
            };
            foreach (var h in houses) BuildHouse(h);
        }

        void BackRow()
        {
            // Rooftops beyond the square (seen above the front row from the duel camera), simpler and hazier.
            float x = -40f;
            int i = 0;
            while (x < 42f)
            {
                float w = 6f + (i * 37 % 5) * 0.6f;
                BuildHouse(new House
                {
                    X = x + w * 0.5f, Z = 13f + (i % 3) * 1.4f, W = w, Floors = 1 + i % 2, Windows = 2, Ground = 3f,
                    FrontGable = i % 3 != 1, Slate = i % 2 == 0, WindowBoxes = false, Simple = true, Seed = 40 + i,
                    RoofH = 3f + (i % 2) * 0.6f, DoorAt = -1f, GroundWindows = 2, Chimney = i % 2 == 1,
                    Plaster = i % 2 == 0 ? Palette.Plaster : Palette.PlasterWarm,
                });
                x += w + 0.4f;
                i++;
            }
            // A castle keep far behind, on higher ground, softened by the haze.
            var keep = new GameObject("Castle").transform;
            keep.SetParent(root, false);
            var b = new Batch();
            Block(b, Mat(stone), new Vector3(-4f, 4f, 34f), new Vector3(16f, 14f, 8f), 3.2f);
            Block(b, Mat(stone), new Vector3(-14f, 4f, 33f), new Vector3(5f, 20f, 5f), 3.2f);
            Block(b, Mat(stone), new Vector3(6f, 4f, 33f), new Vector3(5f, 22f, 5f), 3.2f);
            Pyramid(b, Mat(slate), new Vector3(-14f, 24f, 33f), 6f, 6f, 6f);
            Pyramid(b, Mat(slate), new Vector3(6f, 26f, 33f), 6f, 6f, 7f);
            Pyramid(b, Mat(slate), new Vector3(-4f, 18f, 34f), 15f, 7f, 4f);
            b.Flush(keep, "Castle");
        }

        // An axis-aligned block with tiled faces (front, sides, top), bottom at pos.y.
        static void Block(Batch b, Material m, Vector3 bottomCenter, Vector3 size, float tile)
        {
            var k = b[m];
            float x0 = bottomCenter.x - size.x / 2, x1 = bottomCenter.x + size.x / 2;
            float z0 = bottomCenter.z - size.z / 2, z1 = bottomCenter.z + size.z / 2;
            float y0 = bottomCenter.y, y1 = y0 + size.y;
            Face(k, new Vector3(x0, y0, z0), Vector3.right, Vector3.up, size.x, size.y, Vector3.back, tile);
            Face(k, new Vector3(x0, y0, z1), Vector3.back, Vector3.up, size.z, size.y, Vector3.left, tile);
            Face(k, new Vector3(x1, y0, z0), Vector3.forward, Vector3.up, size.z, size.y, Vector3.right, tile);
            Face(k, new Vector3(x0, y1, z0), Vector3.right, Vector3.forward, size.x, size.z, Vector3.up, tile);
        }

        // A four-sided pointed roof over a rectangle centred at baseCenter.
        static void Pyramid(Batch b, Material m, Vector3 baseCenter, float w, float d, float h)
        {
            var k = b[m];
            var apex = baseCenter + Vector3.up * h;
            var c = new[]
            {
                baseCenter + new Vector3(-w / 2, 0, -d / 2), baseCenter + new Vector3(w / 2, 0, -d / 2),
                baseCenter + new Vector3(w / 2, 0, d / 2), baseCenter + new Vector3(-w / 2, 0, d / 2),
            };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i];
                var p1 = c[(i + 1) % 4];
                var mid = (p0 + p1) * 0.5f;
                var outward = (mid - baseCenter).normalized + Vector3.up * 0.5f;
                float baseLen = (p1 - p0).magnitude, slant = (apex - mid).magnitude;
                k.Poly(new[] { p0, p1, apex },
                       new[] { Vector2.zero, new Vector2(baseLen / RoofTile, 0f), new Vector2(baseLen / RoofTile * 0.5f, slant / RoofTile) }, outward);
            }
        }

        void BuildHouse(House h)
        {
            int idx = houseCount++;
            var go = new GameObject((h.Simple ? "BackHouse" : "House") + idx).transform;
            go.SetParent(root, false);
            var b = new Batch();

            float x0 = h.X - h.W / 2, x1 = h.X + h.W / 2;
            float zG = h.Z;
            bool jetty = h.Floors > 0 && h.Timber && !h.StoneUpper && h.Jetty > 0f;
            float zU = jetty ? zG - h.Jetty : zG;
            float top = h.Ground + h.Floors * h.FloorH;
            float zBack = zG + h.D;
            var roofTex = h.Slate ? slate : terracotta;

            // Ground floor front
            var gf = new TownArt.Facade
            {
                Width = h.W, Height = h.Ground, Timber = h.Timber, Stone = h.StoneGround, Windows = h.GroundWindows,
                DoorAt = h.DoorAt, ShopWindow = h.Shop, Shutter = h.Shutter, Plaster = h.Plaster, Seed = h.Seed * 13,
            };
            var gTex = TownArt.GroundFacade(gf, $"facade{idx}_ground");
            Face(b[Mat(gTex)], new Vector3(x0, 0f, zG), Vector3.right, Vector3.up, h.W, h.Ground, Vector3.back);

            // Upper floors front
            TownArt.Facade uf = null;
            if (h.Floors > 0)
            {
                uf = new TownArt.Facade
                {
                    Width = h.W, Height = h.Floors * h.FloorH, Timber = h.Timber, Stone = h.StoneUpper, Floors = h.Floors,
                    Windows = h.Windows, Shutter = h.Shutter, Plaster = h.Plaster, Seed = h.Seed * 17,
                };
                var uTex = TownArt.UpperFacade(uf, $"facade{idx}_upper");
                Face(b[Mat(uTex)], new Vector3(x0, h.Ground, zU), Vector3.right, Vector3.up, h.W, h.Floors * h.FloorH, Vector3.back);
                if (jetty)
                {
                    // The overhang: a beam along its edge with corbels at the corners.
                    Box("JettyBeam", go, new Vector3(h.X, h.Ground - 0.06f, zU + 0.12f), new Vector3(h.W + 0.1f, 0.14f, 0.3f), TimberMat);
                    foreach (float cx in new[] { x0 + 0.12f, x1 - 0.12f })
                        Beam(go, new Vector3(cx, h.Ground - 0.7f, zG), new Vector3(cx, h.Ground - 0.06f, zU + 0.05f), 0.14f, 0.14f, TimberMat);
                }
            }

            // Side walls (both ends; only the ends are visible from the square)
            var groundSide = h.StoneGround ? Mat(stone) : Mat(h.Plaster == Palette.PlasterWarm ? plasterWarm : plaster);
            var upperSide = h.StoneUpper ? Mat(stone) : h.Timber ? Mat(timberSide) : Mat(plaster);
            float upperTile = h.Timber && !h.StoneUpper ? 2.4f : 1.6f;
            Face(b[groundSide], new Vector3(x0, 0f, zBack), Vector3.back, Vector3.up, h.D, h.Ground, Vector3.left, h.StoneGround ? 3.2f : 1.6f);
            Face(b[groundSide], new Vector3(x1, 0f, zG), Vector3.forward, Vector3.up, h.D, h.Ground, Vector3.right, h.StoneGround ? 3.2f : 1.6f);
            if (h.Floors > 0)
            {
                float len = zBack - zU;
                Face(b[upperSide], new Vector3(x0, h.Ground, zBack), Vector3.back, Vector3.up, len, h.Floors * h.FloorH, Vector3.left, upperTile);
                Face(b[upperSide], new Vector3(x1, h.Ground, zU), Vector3.forward, Vector3.up, len, h.Floors * h.FloorH, Vector3.right, upperTile);
            }

            // Roof
            var roof = b[Mat(roofTex)];
            float e = 0.4f, ov = 0.45f;
            if (h.FrontGable)
            {
                float yR = top + h.RoofH, half = h.W / 2f;
                float yE = top - e * h.RoofH / half;
                float zr0 = zU - ov, zr1 = zBack + 0.3f;
                var ridge0 = new Vector3(h.X, yR, zr0);
                var ridge1 = new Vector3(h.X, yR, zr1);
                foreach (int s in new[] { -1, 1 })
                {
                    float xe = h.X + s * (half + e);
                    var e0 = new Vector3(xe, yE, zr0);
                    var e1 = new Vector3(xe, yE, zr1);
                    float slant = (ridge0 - e0).magnitude, len = zr1 - zr0;
                    roof.Quad(e0, e1, ridge1, ridge0,
                              Vector2.zero, new Vector2(len / RoofTile, 0f), new Vector2(len / RoofTile, slant / RoofTile), new Vector2(0f, slant / RoofTile),
                              new Vector3(s * h.RoofH, half + e, 0f));
                    // Bargeboard along the front edge of each slope
                    Beam(go, e0 + new Vector3(0, -0.05f, 0.05f), ridge0 + new Vector3(0, -0.05f, 0.05f), 0.2f, 0.16f, TimberMat);
                }
                Box("RidgeCap", go, new Vector3(h.X, yR + 0.05f, (zr0 + zr1) / 2), new Vector3(0.2f, 0.14f, zr1 - zr0), Solid("ridge", Ramp.Of(roofTex == slate ? Palette.RoofSlate : Palette.RoofTerracotta).Dark));
                // Gable end, timbered, with a window
                var gTexG = TownArt.Gable($"gable{idx}", h.W, h.RoofH, h.Timber && !h.Simple, h.Plaster, h.Shutter, true);
                b[Mat(gTexG)].Poly(new[] { new Vector3(x0, top, zU), new Vector3(x1, top, zU), new Vector3(h.X, yR - 0.04f, zU) },
                                   new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 1f) }, Vector3.back);
                if (h.Chimney) Chimney(go, new Vector3(h.X + h.W * 0.28f, top + h.RoofH * 0.45f, zG + h.D * 0.6f));
            }
            else
            {
                float zR = (zU + zBack) / 2f, yR = top + h.RoofH, run = zR - zU;
                float yE = top - e * h.RoofH / run;
                float xa = x0 - 0.35f, xb = x1 + 0.35f;
                var f0 = new Vector3(xa, yE, zU - e);
                var f1 = new Vector3(xb, yE, zU - e);
                var r1 = new Vector3(xb, yR, zR);
                var r0 = new Vector3(xa, yR, zR);
                float slant = (r0 - f0).magnitude, len = xb - xa;
                roof.Quad(f0, f1, r1, r0, Vector2.zero, new Vector2(len / RoofTile, 0f), new Vector2(len / RoofTile, slant / RoofTile), new Vector2(0f, slant / RoofTile),
                          new Vector3(0f, run + e, -h.RoofH));
                var bk0 = new Vector3(xa, yE, zBack + e);
                var bk1 = new Vector3(xb, yE, zBack + e);
                roof.Quad(bk1, bk0, r0, r1, Vector2.zero, new Vector2(len / RoofTile, 0f), new Vector2(len / RoofTile, slant / RoofTile), new Vector2(0f, slant / RoofTile),
                          new Vector3(0f, run + e, h.RoofH));
                Box("RidgeCap", go, new Vector3(h.X, yR + 0.05f, zR), new Vector3(len, 0.14f, 0.22f), Solid("ridge", Ramp.Of(roofTex == slate ? Palette.RoofSlate : Palette.RoofTerracotta).Dark));
                Box("Fascia", go, new Vector3(h.X, yE - 0.05f, zU - e), new Vector3(len, 0.16f, 0.12f), TimberMat);
                // Side gables
                var gTexS = TownArt.Gable($"gable{idx}", h.D, h.RoofH, h.Timber && !h.Simple, h.Plaster, h.Shutter, !h.Simple);
                b[Mat(gTexS)].Poly(new[] { new Vector3(x0, top, zBack), new Vector3(x0, top, zU), new Vector3(x0, yR - 0.04f, zR) },
                                   new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 1f) }, Vector3.left);
                b[Mat(gTexS)].Poly(new[] { new Vector3(x1, top, zU), new Vector3(x1, top, zBack), new Vector3(x1, yR - 0.04f, zR) },
                                   new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 1f) }, Vector3.right);
                for (int d = 0; d < h.Dormers; d++)
                {
                    float dx = h.X + (h.Dormers == 1 ? 0f : (d == 0 ? -1f : 1f) * h.W * 0.25f);
                    Dormer(go, b, dx, zU, e, top, yE, yR, zR, h.Plaster, h.Shutter, roofTex, idx * 10 + d);
                }
                if (h.Chimney) Chimney(go, new Vector3(x1 - 0.9f, top + h.RoofH * 0.55f, zR + 0.3f));
            }

            if (!h.Simple)
            {
                Decorate(go, h, gf, uf, x0, zG, zU);
            }
            b.Flush(go, go.name);
        }

        void Chimney(Transform parent, Vector3 baseCenter)
        {
            Box("Chimney", parent, baseCenter + Vector3.up * 1.1f, new Vector3(0.75f, 2.2f, 0.75f), StoneMat);
            Box("ChimneyCap", parent, baseCenter + Vector3.up * 2.25f, new Vector3(0.95f, 0.14f, 0.95f), StoneLightMat);
        }

        void Dormer(Transform parent, Batch b, float dx, float zU, float e, float top, float yE, float yR, float zR,
                    Color plasterColor, Color shutter, Texture2D roofTex, int seed)
        {
            const float w = 1.5f, hgt = 1.3f, rh = 0.75f;
            float zd = zU + 0.9f;
            float t = (zd - (zU - e)) / (zR - (zU - e));
            float ys = Mathf.Lerp(yE, yR, t) - 0.15f;
            var tex = TownArt.Gable($"dormer{seed}", w, hgt, false, plasterColor, shutter, true);
            Face(b[Mat(tex)], new Vector3(dx - w / 2, ys, zd), Vector3.right, Vector3.up, w, hgt, Vector3.back);
            // Cheeks back into the roof
            float depth = 1.8f;
            Face(b[Mat(plaster)], new Vector3(dx - w / 2, ys, zd + depth), Vector3.back, Vector3.up, depth, hgt, Vector3.left, 1.6f);
            Face(b[Mat(plaster)], new Vector3(dx + w / 2, ys, zd), Vector3.forward, Vector3.up, depth, hgt, Vector3.right, 1.6f);
            // Little gable and roof
            float yt = ys + hgt;
            b[Mat(plaster)].Poly(new[] { new Vector3(dx - w / 2, yt, zd), new Vector3(dx + w / 2, yt, zd), new Vector3(dx, yt + rh, zd) },
                                 new[] { Vector2.zero, new Vector2(w / 1.6f, 0), new Vector2(w / 3.2f, rh / 1.6f) }, Vector3.back);
            var roof = b[Mat(roofTex)];
            foreach (int s in new[] { -1, 1 })
            {
                var e0 = new Vector3(dx + s * (w / 2 + 0.2f), yt - 0.1f, zd - 0.2f);
                var e1 = new Vector3(dx + s * (w / 2 + 0.2f), yt - 0.1f, zd + depth);
                var r0 = new Vector3(dx, yt + rh, zd - 0.2f);
                var r1 = new Vector3(dx, yt + rh, zd + depth);
                float slant = (r0 - e0).magnitude, len = depth + 0.2f;
                roof.Quad(e0, e1, r1, r0, Vector2.zero, new Vector2(len / RoofTile, 0), new Vector2(len / RoofTile, slant / RoofTile), new Vector2(0, slant / RoofTile),
                          new Vector3(s * rh, w / 2, 0));
                Beam(parent, e0 + new Vector3(0, -0.04f, 0.03f), r0 + new Vector3(0, -0.04f, 0.03f), 0.12f, 0.1f, TimberMat);
            }
        }

        // Window boxes, banners, signs and awnings, placed from the facade layouts.
        void Decorate(Transform go, House h, TownArt.Facade gf, TownArt.Facade uf, float x0, float zG, float zU)
        {
            int n = 0;
            if (h.WindowBoxes && uf != null)
                foreach (var r in uf.WindowRects)
                {
                    if ((n++ + h.Seed) % 3 == 2) continue;
                    WindowBox(go, new Vector3(x0 + r.center.x, h.Ground + r.y, zU), r.width, n + h.Seed);
                }
            if (h.WindowBoxes)
                foreach (var r in gf.WindowRects)
                    if ((n++ + h.Seed) % 2 == 0) WindowBox(go, new Vector3(x0 + r.center.x, r.y, zG), r.width, n + h.Seed);

            for (int i = 0; i < h.Banners; i++)
            {
                float bx = x0 + h.W * (h.Banners == 1 ? 0.5f : (i == 0 ? 0.32f : 0.68f));
                float by = h.Ground + 0.25f;
                var s = Sprite("Banner", go, banner, new Vector3(bx, by, zU - 0.06f), 2.4f, false);
                Box("BannerPole", go, new Vector3(bx, by + 2.42f, zU - 0.14f), new Vector3(1.1f, 0.06f, 0.06f), IronMat);
            }

            if (!string.IsNullOrEmpty(h.Sign) && gf.DoorRect.width > 0f)
            {
                float sx = x0 + gf.DoorRect.xMax + 0.55f;
                if (sx > x0 + h.W - 0.4f) sx = x0 + gf.DoorRect.xMin - 0.55f;
                float sy = h.Ground - 0.35f;
                Box("SignBracket", go, new Vector3(sx, sy, zG - 0.45f), new Vector3(0.05f, 0.05f, 0.9f), IronMat);
                Box("SignBrace", go, new Vector3(sx, sy - 0.25f, zG - 0.2f), new Vector3(0.04f, 0.04f, 0.6f), IronMat, false, Quaternion.Euler(-40f, 0f, 0f));
                Sprite("Sign", go, signs[h.Sign], new Vector3(sx, sy - 0.85f, zG - 0.85f), 0.8f, false);
            }

            if (h.Shop && gf.ShopRect.width > 0f)
            {
                var r = gf.ShopRect;
                float ax0 = x0 + r.xMin - 0.25f, aw = r.width + 0.5f;
                float yBack = r.yMax + 0.35f, yFront = r.yMax - 0.25f;
                var k = new Kit();
                k.Quad(new Vector3(ax0, yFront, zG - 1.1f), new Vector3(ax0 + aw, yFront, zG - 1.1f),
                       new Vector3(ax0 + aw, yBack, zG), new Vector3(ax0, yBack, zG),
                       Vector2.zero, new Vector2(aw / 0.8f, 0f), new Vector2(aw / 0.8f, 1f), new Vector2(0f, 1f), new Vector3(0f, 1f, -0.6f));
                var a = new GameObject("Awning");
                a.transform.SetParent(go, false);
                a.AddComponent<MeshFilter>().sharedMesh = k.Build("Awning");
                var mr = a.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Mat(awning, true);
                mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            }
        }

        void WindowBox(Transform parent, Vector3 sillCenter, float width, int seed)
        {
            Box("WindowBox", parent, sillCenter + new Vector3(0f, -0.2f, -0.14f), new Vector3(width + 0.12f, 0.2f, 0.26f), WoodMat);
            Sprite("Flowers", parent, flowers[seed % flowers.Length], sillCenter + new Vector3(0f, -0.16f, -0.22f), 0.42f, false, false, width + 0.3f);
        }

        // ------------------------------------------------------------------ the tower and town wall

        void Tower()
        {
            var t = new GameObject("Tower").transform;
            t.SetParent(root, false);
            var b = new Batch();
            const float x0 = 20.5f, w = 5.4f, zf = 0.6f, d = 5.4f, hgt = 13f;
            var gf = new TownArt.Facade { Width = w, Height = 3.2f, Stone = true, Windows = 0, DoorAt = 0.5f, Seed = 71 };
            Face(b[Mat(TownArt.GroundFacade(gf, "tower_ground"))], new Vector3(x0, 0f, zf), Vector3.right, Vector3.up, w, 3.2f, Vector3.back);
            var uf = new TownArt.Facade { Width = w, Height = hgt - 3.2f, Stone = true, Floors = 3, Windows = 1, Shutter = Palette.ShutterBlue, Seed = 72 };
            Face(b[Mat(TownArt.UpperFacade(uf, "tower_upper"))], new Vector3(x0, 3.2f, zf), Vector3.right, Vector3.up, w, hgt - 3.2f, Vector3.back);
            Face(b[Mat(stone)], new Vector3(x0, 0f, zf + d), Vector3.back, Vector3.up, d, hgt, Vector3.left, 3.2f);
            // Corbelled parapet with merlons, then a pointed slate roof.
            Box("Parapet", t, new Vector3(x0 + w / 2, hgt + 0.3f, zf + d / 2), new Vector3(w + 0.6f, 0.6f, d + 0.6f), StoneLightMat);
            for (int i = 0; i < 5; i++)
            {
                Box("Merlon", t, new Vector3(x0 - 0.1f + i * (w + 0.2f) / 4f, hgt + 0.95f, zf - 0.2f), new Vector3(0.55f, 0.7f, 0.3f), StoneLightMat);
                Box("Merlon", t, new Vector3(x0 - 0.2f, hgt + 0.95f, zf - 0.1f + i * (d + 0.2f) / 4f), new Vector3(0.3f, 0.7f, 0.55f), StoneLightMat);
            }
            Pyramid(b, Mat(slate), new Vector3(x0 + w / 2, hgt + 0.6f, zf + d / 2), w - 0.4f, d - 0.4f, 5.5f);
            Box("FlagPole", t, new Vector3(x0 + w / 2, hgt + 7.2f, zf + d / 2), new Vector3(0.08f, 2.4f, 0.08f), IronMat);
            var flag = Sprite("Flag", t, banner, new Vector3(x0 + w / 2 + 0.55f, hgt + 6.6f, zf + d / 2), 1.6f, false);
            flag.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            // Banners and ivy on the tower front
            Sprite("Banner", t, banner, new Vector3(x0 + 1.2f, 4.2f, zf - 0.06f), 2.6f, false);
            Sprite("Banner", t, banner, new Vector3(x0 + w - 1.2f, 4.2f, zf - 0.06f), 2.6f, false);
            Sprite("Ivy", t, ivy, new Vector3(x0 + 0.5f, 0f, zf - 0.04f), 4.5f, false);
            Sprite("Ivy", t, ivy, new Vector3(x0 + 0.1f, 0f, zf + 1.6f), 3.6f, false).transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // The town wall runs from the tower toward the camera, framing the right side.
            const float wx = 21.2f, wz0 = -16f, wz1 = 0.6f, wh = 4.2f;
            Face(b[Mat(stone)], new Vector3(wx, 0f, wz1), Vector3.back, Vector3.up, wz1 - wz0, wh, Vector3.left, 3.2f);
            Face(b[Mat(slabs)], new Vector3(wx, wh, wz1), Vector3.back, Vector3.right, wz1 - wz0, 1.6f, Vector3.up, 3.2f);
            for (float z = wz1 - 0.6f; z > wz0; z -= 1.3f)
                Box("Merlon", t, new Vector3(wx + 0.15f, wh + 0.4f, z), new Vector3(0.35f, 0.8f, 0.7f), StoneLightMat);
            b.Flush(t, "Tower");
        }

        // ------------------------------------------------------------------ fountain

        void Fountain(Vector3 c)
        {
            var f = new GameObject("Fountain").transform;
            f.SetParent(root, false);   // stays at the origin: the parts are placed in world space
            const int sides = 8;
            const float R = 1.7f;
            float seg = 2f * R * Mathf.Tan(Mathf.PI / sides);
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / sides;
                var p = c + new Vector3(Mathf.Cos(a) * R, 0.3f, Mathf.Sin(a) * R);
                Box("Rim", f, p, new Vector3(seg + 0.06f, 0.6f, 0.36f), Mat(slabs), false, Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f));
            }
            var k = new Kit();
            var pts = new Vector3[sides];
            var uvs = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                pts[i] = c + new Vector3(Mathf.Cos(a) * R, 0.45f, Mathf.Sin(a) * R);
                uvs[i] = new Vector2(pts[i].x, pts[i].z) / 1.6f;
            }
            k.Poly(pts, uvs, Vector3.up);
            var wgo = new GameObject("Water");
            wgo.transform.SetParent(f, false);
            wgo.AddComponent<MeshFilter>().sharedMesh = k.Build("FountainWater");
            wgo.AddComponent<MeshRenderer>().sharedMaterial = Mat(water, false, 0.85f);
            Box("Pedestal", f, c + new Vector3(0f, 0.8f, 0f), new Vector3(0.45f, 1.6f, 0.45f), StoneLightMat);
            Box("Bowl", f, c + new Vector3(0f, 1.55f, 0f), new Vector3(1.4f, 0.22f, 1.4f), StoneLightMat);
            Box("BowlWater", f, c + new Vector3(0f, 1.67f, 0f), new Vector3(1.2f, 0.04f, 1.2f), Mat(water, false, 0.85f));
            Box("Finial", f, c + new Vector3(0f, 1.95f, 0f), new Vector3(0.22f, 0.6f, 0.22f), StoneLightMat);
            var col = f.gameObject.AddComponent<CapsuleCollider>();
            col.center = c + new Vector3(0f, 1f, 0f);
            col.radius = R + 0.25f;
            col.height = 2f;
            col.direction = 1;
        }

        // ------------------------------------------------------------------ props

        void Props()
        {
            var p = new GameObject("Props").transform;
            p.SetParent(root, false);

            Tree(p, new Vector3(-22.6f, 0f, 3.0f), 1.25f, 0);
            Tree(p, new Vector3(-9.2f, 0f, 4.4f), 0.85f, 1);
            Tree(p, new Vector3(8.0f, 0f, 4.5f), 0.8f, 2);
            SquareDetails(p);

            // Market stall in front of the bakery
            var stall = new GameObject("MarketStall").transform;
            stall.SetParent(p, false);
            float sx = -15.5f, sz = 2.6f;
            foreach (var o in new[] { new Vector2(-1.2f, -0.5f), new Vector2(1.2f, -0.5f), new Vector2(-1.2f, 0.5f), new Vector2(1.2f, 0.5f) })
                Box("Post", stall, new Vector3(sx + o.x, 1.1f, sz + o.y), new Vector3(0.12f, 2.2f, 0.12f), WoodMat);
            Box("Counter", stall, new Vector3(sx, 0.45f, sz - 0.1f), new Vector3(2.5f, 0.9f, 0.9f), Mat(planks), true);
            var k = new Kit();
            k.Quad(new Vector3(sx - 1.5f, 2.0f, sz - 0.9f), new Vector3(sx + 1.5f, 2.0f, sz - 0.9f), new Vector3(sx + 1.5f, 2.5f, sz + 0.7f), new Vector3(sx - 1.5f, 2.5f, sz + 0.7f),
                   Vector2.zero, new Vector2(3f / 0.8f, 0f), new Vector2(3f / 0.8f, 1f), new Vector2(0f, 1f), new Vector3(0f, 1f, -0.3f));
            var aw = new GameObject("StallAwning");
            aw.transform.SetParent(stall, false);
            aw.AddComponent<MeshFilter>().sharedMesh = k.Build("StallAwning");
            aw.AddComponent<MeshRenderer>().sharedMaterial = Mat(awning, true);
            Color[] produce = { Palette.VillagerOchre, Palette.Leaf, Palette.RoofTerracotta, Palette.FlowerViolet };
            for (int i = 0; i < 4; i++)
            {
                var basket = new Vector3(sx - 0.9f + i * 0.6f, 0.95f, sz - 0.2f);
                Box("Basket", stall, basket, new Vector3(0.5f, 0.14f, 0.4f), WoodMat);
                Box("Produce", stall, basket + Vector3.up * 0.1f, new Vector3(0.42f, 0.1f, 0.32f), Solid("produce" + i, produce[i], 0.3f));
            }

            // Barrels and crates by the tavern and the smithy
            foreach (var bp in new[] { new Vector3(-9.6f, 0f, 3.9f), new Vector3(-9.0f, 0f, 4.2f), new Vector3(-27.8f, 0f, 4.0f), new Vector3(13.8f, 0f, 4.0f) })
            {
                var s = Sprite("Barrel", p, barrel, bp, 1.0f, true, true);
                var cc = s.AddComponent<CapsuleCollider>();
                cc.center = new Vector3(0f, 0.5f, 0f); cc.radius = 0.35f; cc.height = 1f;
            }
            foreach (var cp in new[] { new Vector3(-28.6f, 0.35f, 3.7f), new Vector3(14.6f, 0.35f, 3.8f), new Vector3(14.4f, 0.95f, 3.85f) })
                Box("Crate", p, cp, new Vector3(0.7f, 0.7f, 0.7f), Mat(planks), true);

            // Flower planters along the walk
            foreach (var px in new[] { -30f, -1f, 6.2f, 15.6f, 27.5f })
            {
                Box("Planter", p, new Vector3(px, 0.25f, 3.6f), new Vector3(1.4f, 0.5f, 0.6f), StoneLightMat, true);
                Sprite("Bush", p, bushes[(int)Mathf.Abs(px) % 2], new Vector3(px, 0.4f, 3.6f), 0.8f, true, false, 1.5f);
                Sprite("Flowers", p, flowers[(int)Mathf.Abs(px) % 3], new Vector3(px, 0.45f, 3.3f), 0.45f, true, false, 1.3f);
            }

            // Iron street lamps (the early-modern touch)
            foreach (var lx in new[] { -18f, -2.2f, 13f })
            {
                var lamp = new GameObject("Lamp").transform;
                lamp.SetParent(p, false);
                Box("Base", lamp, new Vector3(lx, 0.15f, 3.1f), new Vector3(0.35f, 0.3f, 0.35f), IronMat, true);
                Box("Post", lamp, new Vector3(lx, 1.75f, 3.1f), new Vector3(0.1f, 3.2f, 0.1f), IronMat);
                Box("Arm", lamp, new Vector3(lx + 0.3f, 3.3f, 3.1f), new Vector3(0.6f, 0.06f, 0.06f), IronMat);
                Box("Lantern", lamp, new Vector3(lx + 0.55f, 3.0f, 3.1f), new Vector3(0.28f, 0.42f, 0.28f), Solid("lantern_glass", Color.Lerp(Palette.Glass, Palette.Sun, 0.45f), 0.8f));
                Box("LanternCap", lamp, new Vector3(lx + 0.55f, 3.25f, 3.1f), new Vector3(0.36f, 0.08f, 0.36f), IronMat);
            }

            // A notice board by the fountain
            Box("BoardPostL", p, new Vector3(-2.9f, 0.9f, 3.3f), new Vector3(0.1f, 1.8f, 0.1f), WoodMat);
            Box("BoardPostR", p, new Vector3(-1.7f, 0.9f, 3.3f), new Vector3(0.1f, 1.8f, 0.1f), WoodMat);
            Box("Board", p, new Vector3(-2.3f, 1.35f, 3.28f), new Vector3(1.3f, 0.8f, 0.06f), Mat(planks));
            Box("Notice", p, new Vector3(-2.5f, 1.4f, 3.24f), new Vector3(0.35f, 0.45f, 0.02f), Solid("paper", Palette.Cloth));
            Box("Notice", p, new Vector3(-2.0f, 1.3f, 3.24f), new Vector3(0.3f, 0.35f, 0.02f), Solid("paper", Palette.Cloth));
        }

        // A slab disc around the fountain, a hay cart and benches: things to look at in the open square.
        void SquareDetails(Transform p)
        {
            var k = new Kit();
            const int n = 16;
            var c = new Vector3(-6.5f, 0.015f, 0.6f);
            var pts = new Vector3[n];
            var uvs = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                pts[i] = c + new Vector3(Mathf.Cos(a) * 3.1f, 0f, Mathf.Sin(a) * 3.1f);
                uvs[i] = new Vector2(pts[i].x, pts[i].z) / 3.2f;
            }
            k.Poly(pts, uvs, Vector3.up);
            var disc = new GameObject("FountainSlabs");
            disc.transform.SetParent(p, false);
            disc.AddComponent<MeshFilter>().sharedMesh = k.Build("FountainSlabs");
            disc.AddComponent<MeshRenderer>().sharedMaterial = Mat(slabs);

            // Hay cart
            var cart = new GameObject("HayCart").transform;
            cart.SetParent(p, false);
            var cp = new Vector3(14.2f, 0f, -2.4f);
            Box("Bed", cart, cp + new Vector3(0f, 0.75f, 0f), new Vector3(2.2f, 0.5f, 1.2f), Mat(planks), true);
            Box("Hay", cart, cp + new Vector3(0f, 1.15f, 0f), new Vector3(2.0f, 0.4f, 1.05f), Solid("hay", Color.Lerp(Palette.VillagerOchre, Palette.PlasterWarm, 0.4f), 0.05f));
            Box("Hay", cart, cp + new Vector3(-0.3f, 1.42f, 0.05f), new Vector3(1.1f, 0.25f, 0.8f), Solid("hay", Palette.VillagerOchre, 0.05f));
            Beam(cart, cp + new Vector3(-1.1f, 0.65f, -0.35f), cp + new Vector3(-2.4f, 0.35f, -0.35f), 0.08f, 0.08f, WoodMat);
            Beam(cart, cp + new Vector3(-1.1f, 0.65f, 0.35f), cp + new Vector3(-2.4f, 0.35f, 0.35f), 0.08f, 0.08f, WoodMat);
            foreach (float wz in new[] { -0.66f, 0.66f })
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(wheel.GetComponent<Collider>());
                wheel.name = "Wheel";
                wheel.transform.SetParent(cart, false);
                wheel.transform.position = cp + new Vector3(0.3f, 0.48f, wz);
                wheel.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                wheel.transform.localScale = new Vector3(0.95f, 0.05f, 0.95f);
                wheel.GetComponent<MeshRenderer>().sharedMaterial = Solid("wheel", Palette.WoodDark);
            }

            // Benches facing the fountain
            foreach (var bp in new[] { new Vector3(-11.4f, 0f, -2.6f), new Vector3(-1.6f, 0f, -2.9f) })
            {
                var bench = new GameObject("Bench").transform;
                bench.SetParent(p, false);
                Box("Seat", bench, bp + new Vector3(0f, 0.45f, 0f), new Vector3(1.7f, 0.08f, 0.45f), Mat(planks), true);
                Box("Back", bench, bp + new Vector3(0f, 0.8f, -0.22f), new Vector3(1.7f, 0.35f, 0.06f), Mat(planks));
                foreach (float lx in new[] { -0.7f, 0.7f })
                    Box("Leg", bench, bp + new Vector3(lx, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.4f), IronMat);
            }

            // Sacks and a crate stack by the stall
            Box("Sack", p, new Vector3(-17.4f, 0.3f, 2.4f), new Vector3(0.6f, 0.6f, 0.5f), Solid("sack", Color.Lerp(Palette.Cloth, Palette.Wood, 0.35f), 0.05f), true);
            Box("Sack", p, new Vector3(-17.0f, 0.25f, 1.9f), new Vector3(0.55f, 0.5f, 0.45f), Solid("sack", Color.Lerp(Palette.Cloth, Palette.Wood, 0.35f), 0.05f), true);
        }

        void Tree(Transform parent, Vector3 pos, float scale, int seed)
        {
            var t = new GameObject("Tree").transform;
            t.SetParent(parent, false);
            Sprite("Trunk", t, trunk, pos, 4.2f * scale, true, true);
            var crowns3 = new[] { new Vector3(0f, 3.0f, 0.1f), new Vector3(-1.2f, 4.2f, 0.2f), new Vector3(1.1f, 4.5f, 0.15f), new Vector3(0f, 5.6f, 0.25f) };
            for (int i = 0; i < crowns3.Length; i++)
            {
                var c = crowns3[i] * scale;
                Sprite("Crown", t, crowns[(i + seed) % crowns.Length], pos + new Vector3(c.x, c.y, c.z - 0.05f * i), 3.4f * scale, true);
            }
            var col = t.gameObject.AddComponent<CapsuleCollider>();
            col.center = pos + new Vector3(0f, 1f, 0f);
            col.radius = 0.4f * scale;
            col.height = 2f;
        }

        // ------------------------------------------------------------------ foreground and light

        void Foreground()
        {
            // A stone balustrade along the bottom of the view; it sits out of focus and frames the square.
            var f = new GameObject("Balustrade").transform;
            f.SetParent(root, false);
            const float z = -5.9f;
            Box("Base", f, new Vector3(0f, 0.15f, z), new Vector3(90f, 0.3f, 0.7f), Mat(slabs));
            Box("Rail", f, new Vector3(0f, 1.05f, z), new Vector3(90f, 0.2f, 0.55f), StoneLightMat);
            for (float x = -44f; x <= 44f; x += 0.55f)
            {
                bool pillar = Mathf.Abs(Mathf.Repeat(x + 44f, 6.6f)) < 0.3f;
                Box(pillar ? "Pillar" : "Baluster", f, new Vector3(x, 0.6f, z),
                    pillar ? new Vector3(0.5f, 1.2f, 0.6f) : new Vector3(0.16f, 0.75f, 0.16f), StoneLightMat);
            }
            for (float x = -40f; x <= 40f; x += 7.3f)
            {
                Sprite("Bush", f, bushes[(int)Mathf.Abs(x) % 2], new Vector3(x + 1.8f, 0f, z - 0.7f), 1.6f, true, false, 2.8f);
                Sprite("Bush", f, bushes[((int)Mathf.Abs(x) + 1) % 2], new Vector3(x - 1.2f, 0f, z - 0.9f), 1.2f, true, false, 2.1f);
                Sprite("Flowers", f, flowers[(int)Mathf.Abs(x) % 3], new Vector3(x + 4.2f, 0f, z - 0.6f), 0.7f, true, false, 2.2f);
            }
        }

        void Shafts()
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "LightShaft" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", shaft);
            m.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f, 0.6f));
            AssetDatabase.CreateAsset(m, MatDir + "/LightShaft.mat");
            var s = new GameObject("LightShafts").transform;
            s.SetParent(root, false);
            foreach (var p in new[] { new Vector3(-16f, 6f, 4.6f), new Vector3(-7.8f, 6.5f, 4.8f), new Vector3(1.0f, 6f, 4.6f), new Vector3(14.5f, 6.2f, 4.7f) })
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Shaft";
                q.transform.SetParent(s, false);
                q.transform.position = p;
                q.transform.rotation = Quaternion.Euler(0f, 0f, 28f);
                q.transform.localScale = new Vector3(2.4f, 13f, 1f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
