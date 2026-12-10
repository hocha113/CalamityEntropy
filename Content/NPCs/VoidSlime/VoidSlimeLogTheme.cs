using CalamityEntropy.Core.Integrations.BossLog;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 虚空史莱姆的图鉴域主题:星海极光。深空黑紫封面配星尘淡紫封边、暗星靛纸面;
    /// 书脊上紫青极光帘缓缓流转伴星芒上升,底封边一排虹彩星珠顺次闪耀
    /// </summary>
    internal sealed class VoidSlimeLogTheme : CEBossLogTheme
    {
        public static readonly VoidSlimeLogTheme Instance = new();

        public override Color Cover => new(14, 10, 32);
        public override Color CoverEdge => new(176, 146, 255);
        public override Color Spine => new(8, 6, 22);
        public override Color Paper => new(24, 18, 46);
        public override Color PaperLight => new(166, 152, 228);
        public override Color Rule => new(108, 92, 176);
        public override Color Accent => new(226, 206, 255);
        public override Color Muted => new(156, 168, 212);

        public override void DrawOrnament(SpriteBatch sb, Rectangle book, Rectangle spine, Rectangle bottom, float time, float blend) {
            if (CEPortraitDraw.Pixel == null) {
                return;
            }
            //书脊:紫青极光带缓流 + 缓升星芒
            if (spine.Height > 30) {
                int steps = Math.Max(10, spine.Height / 14);
                float step = (spine.Height - 16f) / steps;
                for (int i = 0; i < steps; i++) {
                    float u = i / (float)(steps - 1);
                    float y = spine.Y + 8f + i * step;
                    float edge = MathF.Sin(u * MathHelper.Pi);
                    float wave = 0.5f + 0.5f * MathF.Sin(u * 7f - time * 1.4f);
                    Color aurora = Color.Lerp(VSlimeVfx.AuroraViolet, VSlimeVfx.AuroraTeal, wave) with { A = 0 };
                    float w = spine.Width * (0.28f + 0.25f * wave);
                    CEPortraitDraw.Fill(sb, new Vector2(spine.Center.X - w * 0.5f, y), new Vector2(w, step + 0.6f), aurora * (0.36f * edge * blend));
                }
                for (int i = 0; i < 9; i++) {
                    float ph = i * 27.1f;
                    float y = spine.Bottom - 10f - (time * (18f + i % 3 * 6f) + ph * 11f) % (spine.Height - 20f);
                    float x = spine.Center.X + MathF.Sin(time * 1.6f + ph) * (spine.Width * 0.28f);
                    float fade = MathF.Sin((y - spine.Y) / spine.Height * MathHelper.Pi);
                    Color star = (i % 3 == 0 ? VSlimeVfx.StarGold : VSlimeVfx.StarCore) with { A = 0 };
                    CEPortraitDraw.Star(sb, new Vector2(x, y), MathF.Min(3.2f, spine.Width * 0.34f), star * (0.7f * fade * blend));
                }
            }
            //底封边:虹彩星珠顺次滑亮
            if (bottom.Height >= 3) {
                float run = (time * 135f) % (bottom.Width + 140f) - 70f;
                int idx = 0;
                for (float x = bottom.X + 10f; x < bottom.Right - 10f; x += 22f) {
                    float d = MathF.Abs(x - (bottom.X + run));
                    float hot = MathHelper.Clamp(1f - d / 100f, 0f, 1f);
                    Color hue = Main.hslToRgb((idx * 0.09f + time * 0.16f) % 1f, 0.85f, 0.72f);
                    Color c = Color.Lerp(VSlimeVfx.Lavender, hue, 0.45f + 0.55f * hot) with { A = 0 } * ((0.3f + 0.65f * hot) * blend);
                    CEPortraitDraw.Star(sb, new Vector2(x, bottom.Center.Y), MathF.Min(3f, bottom.Height * 0.45f) * (0.65f + 0.45f * hot), c);
                    idx++;
                }
            }
        }
    }
}
