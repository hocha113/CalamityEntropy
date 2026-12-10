using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.PhoenixBreath
{
    /// <summary>
    /// 金乌:射线熄灭时向四周展翅飞出的火鸟,借原版幻影凤凰箭的 8 帧火凤凰贴图;先直飞 15 帧散开,再高速追 60 格内的敌人
    /// 面板伤害,命中施加 3 秒烈日灼烧;身后一串金色残影
    /// </summary>
    public class PhoenixBreathCrow : ModProjectile
    {
        private const int Frames = 8;
        private const int FrameTicks = 4;
        private const int ExtraUpdates = 1;
        private const int LifeUpdates = 360;
        private const int SpreadUpdates = 30;
        private const float HomingRange = 60f * 16f;
        private const float HomingSpeed = 11f;
        private const float HomingLerp = 0.07f;
        private const int TrailLength = 8;
        private const float DrawScale = 0.85f;
        private static readonly Color Gold = new(255, 200, 80);

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.DD2PhoenixBowShot;

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.timeLeft = LifeUpdates;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            if (Projectile.localAI[0] == 1f && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.DD2_PhantomPhoenixShot with { Volume = 0.5f, Pitch = 0.2f, MaxInstances = 4 }, Projectile.Center);
            }
            if (Projectile.localAI[0] > SpreadUpdates) {
                NPC target = Projectile.FindTargetWithinRange(HomingRange);
                if (target != null) {
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * HomingSpeed, HomingLerp);
                }
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.spriteDirection = Projectile.velocity.X >= 0f ? 1 : -1;
            if (++Projectile.frameCounter >= FrameTicks * (1 + ExtraUpdates)) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Frames;
            }
            Lighting.AddLight(Projectile.Center, Gold.ToVector3() * 0.8f);
            if (!Main.dedServ && Main.rand.NextBool(4)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.SolarFlare, -Projectile.velocity * 0.2f, 0, default, 1.1f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<SunblazeBurn>(), PhoenixBreath.CrowBurnFrames);
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Color.White, 0.9f).Configure(Gold, 14, 0f, 1.8f);
            for (int i = 0; i < 6; i++) {
                PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center, Main.rand.NextVector2Circular(6f, 6f), Gold, 0.04f).Configure(false, 16, new Vector2(0.4f, 1.4f), true);
            }
        }

        /// <summary>贴图里火凤凰朝右飞;朝左飞时竖直翻转,保持头朝飞行方向、背朝上</summary>
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Rectangle frame = tex.Frame(1, Frames, 0, Projectile.frame);
            Vector2 origin = frame.Size() / 2f;
            SpriteEffects fx = Projectile.spriteDirection < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition, frame, GodDraw.Add(Gold, 0.4f * t), Projectile.oldRot[i], origin,
                    DrawScale * (0.7f + 0.3f * t), fx, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Gold, 0.6f), 0f, 0.4f);
            GodDraw.End();
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, frame, Color.White, Projectile.rotation, origin, DrawScale, fx, 0f);
            return false;
        }
    }
}
