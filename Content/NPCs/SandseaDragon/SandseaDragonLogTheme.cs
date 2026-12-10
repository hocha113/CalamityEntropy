using CalamityEntropy.Core.Integrations.BossLog;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon
{
    /// <summary>
    /// 沙海冥龙的图鉴域主题:沙海雷暴。焦褐砂岩封面配流沙金封边、暗赭纸面与背鳍青蓝强调光;
    /// 书脊上流沙细粒下坠伴青蓝鳍光游走,底封边风沙掠过并偶闪蓝金电弧火花
    /// </summary>
    internal sealed class SandseaDragonLogTheme : CEBossLogTheme
    {
        public static readonly SandseaDragonLogTheme Instance = new();

        public static readonly Color SkyStormTop = new(24, 28, 46);
        public static readonly Color SkyStormBottom = new(118, 86, 48);
        public static readonly Color SkyThunderTop = new(16, 30, 62);
        public static readonly Color DuneFar = new(82, 60, 36);
        public static readonly Color DuneMid = new(112, 84, 48);
        public static readonly Color DuneTop = new(154, 120, 66);
        public static readonly Color DuneDeep = new(44, 30, 18);
        public static readonly Color DuneCrest = new(232, 210, 134);

        public override Color Cover => new(42, 34, 22);
        public override Color CoverEdge => new(216, 186, 108);
        public override Color Spine => new(26, 20, 14);
        public override Color Paper => new(50, 42, 28);
        public override Color PaperLight => new(204, 184, 130);
        public override Color Rule => new(138, 122, 82);
        public override Color Accent => new(122, 226, 255);
        public override Color Muted => new(196, 182, 138);

        public override void DrawOrnament(SpriteBatch sb, Rectangle book, Rectangle spine, Rectangle bottom, float time, float blend) {
            if (CEPortraitDraw.Pixel == null) {
                return;
            }
            //书脊:青蓝背鳍光上下潜游 + 沙粒自上缓落
            if (spine.Height > 30) {
                float gy = spine.Y + 28f + (spine.Height - 56f) * (0.5f + 0.5f * MathF.Sin(time * 0.65f));
                CEPortraitDraw.Glow(sb, new Vector2(spine.Center.X, gy), new Vector2(spine.Width * 1.9f, 88f), SandseaVfx.FinGlow * (0.36f * blend));
                for (int i = 0; i < 14; i++) {
                    float ph = i * 31.7f;
                    float y = spine.Y + 6f + (time * (28f + i % 4 * 9f) + ph * 9f) % (spine.Height - 12f);
                    float x = spine.Center.X + (CEPortraitDraw.Hash01(i, 4.3f) - 0.5f) * spine.Width * 0.6f;
                    float near = MathHelper.Clamp(1f - MathF.Abs(y - gy) / 48f, 0f, 1f);
                    Color c = Color.Lerp(SandseaVfx.Sand, SandseaVfx.FinGlow, near) with { A = 0 };
                    CEPortraitDraw.Fill(sb, new Vector2(x, y), new Vector2(1.5f, 3.5f), c * ((0.3f + 0.55f * near) * blend));
                }
            }
            //底封边:风沙横掠 + 偶发蓝金电火花
            if (bottom.Height >= 3) {
                int h = Math.Max(1, bottom.Height - 2);
                for (int i = 0; i < 16; i++) {
                    float ph = i * 53.1f;
                    float x = bottom.Right - (time * (48f + i % 4 * 14f) + ph) % bottom.Width;
                    float y = bottom.Y + 1 + ph * 0.27f % h;
                    float a = 0.25f + 0.35f * MathF.Sin(time * 3.5f + ph);
                    CEPortraitDraw.Fill(sb, new Vector2(x, y), new Vector2(7f + i % 3 * 4f, 1f), SandseaVfx.SandLight with { A = 0 } * (a * blend));
                }
                int bucket = (int)(time * 7f);
                for (int i = 0; i < 8; i++) {
                    float hh = CEPortraitDraw.Hash01(bucket * 19 + i, 7.2f);
                    if (hh < 0.68f) {
                        continue;
                    }
                    float x = bottom.X + CEPortraitDraw.Hash01(bucket * 11 + i, 3.3f) * bottom.Width;
                    float y = bottom.Y + 1 + CEPortraitDraw.Hash01(i, 5.1f) * h;
                    Color spark = (i % 2 == 0 ? SandseaVfx.FinGlow : SandseaVfx.ThunderGold) with { A = 0 };
                    CEPortraitDraw.Fill(sb, new Vector2(x, y), new Vector2(2.5f, 1.5f), spark * ((hh - 0.68f) / 0.32f * 0.9f * blend));
                }
            }
        }
    }
}
