using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 彗星凝胶:空间裂隙里成波平射的小型虚空史莱姆,出手各带一点偏角与初速差,约 20 帧内拐成水平平飞,再加速到上限
    /// 身后一道彩虹缎带加一层七彩柔光;ai[0] 水平朝向 ±1;伤害 132 / 264 / 396,由 VSlimeRenderer 合批画
    /// </summary>
    public class VSlimeRiftGel : VSlimeBatchedProjectile
    {
        private const string GelTexturePath = "CalamityEntropy/Content/Items/VoidSlime/VoidSlimeMount_Back";
        private const int TrailLength = 14;
        private const float HitRadius = 24f;
        /// <summary>虚空史莱姆鞍单帧 56x48(可见体 56x44),按 1.36 倍画成约 76x60,与原彗星凝胶整体大小一致</summary>
        private const float DrawScale = 1.36f;

        private static Asset<Texture2D> gelTex;

        public override string Texture => GelTexturePath;
        public override int DefaultTimeLeft => VSlimeDirector.GelLife;

        private float Facing => Projectile.ai[0] >= 0f ? 1f : -1f;
        private float Age => Projectile.localAI[0];
        private float Appear => GodDraw.Span(Age, 0f, 8f) * GodDraw.Span(Projectile.timeLeft, 0f, 14f);
        private float Hue => Projectile.identity * 0.61803f % 1f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 48;
            Projectile.height = 48;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            Vector2 v = Projectile.velocity;
            v.Y *= 1f - VSlimeDirector.GelLevelRate;
            float speedX = Math.Max(Math.Abs(v.X), 1f);
            if (speedX < VSlimeDirector.GelMaxSpeed) {
                speedX = Math.Min(VSlimeDirector.GelMaxSpeed, speedX * VSlimeDirector.GelAccel);
            }
            v.X = speedX * Facing;
            Projectile.velocity = v;
            Projectile.rotation = v.Y * 0.04f * Facing;
            Projectile.frameCounter++;
            if (!Main.dedServ) {
                if (Main.rand.NextBool(3)) {
                    Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(20f, 14f), DustID.RainbowMk2, -v * 0.15f, 0,
                        Main.hslToRgb((Hue + Main.rand.NextFloat(0.3f)) % 1f, 1f, 0.7f), 1.1f);
                    d.noGravity = true;
                }
                Lighting.AddLight(Projectile.Center, 0.45f, 0.4f, 0.9f);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Age > 4f && CircleHits(Projectile.Center, HitRadius, targetHitbox);

        internal override void AddTrail() {
            float a = Appear;
            if (a <= 0.01f || VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            VSlimeTrail.AddRibbon(22f, 0.85f * a);
            VSlimeTrail.AddRainbow(30f, Hue, 0.6f, 0.55f * a, 0.15f);
        }

        internal override void DrawLight(SpriteBatch sb) {
            Texture2D glow = GodDraw.Glow;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            sb.Draw(glow, pos, null, GodDraw.Add(new Color(140, 170, 255), 0.5f * Appear), 0f, glow.Size() / 2f, 0.55f, SpriteEffects.None, 0f);
        }

        /// <summary>两帧轮播,顺着飞行方向略微拉长,朝左飞时镜像</summary>
        internal override void DrawSolid(SpriteBatch sb) {
            Texture2D tex = (gelTex ??= ModContent.Request<Texture2D>(GelTexturePath, AssetRequestMode.ImmediateLoad)).Value;
            Rectangle frame = tex.Frame(1, 2, 0, Projectile.frameCounter / 8 % 2);
            float stretch = MathHelper.Clamp(Math.Abs(Projectile.velocity.X) / VSlimeDirector.GelMaxSpeed, 0f, 1f);
            Vector2 scale = new Vector2(1f + 0.22f * stretch, 1f - 0.1f * stretch) * DrawScale * VoidSlimeNPC.SizeScale;
            SpriteEffects flip = Facing < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            sb.Draw(tex, Projectile.Center - Main.screenPosition, frame, Color.White * Appear, Projectile.rotation, frame.Size() / 2f, scale, flip, 0f);
        }
    }
}
