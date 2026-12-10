using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>归墟75格星象法阵,随CircleAngle与12星座同步公转</summary>
    public partial class VoidSlime
    {
        private const int CircleSegments = 160;
        private const int TrackStars = 36;
        private const float PlateRadius = 0.66f; //符号盘半径占比
        private const float GlyphSize = 64f; //px

        /// <summary>十二宫折线笔画(白羊到双鱼,归一化[-1,1],y朝下)</summary>
        private static readonly Vector2[][][] Glyphs = BuildGlyphs();

        public static Vector2 CirclePoint(Vector2 center, float angle, int index, float radius)
            => center + (angle + MathHelper.TwoPi * index / VSlimeDirector.Constellations - MathHelper.PiOver2).ToRotationVector2() * radius;

        private void DrawMaelstromCircle(VSlimeStateContext c) {
            float k = c.CircleStrength;
            Vector2 center = NPC.Center;
            float radius = VSlimeDirector.CircleRadius;
            float time = drawClock / 60f;
            float angle = c.CircleAngle;
            float breathe = 0.75f + 0.25f * MathF.Sin(time * 1.4f);

            //暗紫底盘
            Texture2D disc = GodDraw.Disc;
            Main.spriteBatch.Draw(disc, center - Main.screenPosition, null, new Color(12, 4, 26) * (0.22f * breathe * k), 0f, disc.Size() / 2f, radius * 2.15f / disc.Width, SpriteEffects.None, 0f);

            GodDraw.BeginAdditive();
            //外圈星轨与星点
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius, 3f, GodDraw.Add(VSlimeVfx.Lavender, 0.75f * k), angle, MathHelper.TwoPi, CircleSegments);
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius + 46f, 1.6f, GodDraw.Add(VSlimeVfx.VoidBright, 0.45f * k), -angle, MathHelper.TwoPi, CircleSegments);
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius + 23f, 26f, GodDraw.Add(VSlimeVfx.VoidPurple, 0.18f * breathe * k), 0f, MathHelper.TwoPi, CircleSegments);
            for (int i = 0; i < TrackStars; i++) {
                float a = -angle * 2.4f + MathHelper.TwoPi * i / TrackStars;
                float twinkle = 0.55f + 0.45f * MathF.Sin(time * 2.6f + i * 1.7f);
                GodDraw.Centered(GodDraw.ThinStar, center + a.ToRotationVector2() * (radius + 23f), GodDraw.Add(Color.White, 0.8f * twinkle * k), a, 0.2f);
            }

            //中圈符号盘
            float plate = radius * PlateRadius;
            GodDraw.RingStrip(GodDraw.SoftLine, center, plate + 58f, 2f, GodDraw.Add(VSlimeVfx.Lavender, 0.55f * k), 0f, MathHelper.TwoPi, CircleSegments);
            GodDraw.RingStrip(GodDraw.SoftLine, center, plate - 58f, 2f, GodDraw.Add(VSlimeVfx.Lavender, 0.55f * k), 0f, MathHelper.TwoPi, CircleSegments);
            for (int i = 0; i < VSlimeDirector.Constellations; i++) {
                float a = -angle + MathHelper.TwoPi * (i + 0.5f) / VSlimeDirector.Constellations - MathHelper.PiOver2;
                Vector2 at = center + a.ToRotationVector2() * plate;
                DrawGlyph(i, at, a + MathHelper.PiOver2, GodDraw.Add(VSlimeVfx.StarGold, 0.8f * k));
            }

            //十二道辐条
            for (int i = 0; i < VSlimeDirector.Constellations; i++) {
                Vector2 inner = CirclePoint(center, angle, i, plate + 70f);
                Vector2 outer = CirclePoint(center, angle, i, radius - 110f);
                GodDraw.Line(inner, outer, 2f, GodDraw.Add(VSlimeVfx.VoidBright, 0.35f * k), 0.1f);
            }
            GodDraw.End();
        }

        private static readonly System.Collections.Generic.List<Vector2> glyphPoints = new(16);

        private static void DrawGlyph(int index, Vector2 at, float rotation, Color color) {
            Vector2[][] strokes = Glyphs[index % Glyphs.Length];
            for (int s = 0; s < strokes.Length; s++) {
                Vector2[] stroke = strokes[s];
                glyphPoints.Clear();
                for (int i = 0; i < stroke.Length; i++) {
                    glyphPoints.Add(at + (stroke[i] * (GlyphSize * 0.5f)).RotatedBy(rotation));
                }
                GodDraw.Strip(GodDraw.SoftLine, glyphPoints, _ => 2.6f, _ => color);
            }
        }

        private static Vector2[] Circle(float cx, float cy, float r, int points = 12) {
            Vector2[] p = new Vector2[points + 1];
            for (int i = 0; i <= points; i++) {
                p[i] = new Vector2(cx, cy) + (MathHelper.TwoPi * i / points).ToRotationVector2() * r;
            }
            return p;
        }

        private static Vector2[] Poly(params float[] xy) {
            Vector2[] p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) {
                p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            }
            return p;
        }

        private static Vector2[][][] BuildGlyphs() => new[] {
            new[] { Poly(0f, 0.9f, 0f, -0.2f, -0.25f, -0.65f, -0.55f, -0.8f, -0.8f, -0.6f, -0.75f, -0.3f), Poly(0f, -0.2f, 0.25f, -0.65f, 0.55f, -0.8f, 0.8f, -0.6f, 0.75f, -0.3f) }, //白羊
            new[] { Circle(0f, 0.3f, 0.42f), Poly(-0.8f, -0.8f, -0.6f, -0.45f, -0.3f, -0.25f, 0f, -0.2f, 0.3f, -0.25f, 0.6f, -0.45f, 0.8f, -0.8f) }, //金牛
            new[] { Poly(-0.65f, -0.75f, 0f, -0.85f, 0.65f, -0.75f), Poly(-0.65f, 0.75f, 0f, 0.85f, 0.65f, 0.75f), Poly(-0.3f, -0.8f, -0.3f, 0.8f), Poly(0.3f, -0.8f, 0.3f, 0.8f) }, //双子
            new[] { Poly(0.8f, -0.35f, 0.3f, -0.65f, -0.3f, -0.6f, -0.6f, -0.3f), Circle(-0.45f, -0.15f, 0.2f, 8), Poly(-0.8f, 0.35f, -0.3f, 0.65f, 0.3f, 0.6f, 0.6f, 0.3f), Circle(0.45f, 0.15f, 0.2f, 8) }, //巨蟹
            new[] { Circle(-0.45f, 0.35f, 0.28f, 10), Poly(-0.2f, 0.25f, -0.1f, -0.4f, 0.25f, -0.75f, 0.6f, -0.5f, 0.45f, 0.1f, 0.4f, 0.55f, 0.65f, 0.85f) }, //狮子
            new[] { Poly(-0.8f, -0.6f, -0.8f, 0.7f), Poly(-0.8f, -0.4f, -0.55f, -0.7f, -0.35f, -0.4f, -0.35f, 0.7f), Poly(-0.35f, -0.4f, -0.1f, -0.7f, 0.1f, -0.4f, 0.1f, 0.6f, 0.35f, 0.85f), Poly(0.1f, 0.1f, 0.55f, -0.2f, 0.7f, 0.15f, 0.45f, 0.6f, 0.2f, 0.75f) }, //处女
            new[] { Poly(-0.8f, 0.6f, 0.8f, 0.6f), Poly(-0.8f, 0.2f, -0.3f, 0.2f, -0.35f, -0.15f, -0.2f, -0.5f, 0f, -0.6f, 0.2f, -0.5f, 0.35f, -0.15f, 0.3f, 0.2f, 0.8f, 0.2f) }, //天秤
            new[] { Poly(-0.8f, -0.6f, -0.8f, 0.7f), Poly(-0.8f, -0.4f, -0.55f, -0.7f, -0.35f, -0.4f, -0.35f, 0.7f), Poly(-0.35f, -0.4f, -0.1f, -0.7f, 0.1f, -0.4f, 0.1f, 0.5f, 0.35f, 0.75f, 0.75f, 0.75f), Poly(0.5f, 0.5f, 0.78f, 0.75f, 0.5f, 0.98f) }, //天蝎
            new[] { Poly(-0.7f, 0.7f, 0.7f, -0.7f), Poly(0.15f, -0.7f, 0.7f, -0.7f, 0.7f, -0.15f), Poly(-0.45f, -0.05f, 0.05f, 0.45f) }, //射手
            new[] { Poly(-0.8f, -0.6f, -0.5f, 0.55f, -0.15f, -0.55f, 0.1f, 0.35f, 0.45f, 0.15f, 0.62f, 0.5f, 0.4f, 0.82f, 0.08f, 0.62f, 0.12f, 0.36f) }, //摩羯
            new[] { Poly(-0.85f, -0.15f, -0.5f, -0.45f, -0.15f, -0.15f, 0.2f, -0.45f, 0.55f, -0.15f, 0.85f, -0.42f), Poly(-0.85f, 0.4f, -0.5f, 0.1f, -0.15f, 0.4f, 0.2f, 0.1f, 0.55f, 0.4f, 0.85f, 0.13f) }, //水瓶
            new[] { Poly(-0.6f, -0.8f, -0.3f, -0.4f, -0.22f, 0f, -0.3f, 0.4f, -0.6f, 0.8f), Poly(0.6f, -0.8f, 0.3f, -0.4f, 0.22f, 0f, 0.3f, 0.4f, 0.6f, 0.8f), Poly(-0.62f, 0f, 0.62f, 0f) }, //双鱼
        };
    }
}
