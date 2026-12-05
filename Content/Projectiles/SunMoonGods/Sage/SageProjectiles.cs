using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>星月贤者的弹幕都挂这个标记,转阶段、尾杀和死亡按它清场;先知弹幕的换色版继承先知的类,不走 GodHostileProjectile</summary>
    public interface ISageProjectile
    {
    }

    public static class SageProjectiles
    {
        /// <summary>只在权威端清,Kill 自带同步</summary>
        public static void ClearAll() {
            if (VaultUtils.isClient) {
                return;
            }
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is ISageProjectile || p.ModProjectile is GodHostileProjectile { Kind: GodKind.Moon }) {
                    p.Kill();
                }
            }
        }
    }

    /// <summary>
    /// 同屏可能几十颗的弹幕集中画:符文洪流、虚空触手、环绕符文,尾杀的坠星、十字闪光与 Boss 简影
    /// 物块画完后开三个批次:真 alpha 实体层 → 加法光层 → 默认批次画符文字形、彗头与剪影,每帧固定这三次切换,不随弹幕数量增加
    /// 尾杀的雾是之后整屏套上的后处理,这里画的东西都在雾下面
    /// </summary>
    public class SageKitRenderer : ModSystem
    {
        /// <summary>离屏幕这么远的不画</summary>
        private const float CullMargin = 600f;
        /// <summary>航线预告与影子的预警线很长,出生点离屏幕更远也要画</summary>
        private const float LaneCullMargin = 2400f;

        private static readonly List<SageRuneTorrent> torrents = new();
        private static readonly List<SageVoidSpike> spikes = new();
        private static readonly List<Projectile> runes = new();
        private static readonly List<SageMeteor> meteors = new();
        private static readonly List<SageCrossBlast> crosses = new();
        private static readonly List<SageShadow> shadows = new();

        private static int Total => torrents.Count + spikes.Count + runes.Count + meteors.Count + crosses.Count + shadows.Count;

        public override void PostDrawTiles() {
            if (Main.dedServ) {
                return;
            }
            Collect();
            if (Total == 0) {
                return;
            }
            Texture2D body = GodDraw.FireStreak;
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            if (torrents.Count > 0 || spikes.Count > 0) {
                GodDraw.BeginStraightAlpha();
                foreach (SageRuneTorrent t in torrents) {
                    t.DrawSolid(body);
                }
                foreach (SageVoidSpike s in spikes) {
                    s.DrawSolid();
                }
            }
            GodDraw.BeginAdditive();
            foreach (SageRuneTorrent t in torrents) {
                t.DrawLight();
            }
            foreach (SageVoidSpike s in spikes) {
                s.DrawLight();
            }
            foreach (Projectile p in runes) {
                DrawRuneHalo(p);
            }
            foreach (SageMeteor m in meteors) {
                m.DrawLight();
            }
            foreach (SageCrossBlast c in crosses) {
                c.DrawLight();
            }
            foreach (SageShadow s in shadows) {
                s.DrawWarning();
                s.DrawHalo();
            }
            GodDraw.End();
            foreach (Projectile p in runes) {
                DrawRuneGlyph(p);
            }
            foreach (SageMeteor m in meteors) {
                m.DrawHead();
            }
            foreach (SageShadow s in shadows) {
                s.DrawBody();
            }
            Main.spriteBatch.End();
            Clear();
        }

        private static void Clear() {
            torrents.Clear();
            spikes.Clear();
            runes.Clear();
            meteors.Clear();
            crosses.Clear();
            shadows.Clear();
        }

        private static void Collect() {
            Clear();
            Rectangle view = Inflate(CullMargin);
            Rectangle lanes = Inflate(LaneCullMargin);
            foreach (Projectile p in Main.ActiveProjectiles) {
                switch (p.ModProjectile) {
                    case SageRuneTorrent t when t.odp.Count > 1 && view.Contains(t.odp[^1].ToPoint()):
                        torrents.Add(t);
                        break;
                    case SageVoidSpike s when view.Contains(p.Center.ToPoint()) || s.length > 400f:
                        spikes.Add(s);
                        break;
                    case SageRune or SageRuneAlt when view.Contains(p.Center.ToPoint()):
                        runes.Add(p);
                        break;
                    case SageMeteor m when lanes.Contains(p.Center.ToPoint()):
                        meteors.Add(m);
                        break;
                    case SageCrossBlast c when view.Contains(p.Center.ToPoint()):
                        crosses.Add(c);
                        break;
                    case SageShadow s when lanes.Contains(p.Center.ToPoint()):
                        shadows.Add(s);
                        break;
                }
            }
        }

        private static Rectangle Inflate(float margin) => new Rectangle((int)(Main.screenPosition.X - margin), (int)(Main.screenPosition.Y - margin),
            (int)(Main.screenWidth + margin * 2f), (int)(Main.screenHeight + margin * 2f));

        /// <summary>符文的柔光,出现时随计数淡入,与先知原版同一条曲线</summary>
        private static void DrawRuneHalo(Projectile p) {
            float a = RuneAlpha(p);
            Texture2D light = CEExtraAssets.lightball ?? CEUtils.getExtraTex("lightball");
            Main.spriteBatch.Draw(light, p.Center - Main.screenPosition, null, GodDraw.Add(SageVfx.RuneBlue, 0.85f * a), p.rotation, light.Size() / 2f, p.scale * 0.8f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(light, p.Center - Main.screenPosition, null, GodDraw.Add(SageVfx.RuneLight, 0.45f * a), p.rotation, light.Size() / 2f, p.scale * 0.4f, SpriteEffects.None, 0f);
        }

        /// <summary>符文字形本体,真 alpha 贴图染浅蓝,一闪一闪</summary>
        private static void DrawRuneGlyph(Projectile p) {
            float a = RuneAlpha(p) * (0.8f + 0.2f * MathF.Cos(Main.GameUpdateCount * 0.26f));
            Texture2D tex = CEUtils.getExtraTex("runes/rune" + Math.Clamp((int)p.ai[2], 1, 11));
            Main.spriteBatch.Draw(tex, p.Center - Main.screenPosition, null, SageVfx.RuneLight * a, 0f, tex.Size() / 2f, p.scale, SpriteEffects.None, 0f);
        }

        private static float RuneAlpha(Projectile p) => p.ModProjectile switch {
            SageRune r => r.counter > 100 ? 1f : r.counter / 100f,
            SageRuneAlt r => r.counter > 20 ? 1f : r.counter / 20f,
            _ => 1f,
        };
    }
}
