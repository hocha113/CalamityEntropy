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
    /// <summary>星月贤者弹幕清场标记接口</summary>
    public interface ISageProjectile
    {
    }

    public static class SageProjectiles
    {
        /// <summary>仅服务端清场(Kill 自带同步)</summary>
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

    /// <summary>集中分批绘制符文洪流、虚空触手与环绕符文(真Alpha→加法光→符文字形固定三批)</summary>
    public class SageKitRenderer : ModSystem
    {
        private const float CullMargin = 600f; //px,视口裁剪外扩

        private static readonly List<SageRuneTorrent> torrents = new();
        private static readonly List<SageVoidSpike> spikes = new();
        private static readonly List<Projectile> runes = new();

        private static int Total => torrents.Count + spikes.Count + runes.Count;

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
            GodDraw.End();
            foreach (Projectile p in runes) {
                DrawRuneGlyph(p);
            }
            Main.spriteBatch.End();
            Clear();
        }

        private static void Clear() {
            torrents.Clear();
            spikes.Clear();
            runes.Clear();
        }

        private static void Collect() {
            Clear();
            Rectangle view = Inflate(CullMargin);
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
                }
            }
        }

        private static Rectangle Inflate(float margin) => new Rectangle((int)(Main.screenPosition.X - margin), (int)(Main.screenPosition.Y - margin),
            (int)(Main.screenWidth + margin * 2f), (int)(Main.screenHeight + margin * 2f));

        /// <summary>绘制符文柔光</summary>
        private static void DrawRuneHalo(Projectile p) {
            float a = RuneAlpha(p);
            Texture2D light = CEExtraAssets.lightball ?? CEUtils.getExtraTex("lightball");
            Main.spriteBatch.Draw(light, p.Center - Main.screenPosition, null, GodDraw.Add(SageVfx.RuneBlue, 0.85f * a), p.rotation, light.Size() / 2f, p.scale * 0.8f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(light, p.Center - Main.screenPosition, null, GodDraw.Add(SageVfx.RuneLight, 0.45f * a), p.rotation, light.Size() / 2f, p.scale * 0.4f, SpriteEffects.None, 0f);
        }

        /// <summary>绘制符文字形本体</summary>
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
