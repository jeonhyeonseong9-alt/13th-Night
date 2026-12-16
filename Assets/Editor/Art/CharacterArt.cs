using ThirteenthNight.Combat;
using UnityEngine;
using static ThirteenthNight.EditorTools.Art.Px;

namespace ThirteenthNight.EditorTools.Art
{
    // Draws every character sprite from code, in the palette only.
    //   Hero  : a young swordsman in a crimson cape over a steel cuirass (side view with a walk cycle,
    //           back view in five duel poses).
    //   Knight: a royal guard in plate armour with a blue tabard and a white plume
    //           (side view, front view in five duel poses).
    //   Townsfolk: four villagers seen from the front (merchant, baker woman, old gentleman, child).
    // Light comes from the upper left, as in the scene.
    public static class CharacterArt
    {
        static string Dir => PixelCanvas.CharDir;

        static Ramp R(Color c, float k = 1f) => Ramp.Of(c, k);
        static Ramp Darker(Color c, float t) => Ramp.Of(Color.Lerp(c, Palette.Shadow, t));

        // ------------------------------------------------------------------ hero, side view

        public static Texture2D HeroSideIdle() => HeroSide("hero_side", 2, -2, 0, 0);

        public static Texture2D[] HeroWalk()
        {
            int[] front = { 5, 0, -4, 0 };
            int[] back = { -4, 0, 5, 0 };
            int[] bob = { 0, 1, 0, 1 };
            int[] wave = { 0, 1, 0, -1 };
            var frames = new Texture2D[4];
            for (int i = 0; i < 4; i++) frames[i] = HeroSide("hero_walk" + i, front[i], back[i], bob[i], wave[i]);
            return frames;
        }

        static Texture2D HeroSide(string name, int frontFoot, int backFoot, int bob, int wave)
        {
            var c = new PixelCanvas(48, 64);
            int b = bob;
            Vector2 U(float x, float y) => V(x, y + b); // upper body moves with the bob

            // Cape behind everything, its hem trailing and waving.
            c.Paint(c.NewMask().Poly(U(23, 44), U(17, 43), U(12, 36), V(8 - wave, 22), V(4 - wave, 9), V(9, 6 + wave),
                V(14, 8), V(19, 7 - wave), V(23, 11), U(24, 24), U(25, 40)), R(Palette.Cape), 3);

            // Far leg (in shade) and its boot.
            var farLeg = Darker(Palette.Trousers, 0.25f);
            c.Paint(c.NewMask().Capsule(2.6f, U(23, 23), V(23 + backFoot, 6)), farLeg);
            Boot(c, 23 + backFoot, Darker(Palette.Leather, 0.25f));

            // Tunic skirt.
            c.Paint(c.NewMask().Poly(U(17, 28), U(30, 28), V(32, 15 + b), V(16, 15 + b)), R(Palette.Tunic), 2);

            // Near leg and boot.
            c.Paint(c.NewMask().Capsule(2.6f, U(26, 21), V(26 + frontFoot, 6)), R(Palette.Trousers));
            Boot(c, 26 + frontFoot, R(Palette.Leather));

            // Cuirass, belt with a brass buckle.
            c.Paint(c.NewMask().Poly(U(17, 27), U(31, 27), U(32, 36), U(30, 44), U(19, 44), U(17, 38)), R(Palette.Steel), 3);
            c.Paint(c.NewMask().Rect(17, 25 + b, 31, 27 + b), R(Palette.Leather), 1);
            c.Paint(c.NewMask().Rect(27, 25 + b, 29, 27 + b), R(Palette.Brass), 0);

            // The cape wraps over the shoulder.
            c.Paint(c.NewMask().Poly(U(18, 45), U(26, 46), U(25, 41), U(20, 39)), R(Palette.Cape), 1);

            Head(c, b, true);

            // Near arm, pauldron and gauntlet, sword lowered forward.
            c.Paint(c.NewMask().Ellipse(24, 42.5f + b, 4.6f, 3.6f), R(Palette.Steel), 2);
            c.Paint(c.NewMask().Capsule(2.2f, U(25, 39), U(28, 34), U(32, 31)), R(Palette.Leather), 1);
            Sword(c, U(34, 29), V(46, 5 + b));
            c.Paint(c.NewMask().Ellipse(33, 30.5f + b, 2.6f, 2.6f), R(Palette.Steel), 1);
            return c.Save(Dir, name);
        }

        static void Boot(PixelCanvas c, int fx, Ramp r)
        {
            c.Paint(c.NewMask().Rect(fx - 3, 0, fx + 3, 7).Rect(fx + 3, 0, fx + 5, 3), r, 2);
        }

        // Side-view head facing right, warm brown hair.
        static void Head(PixelCanvas c, int b, bool side)
        {
            c.Paint(c.NewMask().Ellipse(23, 54 + b, 7.5f, 7f), R(Palette.HeroHair), 2);               // hair mass behind
            c.Paint(c.NewMask().Ellipse(27.5f, 51 + b, 5.5f, 6f), R(Palette.Skin), 2);                // face
            c.Paint(c.NewMask().Poly(V(16, 52 + b), V(18, 60 + b), V(25, 62 + b), V(32, 60 + b), V(34.5f, 55 + b),
                V(31, 56 + b), V(29, 53.5f + b), V(26.5f, 55.5f + b), V(23.5f, 52 + b), V(20, 49 + b)), R(Palette.HeroHair), 2);
            c.Rect(24, 50 + b, 24, 52 + b, Ramp.Of(Palette.Skin).Dark);                               // ear
            c.Rect(31, 51 + b, 31, 53 + b, Palette.HairDark);                                         // eye
            c.Set(32, 49 + b, Ramp.Of(Palette.Skin).Dark);                                            // mouth hint
        }

        // A sword drawn into a sprite (field views).
        static void Sword(PixelCanvas c, Vector2 hilt, Vector2 tip)
        {
            var dir = (tip - hilt).normalized;
            var n = new Vector2(-dir.y, dir.x);
            var blade = R(Palette.Blade);
            c.Paint(c.NewMask().Capsule(1.1f, hilt + dir * 2f, tip), blade, 1, true, 1);
            c.Line(hilt.x + dir.x * 3 + n.x * 0.4f, hilt.y + dir.y * 3, tip.x - dir.x * 2, tip.y - dir.y * 2, blade.Hi);
            c.Paint(c.NewMask().Capsule(1.2f, hilt + n * 3f, hilt - n * 3f), R(Palette.Brass), 0);      // crossguard
            c.Paint(c.NewMask().Capsule(1.1f, hilt, hilt - dir * 4f), R(Palette.Hilt), 0);              // grip
        }

        // ------------------------------------------------------------------ hero, back view (duel)

        static readonly string[] PoseNames = { "guard", "high", "low", "left", "right" };

        public static Texture2D[] HeroBackPoses()
        {
            var result = new Texture2D[5];
            for (int p = 0; p < 5; p++)
            {
                var c = new PixelCanvas(48, 68);
                var hand = PoseLayout.HeroHands[p];

                // Legs and boots below the cape.
                c.Paint(c.NewMask().Capsule(2.8f, V(19, 22), V(19, 6)), R(Palette.Trousers));
                c.Paint(c.NewMask().Capsule(2.8f, V(29, 22), V(29, 6)), R(Palette.Trousers));
                c.Paint(c.NewMask().Rect(16, 0, 22, 7), R(Palette.Leather), 2);
                c.Paint(c.NewMask().Rect(26, 0, 32, 7), R(Palette.Leather), 2);

                // The cape: wide, heavy, with folds.
                var cape = c.NewMask().Poly(V(13, 46), V(35, 46), V(38, 30), V(40, 12), V(36, 8), V(30, 10.5f), V(24, 7.5f),
                    V(18, 10.5f), V(12, 8), V(8, 12), V(10, 30));
                var capeR = R(Palette.Cape);
                c.Paint(cape, capeR, 4);
                foreach (var f in new[] { (17f, 40f, 15f, 11f), (24f, 42f, 24f, 9f), (31f, 40f, 33f, 11f) })
                {
                    var fold = c.NewMask().Capsule(0.6f, V(f.Item1, f.Item2), V(f.Item3, f.Item4)).Intersect(cape);
                    c.PaintFlat(fold, capeR.Dark, capeR.Dark);
                    var lit = c.NewMask().Capsule(0.6f, V(f.Item1 - 1, f.Item2 - 2), V(f.Item3 - 1, f.Item4 + 1)).Intersect(cape);
                    c.PaintFlat(lit, capeR.Lit, capeR.Lit);
                }
                c.Paint(c.NewMask().Ellipse(24, 46, 12, 3.5f), capeR, 1);                                    // collar

                // Shoulders and head.
                c.Paint(c.NewMask().Ellipse(14, 45, 4.6f, 3.6f), R(Palette.Steel), 2);
                c.Paint(c.NewMask().Ellipse(34, 45, 4.6f, 3.6f), R(Palette.Steel), 2);
                c.Paint(c.NewMask().Ellipse(24, 55, 7.5f, 7.6f), R(Palette.HeroHair), 3);
                c.Paint(c.NewMask().Poly(V(18, 50), V(30, 50), V(28, 46.5f), V(24, 48), V(20, 46.5f)), R(Palette.HeroHair), 1); // nape
                c.Set(16, 53, Palette.Skin); c.Set(16, 54, Palette.Skin);                                      // ears
                c.Set(32, 53, Palette.Skin); c.Set(32, 54, Palette.Skin);

                // Arms reach the hands; an arm whose hand is across the body is hidden in front of it.
                ArmTo(c, PoseLayout.HeroShoulderL, hand, 24f, -1, R(Palette.Leather), R(Palette.Steel), 2.3f, 2.6f);
                ArmTo(c, PoseLayout.HeroShoulderR, hand, 24f, 1, R(Palette.Leather), R(Palette.Steel), 2.3f, 2.6f);
                result[p] = c.Save(Dir, "hero_back_" + PoseNames[p]);
            }
            return result;
        }

        // side: -1 left shoulder, +1 right shoulder. Hidden when the hand is far across the body.
        static void ArmTo(PixelCanvas c, Vector2 shoulder, Vector2 hand, float centerX, int side, Ramp sleeve, Ramp glove,
                          float r, float gr, bool alwaysShow = false)
        {
            if (!alwaysShow && (hand.x - centerX) * side < -6f) return;
            var mid = (shoulder + hand) * 0.5f;
            var along = (hand - shoulder).normalized;
            var outward = new Vector2(-along.y, along.x);
            if (Vector2.Dot(outward, new Vector2(side, 0f)) < 0f) outward = -outward;
            var elbow = mid + outward * Mathf.Min(3f, (hand - shoulder).magnitude * 0.2f);
            // Hands below the shoulders: the upper arm hangs down, the forearm reaches forward to the grip.
            if (hand.y < shoulder.y - 4f)
                elbow = new Vector2(shoulder.x + side * 1.5f, Mathf.Max(hand.y + 2f, shoulder.y - 10f));
            c.Paint(c.NewMask().Capsule(r, shoulder, elbow, hand), sleeve, 1);
            // A steel bracer on the forearm.
            c.Paint(c.NewMask().Capsule(r + 0.3f, Vector2.Lerp(elbow, hand, 0.45f), Vector2.Lerp(elbow, hand, 0.8f)), glove, 1);
            c.Paint(c.NewMask().Ellipse(hand.x, hand.y, gr, gr), glove, 1);
        }

        // ------------------------------------------------------------------ knight

        public static Texture2D KnightSide()
        {
            var c = new PixelCanvas(56, 76);
            var steel = R(Palette.KnightSteel);
            // Plume behind the helmet.
            c.Paint(c.NewMask().Capsule(2.3f, V(28, 72), V(23, 75), V(17, 74), V(12, 70)), R(Palette.Plume), 1);
            // Far leg, chainmail skirt, near leg.
            c.Paint(c.NewMask().Capsule(3f, V(26, 24), V(24, 6)), Darker(Palette.KnightSteel, 0.25f));
            c.Paint(c.NewMask().Rect(19, 0, 28, 5), Darker(Palette.KnightSteel, 0.3f), 1);
            Chain(c, c.NewMask().Poly(V(20, 33), V(36, 33), V(38, 19), V(19, 19)));
            c.Paint(c.NewMask().Capsule(3f, V(31, 24), V(33, 6)), steel);
            c.Paint(c.NewMask().Rect(29, 0, 39, 5), steel, 1);
            c.Paint(c.NewMask().Ellipse(32, 15, 3, 3), steel, 1);
            // Breastplate and the tabard's visible front.
            c.Paint(c.NewMask().Poly(V(20, 32), V(36, 32), V(37, 50), V(33, 56), V(23, 56), V(20, 50)), steel, 3);
            var tab = c.NewMask().Poly(V(28, 54), V(36, 54), V(38, 17), V(31, 15), V(28, 17));
            c.Paint(tab, R(Palette.KnightTabard), 2);
            c.Paint(c.NewMask().Rect(33, 36, 34, 46).Rect(31, 41, 36, 42), R(Palette.KnightTrim), 0);
            c.Paint(c.NewMask().Rect(20, 30, 37, 32), R(Palette.Leather), 1);
            // Helmet: rounded bascinet, visor slit facing right.
            c.Paint(c.NewMask().Ellipse(29, 64, 7.2f, 8.6f), steel, 3);
            c.Paint(c.NewMask().Rect(31, 63, 36, 65), R(Palette.Visor), 0, false);
            c.Line(30, 58, 36, 61, steel.Dark);
            c.Paint(c.NewMask().Ellipse(28, 56, 6, 2.5f), steel, 1);                                        // gorget
            // Pauldron, arm and gauntlet, sword lowered.
            c.Paint(c.NewMask().Ellipse(27, 51, 6.2f, 5.2f), steel, 2);
            c.Paint(c.NewMask().Ellipse(27, 47, 5f, 3f), steel, 1);
            c.Paint(c.NewMask().Capsule(2.8f, V(28, 46), V(31, 40), V(36, 37)), steel, 2);
            Sword(c, V(38, 36), V(53, 9));
            c.Paint(c.NewMask().Ellipse(37, 37, 3.1f, 3.1f), Darker(Palette.KnightSteel, 0.2f), 1);
            return c.Save(Dir, "knight_side");
        }

        public static Texture2D[] KnightFrontPoses()
        {
            var result = new Texture2D[5];
            var steel = R(Palette.KnightSteel);
            for (int p = 0; p < 5; p++)
            {
                var c = new PixelCanvas(56, 76);
                var hand = PoseLayout.EnemyHands[p];

                // Plume, legs, chainmail.
                c.Paint(c.NewMask().Capsule(2.2f, V(28, 72), V(31, 75), V(37, 75.5f), V(42, 72)), R(Palette.Plume), 1);
                c.Paint(c.NewMask().Capsule(3.2f, V(22, 24), V(22, 6)), steel);
                c.Paint(c.NewMask().Capsule(3.2f, V(34, 24), V(34, 6)), steel);
                c.Paint(c.NewMask().Rect(17, 0, 26, 5), Darker(Palette.KnightSteel, 0.15f), 1);
                c.Paint(c.NewMask().Rect(30, 0, 39, 5), Darker(Palette.KnightSteel, 0.15f), 1);
                c.Paint(c.NewMask().Ellipse(22, 15, 3.2f, 3f), steel, 1);
                c.Paint(c.NewMask().Ellipse(34, 15, 3.2f, 3f), steel, 1);
                Chain(c, c.NewMask().Poly(V(15, 33), V(41, 33), V(43, 19), V(13, 19)));

                // Breastplate, tabard with the royal emblem, belt.
                c.Paint(c.NewMask().Poly(V(14, 32), V(42, 32), V(44, 50), V(39, 56), V(17, 56), V(12, 50)), steel, 3);
                var tab = c.NewMask().Poly(V(20, 54), V(36, 54), V(37.5f, 17), V(28, 14), V(18.5f, 17));
                c.Paint(tab, R(Palette.KnightTabard), 3);
                var trim = R(Palette.KnightTrim);
                c.Paint(c.NewMask().Rect(27, 27, 29, 45).Rect(23, 38, 33, 40), trim, 0);                  // cross
                c.Paint(c.NewMask().Rect(26, 47, 30, 48).Rect(26, 49, 26, 50).Rect(28, 49, 28, 51).Rect(30, 49, 30, 50), trim, 0); // crown
                c.Paint(c.NewMask().Rect(16, 30, 40, 32), R(Palette.Leather), 1);
                c.Paint(c.NewMask().Rect(26, 30, 30, 32), R(Palette.Brass), 0);

                // Pauldrons, gorget, helmet with a visor slit.
                foreach (int sx in new[] { 14, 42 })
                {
                    c.Paint(c.NewMask().Ellipse(sx, 52, 6.4f, 5.2f), steel, 2);
                    c.Paint(c.NewMask().Ellipse(sx, 47.5f, 5.2f, 3f), steel, 1);
                }
                c.Paint(c.NewMask().Ellipse(28, 56, 7.5f, 3f), steel, 1);
                c.Paint(c.NewMask().Ellipse(28, 64.5f, 7.6f, 8.6f), steel, 3);
                c.Paint(c.NewMask().Rect(22, 64, 34, 65), R(Palette.Visor), 0, false);
                c.Line(28, 57, 28, 62, steel.Dark);
                c.Line(23, 68, 33, 68, steel.Hi);

                // Both arms in plate to the hands (front view: arms are in front of the body).
                ArmTo(c, PoseLayout.EnemyShoulderL, hand, 28f, -1, steel, Darker(Palette.KnightSteel, 0.2f), 2.9f, 3.1f, true);
                ArmTo(c, PoseLayout.EnemyShoulderR, hand, 28f, 1, steel, Darker(Palette.KnightSteel, 0.2f), 2.9f, 3.1f, true);
                result[p] = c.Save(Dir, "knight_front_" + PoseNames[p]);
            }
            return result;
        }

        static void Chain(PixelCanvas c, Mask m)
        {
            c.Paint(m, R(Palette.Chainmail), 2);
            var dark = Ramp.Of(Palette.Chainmail).Dark;
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                    if (m[x, y] && m[x - 1, y] && m[x + 1, y] && m[x, y - 1] && m[x, y + 1] && ((x + y * 2) % 4 == 0))
                        c.Set(x, y, dark);
        }

        // ------------------------------------------------------------------ townsfolk

        public static Texture2D[] Villagers()
        {
            return new[]
            {
                Villager("villager_merchant", 1f, Palette.VillagerBrown, Palette.Tunic, Palette.Trousers, Palette.HairDark,
                         dress: false, apron: true, hat: "cap", beard: true),
                Villager("villager_baker", 1f, Palette.VillagerGreen, Palette.Cloth, Palette.VillagerGreen, Palette.HairAuburn,
                         dress: true, apron: true, hat: "bun", basket: true),
                Villager("villager_gentleman", 1f, Palette.VillagerPlum, Palette.Cloth, Palette.Trousers, Palette.HairGrey,
                         dress: false, apron: false, hat: "tricorn", cane: true, coat: true),
                Villager("villager_child", 0.74f, Palette.VillagerTeal, Palette.Tunic, Palette.VillagerBrown, Palette.VillagerOchre,
                         dress: false, apron: false, hat: ""),
            };
        }

        static Texture2D Villager(string name, float s, Color top, Color shirt, Color bottom, Color hair,
                                  bool dress, bool apron, string hat, bool beard = false, bool basket = false,
                                  bool cane = false, bool coat = false)
        {
            var c = new PixelCanvas(40, 58);
            Vector2 P(float x, float y) => V(20 + (x - 20) * s, y * s);
            float S(float v) => v * s;

            if (cane) c.Paint(c.NewMask().Capsule(0.8f, P(32, 30), P(33, 0)), R(Palette.WoodDark), 0);

            // Lower body
            if (dress)
                c.Paint(c.NewMask().Poly(P(12, 27), P(28, 27), P(32, 2), P(8, 2)), R(bottom), 3);
            else
            {
                c.Paint(c.NewMask().Capsule(S(2.6f), P(16, 24), P(16, 4)), R(bottom));
                c.Paint(c.NewMask().Capsule(S(2.6f), P(24, 24), P(24, 4)), R(bottom));
            }
            c.Paint(c.NewMask().Ellipse(P(16, 2).x, P(16, 2).y, S(3.4f), S(2.4f)), R(Palette.WoodDark), 1);
            c.Paint(c.NewMask().Ellipse(P(24, 2).x, P(24, 2).y, S(3.4f), S(2.4f)), R(Palette.WoodDark), 1);

            // Torso (a long coat reaches the knees)
            if (coat)
                c.Paint(c.NewMask().Poly(P(11, 41), P(29, 41), P(31, 12), P(9, 12)), R(top), 3);
            c.Paint(c.NewMask().Poly(P(12, 41), P(28, 41), P(29, 25), P(11, 25)), R(coat ? shirt : top), 3);
            if (coat) c.Paint(c.NewMask().Poly(P(12, 41), P(16, 41), P(15, 12), P(10, 12)).Poly(P(24, 41), P(28, 41), P(30, 12), P(25, 12)), R(top), 2);
            if (!dress && !coat) c.Paint(c.NewMask().Rect((int)P(11, 0).x, (int)P(0, 24).y, (int)P(29, 0).x, (int)P(0, 26).y), R(Palette.Leather), 1);
            if (apron) c.Paint(c.NewMask().Poly(P(14, 33), P(26, 33), P(27, dress ? 6 : 12), P(13, dress ? 6 : 12)), R(Palette.Cloth), 2);

            // Arms and hands
            c.Paint(c.NewMask().Capsule(S(2.2f), P(11.5f, 39), P(9.5f, 27)), R(coat ? top : top, 0.9f), 1);
            c.Paint(c.NewMask().Ellipse(P(9.5f, 25.5f).x, P(9.5f, 25.5f).y, S(2.2f), S(2.2f)), R(Palette.Skin), 1);
            if (basket)
            {
                c.Paint(c.NewMask().Capsule(S(2.2f), P(28.5f, 39), P(31, 31), P(28, 28)), R(top, 0.9f), 1);
                c.Paint(c.NewMask().Ellipse(P(30, 25).x, P(30, 25).y, S(5.5f), S(3.6f)), R(Palette.Wood), 2);
                c.Paint(c.NewMask().Ellipse(P(28.5f, 28).x, P(28.5f, 28).y, S(2.6f), S(1.8f)), R(Palette.VillagerOchre), 1);
                c.Paint(c.NewMask().Ellipse(P(32, 28.5f).x, P(32, 28.5f).y, S(2.4f), S(1.7f)), R(Palette.VillagerOchre), 1);
            }
            else
            {
                c.Paint(c.NewMask().Capsule(S(2.2f), P(28.5f, 39), P(cane ? 31.5f : 30.5f, 28)), R(top, 0.9f), 1);
                c.Paint(c.NewMask().Ellipse(P(cane ? 32 : 30.5f, 26.5f).x, P(0, 26.5f).y, S(2.2f), S(2.2f)), R(Palette.Skin), 1);
            }

            // Head
            var head = P(20, 48);
            c.Paint(c.NewMask().Ellipse(head.x, head.y, S(6.6f), S(7f)), R(Palette.Skin), 2);
            var hairM = c.NewMask().Ellipse(head.x, head.y + S(2.5f), S(7.2f), S(5.6f))
                .Subtract(c.NewMask().Ellipse(head.x, head.y - S(1.5f), S(5.4f), S(5.5f)));
            c.Paint(hairM, R(hair), 2);
            c.Set((int)(head.x - S(2.6f)), (int)(head.y - S(0.5f)), Palette.HairDark);                         // eyes
            c.Set((int)(head.x + S(2.4f)), (int)(head.y - S(0.5f)), Palette.HairDark);
            if (beard) c.Paint(c.NewMask().Rect((int)(head.x - S(3)), (int)(head.y - S(4)), (int)(head.x + S(3)), (int)(head.y - S(3))), R(hair), 0);
            switch (hat)
            {
                case "cap":
                    c.Paint(c.NewMask().Ellipse(head.x, head.y + S(5), S(7.2f), S(3.6f)), R(Palette.VillagerOchre), 2);
                    break;
                case "bun":
                    c.Paint(c.NewMask().Ellipse(head.x + S(1), head.y + S(7.5f), S(3.6f), S(3f)), R(hair), 1);
                    break;
                case "tricorn":
                    c.Paint(c.NewMask().Poly(V(head.x - S(10), head.y + S(4)), V(head.x + S(10), head.y + S(4)),
                        V(head.x + S(6), head.y + S(10)), V(head.x, head.y + S(8.5f)), V(head.x - S(6), head.y + S(10))), R(Palette.Iron), 2);
                    c.Paint(c.NewMask().Rect((int)(head.x - S(6)), (int)(head.y + S(4)), (int)(head.x + S(6)), (int)(head.y + S(5))), R(Palette.Brass), 0);
                    break;
            }
            return c.Save(Dir, name);
        }

        // ------------------------------------------------------------------ blade and shadow

        // The duel blade alone, pointing up from the grip at the bottom (6 x 36 px).
        public static Texture2D Blade()
        {
            var c = new PixelCanvas(6, 36);
            var blade = R(Palette.Blade);
            c.Rect(2, 0, 3, 0, R(Palette.Brass).Mid);                                          // pommel
            for (int y = 1; y <= 5; y++) c.Rect(2, y, 3, y, y % 2 == 0 ? R(Palette.Hilt).Dark : R(Palette.Hilt).Mid); // wrapped grip
            c.Rect(0, 6, 5, 7, R(Palette.Brass).Mid);                                          // crossguard
            c.Rect(0, 7, 5, 7, R(Palette.Brass).Dark);
            c.Rect(1, 8, 4, 32, blade.Mid);                                                    // blade
            c.Rect(1, 8, 1, 32, blade.Hi);                                                     // lit edge
            c.Rect(2, 10, 2, 30, blade.Lit);                                                   // fuller
            c.Rect(4, 8, 4, 32, blade.Dark);
            c.Rect(1, 33, 3, 33, blade.Mid);
            c.Rect(2, 34, 3, 34, blade.Lit);
            c.Set(2, 35, blade.Hi);
            return c.Save(Dir, "blade");
        }

        // A soft oval shadow under each figure (alpha falls off in three steps).
        public static Texture2D BlobShadow()
        {
            var c = new PixelCanvas(32, 16);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x + 0.5f - 16f) / 16f, dy = (y + 0.5f - 8f) / 8f;
                    float d = dx * dx + dy * dy;
                    float a = d < 0.35f ? 0.5f : d < 0.65f ? 0.34f : d < 1f ? 0.18f : 0f;
                    c.Set(x, y, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, a));
                }
            return c.Save(Dir, "blob_shadow");
        }
    }
}
