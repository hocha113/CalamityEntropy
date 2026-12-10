using CalamityEntropy.Core.Integrations.BossLog;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess
{
    /// <summary>
    /// 太阳女神的图鉴域主题:烈阳圣辉。赤金绯红封面配灼金封边、暗朱纸面;
    /// 书脊上日轮金芒呼吸并缓升火星,底封边日冕金波来回荡漾
    /// </summary>
    internal sealed class SunGoddessLogTheme : CEBossLogTheme
    {
        public static readonly SunGoddessLogTheme Instance = new();

        public override Color Cover => new(56, 18, 12);
        public override Color CoverEdge => new(255, 206, 98);
        public override Color Spine => new(38, 11, 8);
        public override Color Paper => new(54, 24, 16);
        public override Color PaperLight => new(240, 168, 92);
        public override Color Rule => new(184, 112, 52);
        public override Color Accent => new(255, 224, 122);
        public override Color Muted => new(226, 174, 126);

        public override void DrawOrnament(SpriteBatch sb, Rectangle book, Rectangle spine, Rectangle bottom, float time, float blend) {
            if (CEPortraitDraw.Pixel == null) {
                return;
            }
            //书脊:金色日冕核心呼吸 + 细芒刻度 + 缓升火星
            if (spine.Height > 40) {
                float cy = spine.Y + spine.Height * 0.42f + MathF.Sin(time * 0.55f) * (spine.Height * 0.16f);
                Vector2 core = new(spine.Center.X, cy);
                float pulse = 0.78f + 0.22f * MathF.Sin(time * 2.2f);
                CEPortraitDraw.Glow(sb, core, new Vector2(spine.Width * 2.1f, 108f), SunVfx.Ember * (0.42f * pulse * blend));
                CEPortraitDraw.Glow(sb, core, new Vector2(spine.Width * 1.1f, 34f), SunVfx.Core * (0.35f * pulse * blend));
                CEPortraitDraw.Ellipse(sb, core, new Vector2(spine.Width * 0.36f, 18f), 0f,
                    SunVfx.Gold with { A = 0 } * (0.65f * blend), 1.2f, 24, time * 1.8f, SunVfx.Core with { A = 0 } * (0.85f * blend));
                for (int i = 0; i < 12; i++) {
                    float ph = i * 29.3f;
                    float y = spine.Bottom - 8f - (time * (22f + i % 3 * 8f) + ph * 11f) % (spine.Height - 16f);
                    float x = spine.Center.X + MathF.Sin(time * 2f + ph) * (spine.Width * 0.26f);
                    float fade = MathF.Sin((y - spine.Y) / spine.Height * MathHelper.Pi);
                    Color c = Color.Lerp(SunVfx.Ember, SunVfx.Core, i % 3 * 0.4f) with { A = 0 };
                    CEPortraitDraw.Fill(sb, new Vector2(x, y), new Vector2(2f, 2f), c * (0.7f * fade * blend));
                }
            }
            //底封边:日冕金光左右巡游并伴细星芒
            if (bottom.Height >= 3) {
                float k = 0.5f + 0.5f * MathF.Sin(time * 0.85f);
                float gx = bottom.X + bottom.Width * k;
                CEPortraitDraw.Glow(sb, new Vector2(gx, bottom.Center.Y), new Vector2(160f, bottom.Height * 3.5f), SunVfx.Gold * (0.45f * blend));
                int h = Math.Max(1, bottom.Height - 2);
                for (int i = 0; i < 14; i++) {
                    float hx = CEPortraitDraw.Hash01(i, 6.7f);
                    float x = bottom.X + 8f + hx * Math.Max(1f, bottom.Width - 16f);
                    float tw = 0.45f + 0.55f * MathF.Sin(time * (2.6f + hx * 2f) + i * 1.8f);
                    float near = MathHelper.Clamp(1f - MathF.Abs(x - gx) / 110f, 0f, 1f);
                    Color c = Color.Lerp(SunVfx.Ember, SunVfx.Core, near) with { A = 0 } * ((0.35f + 0.55f * tw) * blend);
                    CEPortraitDraw.Star(sb, new Vector2(x, bottom.Y + 1 + h * 0.5f), MathF.Min(3f, bottom.Height * 0.45f), c);
                }
            }
        }
    }
}
