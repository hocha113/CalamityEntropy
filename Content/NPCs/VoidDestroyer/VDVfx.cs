using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using CalamityEntropy.Core.Graphics;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer
{
    /// <summary>虚空驱逐舰公用视觉与弹幕清理辅助;黑底灰度贴图仅走加法且等比缩放</summary>
    public static class VDVfx
    {
        public static readonly Color VoidPurple = new Color(190, 60, 255);
        public static readonly Color VoidPink = new Color(255, 120, 255);
        public static readonly Color VoidWhite = new Color(230, 200, 255);
        public static readonly Color VoidDeep = new Color(110, 30, 190);
        public static readonly Color HellRed = new Color(255, 60, 60);
        public static readonly Color JungleGreen = new Color(80, 255, 120);
        public static readonly Color SkyBlue = new Color(80, 160, 255);
        public static readonly Color RiftWhite = new Color(240, 230, 255);
        public static readonly Color CannonCore = new Color(255, 200, 255);
        /// <summary>三阶段护盾的淡紫,天幕网格 P3 换成它</summary>
        public static readonly Color ShieldLavender = new Color(210, 160, 255);
        /// <summary>纵深雾色:退入深处的东西向它插值(冷蓝紫,比天幕地平线亮一档,远物暗而不透)</summary>
        public static readonly Color FarFog = new Color(70, 60, 130);
        /// <summary>纵深落点标记的基色:比虚空紫冷,与平面弹幕拉开</summary>
        public static readonly Color DepthMarker = new Color(150, 200, 255);

        //天幕配色:底幕暗且饱和度约 0.6,高饱和紫只留给网格与侵蚀热边
        public static readonly Color SkyTop = new Color(7, 5, 15);
        public static readonly Color SkyHorizon = new Color(24, 17, 42);
        public static readonly Color SkyNebula = new Color(52, 40, 88);
        /// <summary>被侵蚀星球的挖口热边与外圈微晕</summary>
        public static readonly Color SkyErosion = new Color(190, 90, 255);
        /// <summary>星球边缘的冷紫背光</summary>
        public static readonly Color SkyPlanetRim = new Color(104, 84, 170);
        /// <summary>星球碎屑环的物质色(比背光暗、比底幕亮)</summary>
        public static readonly Color SkyRing = new Color(96, 70, 134);
        /// <summary>地表环境光被拉向的虚空暮色</summary>
        public static readonly Color SkyTileTint = new Color(90, 70, 130);

        public const float SparkUnit = 0.12f;  //size 1 映射为 GlowSpark scale 0.12(~28px)

        /// <summary>火花统一入口(size 内部乘 SparkUnit)</summary>
        public static PRT_GlowSpark Spark(Vector2 pos, Vector2 vel, Color color, float size, float opacity, int life, bool gravity = false) {
            if (Main.dedServ) {
                return null;
            }
            var s = PRTLoader.NewParticle<PRT_GlowSpark>(pos, vel, color, size * SparkUnit)
                .Configure(opacity, true, PRTDrawModeEnum.AdditiveBlend, vel.ToRotation(), life);
            s.grav = gravity;
            return s;
        }

        /// <summary>闪现消失/出现的粒子(旧位置与新位置各一次)</summary>
        public static void BlinkBurst(Vector2 pos) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < 24; i++) {
                Vector2 v = CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(3f, 9f);
                var p = PRTLoader.NewParticle<PRT_Void>(pos + v * 4f, v, Color.White, Main.rand.NextFloat(0.8f, 1.6f));
                p.Opacity = Main.rand.NextFloat(0.4f, 0.9f);
                p.ad = 0.03f;
            }
            for (int i = 0; i < 10; i++) {
                Vector2 v = CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(4f, 12f);
                Spark(pos, v, VoidPurple, Main.rand.NextFloat(0.6f, 1.1f), 1f, 24, gravity: true);
            }
        }

        /// <summary>径向火花爆闪(转阶段/爆炸/收束释放);scale 以「一颗火花 ≈ 1」计</summary>
        public static void SparkBurst(Vector2 pos, Color color, int count, float minSpeed, float maxSpeed, int life = 36, float scaleMin = 0.8f, float scaleMax = 1.5f) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < count; i++) {
                Vector2 v = CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(minSpeed, maxSpeed);
                Spark(pos, v, color, Main.rand.NextFloat(scaleMin, scaleMax), 1f, life, gravity: true);
            }
        }

        /// <summary>虚空烟团(像素管线)</summary>
        public static void VoidPuff(Vector2 pos, Vector2 vel, float scale = 1.2f, float opacity = 0.7f) {
            if (Main.dedServ) {
                return;
            }
            var p = PRTLoader.NewParticle<PRT_Void>(pos, vel, Color.White, scale);
            p.Opacity = opacity;
            p.ad = 0.03f;
        }

        /// <summary>虚空爆炸的壳半径换算:scale 1 ≈ 110px,与旧序列帧爆炸的可见大小对齐</summary>
        public const float BlastRadiusUnit = 110f;
        /// <summary>壳要走完外扩和暗核啃食,寿命按调用方给的帧数拉长到这个倍数</summary>
        public const float BlastLifeMult = 1.5f;
        public static readonly Color BlastHot = new Color(255, 220, 255);
        public static readonly Color BlastCool = new Color(92, 36, 158);

        /// <summary>虚空爆炸(<see cref="PRT_VDVoidBlast"/> + 余烟):scale 以 <see cref="BlastRadiusUnit"/> 计壳半径,darkness 是暗核强度</summary>
        public static void Explosion(Vector2 pos, float scale, int life = 30, float darkness = 0.75f) {
            if (Main.dedServ) {
                return;
            }
            int frames = Math.Max(24, (int)(life * BlastLifeMult));
            PRTLoader.NewParticle<PRT_VDVoidBlast>(pos, Vector2.Zero, Color.White, BlastRadiusUnit * scale)
                .Configure(frames, darkness, BlastHot, VoidPurple, BlastCool);
            int puffs = 2 + (int)(4 * Math.Min(scale, 2f));
            for (int i = 0; i < puffs; i++) {
                Vector2 v = CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(1.5f, 4f) * Math.Min(scale, 2f);
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(pos + v * 8f, v, new Color(40, 16, 66), Main.rand.NextFloat(0.5f, 0.9f) * Math.Min(scale, 2.5f))
                    .Configure(0.75f, frames + 20, Main.rand.NextFloat(-0.03f, 0.03f));
            }
        }

        /// <summary>敌对弹幕警示描边色:暖白,和紫色弹体、紫色天幕同时拉开明度与色相</summary>
        public static readonly Color HazardRim = new Color(255, 214, 246);
        /// <summary>描边暗底色,亮云上也压得出边</summary>
        public static readonly Color HazardRimDark = new Color(18, 4, 34);
        /// <summary>亮边宽(屏幕像素);暗底在它外面再宽一倍</summary>
        public const float HazardRimWidth = 2f;
        public const int HazardRimTaps = 8;

        /// <summary>敌对弹幕警示描边(暗底+亮边),调用后保持 Deferred/AlphaBlend</summary>
        public static void DrawHazardRim(Texture2D tex, Vector2 screenPos, Rectangle? frame, float rotation, Vector2 origin, float scale, float opacity,
            float width = HazardRimWidth, SpriteEffects fx = SpriteEffects.None) {
            if (Main.dedServ || opacity <= 0.01f) {
                return;
            }
            SpriteBatch sb = Main.spriteBatch;
            float pulse = 0.88f + 0.12f * MathF.Sin(Main.GlobalTimeWrappedHourly * 8f);
            Effect halo = CEEffectAssets.VDRimHalo?.Value;
            if (halo != null) {
                sb.EnterShaderRegion(BlendState.AlphaBlend, halo);
                Main.instance.GraphicsDevice.Textures[1] = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
                Main.instance.GraphicsDevice.SamplerStates[1] = SamplerState.LinearWrap;
                ApplySolidHalo(halo, tex, HazardRimDark, 0.8f * opacity);
                for (int i = 0; i < HazardRimTaps; i++) {
                    Vector2 off = (MathHelper.TwoPi * (i + 0.5f) / HazardRimTaps).ToRotationVector2() * width * 2f;
                    sb.Draw(tex, screenPos + off, frame, Color.White, rotation, origin, scale, fx, 0f);
                }
                ApplySolidHalo(halo, tex, HazardRim, pulse * opacity);
                for (int i = 0; i < HazardRimTaps; i++) {
                    Vector2 off = (MathHelper.TwoPi * i / HazardRimTaps).ToRotationVector2() * width;
                    sb.Draw(tex, screenPos + off, frame, Color.White, rotation, origin, scale, fx, 0f);
                }
                sb.ExitShaderRegion();
                return;
            }
            Effect white = CEEffectAssets.WhiteTrans;
            if (white == null) {
                return;
            }
            white.Parameters["strength"]?.SetValue(1f);
            sb.EnterShaderRegion(BlendState.Additive, white);
            white.CurrentTechnique.Passes[0].Apply();
            for (int i = 0; i < HazardRimTaps; i++) {
                Vector2 off = (MathHelper.TwoPi * i / HazardRimTaps).ToRotationVector2() * width;
                sb.Draw(tex, screenPos + off, frame, HazardRim * (0.5f * pulse * opacity), rotation, origin, scale, fx, 0f);
            }
            sb.ExitShaderRegion();
        }

        /// <summary>VDRimHalo 当纯色剪影用:关掉侵蚀、热色与闪光,只留 uColor × alpha</summary>
        private static void ApplySolidHalo(Effect halo, Texture2D tex, Color color, float opacity) {
            halo.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            halo.Parameters["uOpacity"]?.SetValue(opacity);
            halo.Parameters["uColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHotColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHeat"]?.SetValue(0f);
            halo.Parameters["uFlash"]?.SetValue(0f);
            halo.Parameters["uErode"]?.SetValue(0f);
            halo.Parameters["uNoiseScroll"]?.SetValue(Vector2.Zero);
            halo.Parameters["uRadialScroll"]?.SetValue(0f);
            halo.Parameters["uRadialMix"]?.SetValue(0f);
            halo.Parameters["uFrameCenter"]?.SetValue(new Vector2(0.5f));
            halo.Parameters["uImageSize"]?.SetValue(tex.Size());
            halo.CurrentTechnique.Passes[0].Apply();
        }

        /// <summary>全息碎片爆闪(全息生物出现/传送/消散)</summary>
        public static void HoloBurst(Vector2 pos, Color color) {
            SparkBurst(pos, color, 14, 3f, 9f, 22, 0.5f, 1f);
        }

        /// <summary>掠过镜头呼啸与径向拖影(projectedWorld 为已投影世界坐标)</summary>
        public static void PassBy(Vector2 projectedWorld, float strength = 1f) {
            if (Main.dedServ) {
                return;
            }
            CEUtils.PlaySound("vbdisapear", 0.6f, projectedWorld, 4, 0.7f * strength);
            CEUtils.SetShake(projectedWorld, VDDirector.WhooshShake * strength, 2400f);
            VDScreenFx.ReportWhoosh(projectedWorld, VDDirector.WhooshStreak * strength);
        }

        /// <summary>俯冲落地的一记:冲击环粒子 + 震屏 + 落地音</summary>
        public static void DiveShock(Vector2 pos, float strength = 1f) {
            if (Main.dedServ) {
                return;
            }
            Sound("VoidAttack", 0.9f, pos, 2);
            Shake(pos, VDDirector.DiveShake * strength);
            Explosion(pos, 0.8f * strength, 18);
            SparkBurst(pos, VoidPurple, (int)(30 * strength), 5f, 16f, 30);
            for (int i = 0; i < 12; i++) {
                Vector2 v = CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(3f, 7f);
                VoidPuff(pos + v * 3f, v, 1.3f, 0.6f);
            }
        }

        /// <summary>平面落点收缩环预告(progress 0..1),加法绘制;ownBatch=false 复用外部加法批次</summary>
        public static void DrawDepthMarker(Vector2 worldPos, float progress, float radius, Color color, float opacity = 1f, bool ownBatch = true) {
            if (Main.dedServ || opacity <= 0.01f) {
                return;
            }
            progress = MathHelper.Clamp(progress, 0f, 1f);
            Texture2D ring = CEUtils.getExtraTex("BloomRing");
            Texture2D glow = CEUtils.getExtraTex("Glow");
            Vector2 pos = worldPos - Main.screenPosition;
            float flicker = progress > 0.8f ? 0.6f + 0.4f * MathF.Sin(Main.GlobalTimeWrappedHourly * 50f) : 1f;
            Color c = Color.Lerp(color, Color.White, progress * progress) * (opacity * flicker);
            if (ownBatch) {
                Main.spriteBatch.UseAdditive();
            }
            //外环从 2.4 倍收缩到落点半径,内环反向慢转
            float outer = MathHelper.Lerp(2.4f, 1f, EaseOut(progress)) * radius * 2f / ring.Width;
            Main.spriteBatch.Draw(ring, pos, null, c * (0.35f + 0.55f * progress), Main.GlobalTimeWrappedHourly * 1.5f, ring.Size() / 2f, outer, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(ring, pos, null, c * (0.25f + 0.35f * progress), -Main.GlobalTimeWrappedHourly * 2.2f, ring.Size() / 2f, outer * 0.6f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(glow, pos, null, c * (0.25f + 0.45f * progress), 0f, glow.Size() / 2f, radius * 1.6f / glow.Width * (0.6f + 0.4f * progress), SpriteEffects.None, 0f);
            if (ownBatch) {
                CEUtils.ReSetToEndShader();
            }
        }

        /// <summary>冲刺航道预告(strength 0..1),加法绘制;ownBatch=false 复用外部加法批次</summary>
        public static void DrawLane(Vector2 start, Vector2 dir, float length, float width, Color color, float strength, bool ownBatch = true) {
            if (Main.dedServ || strength <= 0.01f || length <= 1f) {
                return;
            }
            dir = dir.SafeNormalize(Vector2.UnitX);
            Vector2 end = start + dir * length;
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            Vector2 side = normal * (width * 0.5f);
            float flicker = strength > 0.85f ? 0.65f + 0.35f * MathF.Sin(Main.GlobalTimeWrappedHourly * 48f) : 1f;
            Color c = color * flicker;
            if (ownBatch) {
                Main.spriteBatch.UseAdditive();
            }
            CEUtils.drawLineBetter(start, end, c * (0.08f + 0.16f * strength), width);
            CEUtils.drawLine(start + side, end + side, c * (0.3f + 0.5f * strength), 2f);
            CEUtils.drawLine(start - side, end - side, c * (0.3f + 0.5f * strength), 2f);
            CEUtils.drawLine(start, end, Color.White * ((0.15f + 0.35f * strength) * flicker), 1.5f);
            //箭标间距 120px,流速随强度加快,两端 160px 内渐隐
            const float spacing = 120f;
            float scroll = Main.GlobalTimeWrappedHourly * (120f + 360f * strength) % spacing;
            Vector2 back = -dir * (width * 0.22f);
            Vector2 wing = normal * (width * 0.22f);
            for (float d = scroll; d < length; d += spacing) {
                Vector2 tip = start + dir * d;
                float a = MathHelper.Clamp(Math.Min(d, length - d) / 160f, 0f, 1f) * (0.25f + 0.6f * strength);
                CEUtils.drawLine(tip + back + wing, tip, c * a, 2.5f);
                CEUtils.drawLine(tip + back - wing, tip, c * a, 2.5f);
            }
            if (ownBatch) {
                CEUtils.ReSetToEndShader();
            }
        }

        /// <summary>一次性震屏(带距离衰减)</summary>
        public static void Shake(Vector2 center, float strength, float maxDist = 4000f) {
            if (Main.dedServ) {
                return;
            }
            CEUtils.SetShake(center, strength, maxDist);
        }

        public static void Sound(string name, float pitch, Vector2 pos, int maxInstances = 4, float volume = 1f) {
            if (Main.dedServ) {
                return;
            }
            CEUtils.PlaySound(name, pitch, pos, maxInstances, volume);
        }

        /// <summary>仅服务端清理本 Boss 敌对弹幕(Kill 自带同步)</summary>
        public static void ClearOwnProjectiles() {
            if (VaultUtils.isClient) {
                return;
            }
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.hostile && p.ModProjectile is IVoidDestroyerProjectile) {
                    p.Kill();
                }
            }
        }

        /// <summary>从起点向下扫最多 60 格找实心方块顶面,找不到则退回 fallbackY</summary>
        public static Vector2 FindGround(Vector2 start, float fallbackY) {
            if (TryFindGround(start, out Vector2 ground)) {
                return ground;
            }
            return new Vector2(start.X, fallbackY);
        }

        /// <summary>玩家脚下 60 格内是否有可站地面(支援投送的门槛)</summary>
        public static bool HasGroundBelow(Vector2 start) {
            return TryFindGround(start, out _);
        }

        private static bool TryFindGround(Vector2 start, out Vector2 ground) {
            ground = start;
            int tx = (int)(start.X / 16f);
            int ty = (int)(start.Y / 16f);
            if (tx < 5 || tx > Main.maxTilesX - 5) {
                return false;
            }
            for (int y = Math.Max(ty - 6, 10); y < Math.Min(ty + VDDirector.GroundScanTiles, Main.maxTilesY - 10); y++) {
                Tile t = Main.tile[tx, y];
                if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]) {
                    ground = new Vector2(tx * 16f + 8f, y * 16f);
                    return true;
                }
            }
            return false;
        }

        /// <summary>四角方向:0 左上 1 右上 2 左下 3 右下</summary>
        public static readonly Vector2[] CornerDirs =
        {
            new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1)
        };

        /// <summary>二次缓出</summary>
        public static float EaseOut(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>三次缓入(入场/俯冲的「朝镜头飞来」曲线)</summary>
        public static float EaseInCubic(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t * t;
        }
    }
}
