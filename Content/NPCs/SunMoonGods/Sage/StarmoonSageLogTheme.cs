using CalamityEntropy.Core.Integrations.BossLog;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage
{
    /// <summary>
    /// 星月贤者的图鉴域主题:月蚀星穹。深星夜封面配月银封边、暗靛纸面;
    /// 书脊上月蚀暗红晕与星环上下巡游,底封边星图连线随星光缓移
    /// </summary>
    internal sealed class StarmoonSageLogTheme : CEBossLogTheme
    {
        public static readonly StarmoonSageLogTheme Instance = new();

        public static readonly Color EclipseGlow = new(132, 42, 24);
        public static readonly Color EclipseRim = new(244, 134, 62);
        public static readonly Color MistTint = new(186, 198, 228);

        public override Color Cover => new(12, 12, 38);
        public override Color CoverEdge => new(166, 178, 240);
        public override Color Spine => new(8, 7, 26);
        public override Color Paper => new(20, 22, 54);
        public override Color PaperLight => new(150, 168, 232);
        public override Color Rule => new(90, 108, 188);
        public override Color Accent => new(212, 224, 255);
        public override Color Muted => new(154, 166, 214);

        public override void DrawOrnament(SpriteBatch sb, Rectangle book, Rectangle spine, Rectangle bottom, float time, float blend) {
            if (CEPortraitDraw.Pixel == null) {
                return;
            }
            //书脊:月蚀暗红晕与银蓝星环巡游 + 星芒细点
            if (spine.Height > 40) {
                float cy = spine.Y + spine.Height * 0.48f + MathF.Sin(time * 0.42f) * (spine.Height * 0.24f);
                Vector2 c = new(spine.Center.X, cy);
                CEPortraitDraw.Glow(sb, c, new Vector2(spine.Width * 2f, 96f), EclipseGlow * (0.45f * blend));
                CEPortraitDraw.Ellipse(sb, c, new Vector2(spine.Width * 0.4f, 20f), 0f,
                    SageVfx.StarBlue with { A = 0 } * (0.55f * blend), 1.2f, 24, time * 1.6f, EclipseRim with { A = 0 } * (0.75f * blend));
                for (int i = 0; i < 8; i++) {
                    float y = spine.Y + 14f + (spine.Height - 28f) * CEPortraitDraw.Hash01(i, 3.1f);
                    float x = spine.Center.X + (CEPortraitDraw.Hash01(i, 6.4f) - 0.5f) * spine.Width * 0.52f;
                    float tw = 0.45f + 0.55f * MathF.Sin(time * (1.8f + i * 0.3f) + i * 2.1f);
                    Color star = (i % 3 == 0 ? SageVfx.StarViolet : SageVfx.StarWhite) with { A = 0 };
                    CEPortraitDraw.Star(sb, new Vector2(x, y), MathF.Min(3.5f, spine.Width * 0.34f) * (0.5f + 0.5f * tw), star * ((0.35f + 0.55f * tw) * blend));
                }
            }
            //底封边:星座节点与细连线缓移闪烁
            if (bottom.Height >= 3) {
                int count = 9;
                float span = MathF.Max(40f, bottom.Width - 20f);
                Vector2 prev = Vector2.Zero;
                for (int i = 0; i < count; i++) {
                    float u = (i + 0.5f) / count;
                    float x = bottom.X + 10f + u * span;
                    float y = bottom.Center.Y + MathF.Sin(time * 0.7f + i * 1.7f) * MathF.Min(2f, bottom.Height * 0.3f);
                    Vector2 cur = new(x, y);
                    float tw = 0.5f + 0.5f * MathF.Sin(time * 2.4f + i * 1.9f);
                    if (i > 0) {
                        CEPortraitDraw.Line(sb, prev, cur, 1f, SageVfx.StarBlue with { A = 0 } * (0.28f * blend));
                    }
                    CEPortraitDraw.Star(sb, cur, MathF.Min(3f, bottom.Height * 0.45f), SageVfx.StarWhite with { A = 0 } * ((0.4f + 0.5f * tw) * blend));
                    prev = cur;
                }
            }
        }
    }
}
