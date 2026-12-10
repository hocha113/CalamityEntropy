using CalamityEntropy.Common;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.Dawnlight
{
    //晨曦之刃命中日耀爆炸(主人端生,前2帧结算伤害)
    //ai[0]命中时剑刃指向(rad),localAI[0]已存活帧数
    public class DawnlightBlast : ModProjectile
    {
        private const int Diameter = 96;                //判定直径(px,6格)
        private const float Radius = Diameter / 2f;
        private const int DamageFrames = 2;             //伤害生效帧数
        private const int FrameCount = 6;               //6帧竖排(200x190)
        private const int FrameTicks = 3;               //每帧持续游戏帧
        private const int Lifetime = FrameCount * FrameTicks;
        private const float SheetRingRadius = 80f;      //贴图光环可见半径(px)
        private const float VisualRadius = 50f;         //目标视觉半径(px)
        private const float BaseScale = VisualRadius / SheetRingRadius;
        //火星参数(rad,px/帧,帧)
        private const int SparkCount = 4;
        private const float SparkSpread = 0.4f;
        private const float SparkSpeedMin = 5f;
        private const float SparkSpeedMax = 9f;
        private const float SparkScale = 0.035f;        //GlowSpark原图2048px
        private const int SparkLife = 10;
        //爆炸音效(限3实例)
        private const float SoundVolume = 0.35f;
        private const float SoundPitch = 0.3f;
        private const float SoundPitchRange = 0.2f;
        private const int SoundInstances = 3;

        private static readonly Color SparkGold = new(255, 190, 70);
        private static readonly Vector2 SparkSquash = new(0.4f, 1f);
        private static readonly Vector3 BlastLight = new(0.9f, 0.55f, 0.2f);

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = FrameCount;
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = Diameter;
            Projectile.height = Diameter;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override bool? CanDamage() {
            if (Projectile.localAI[0] > DamageFrames)
                return false;
            return null;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => EGlobalProjectile.CircleIntersectsRectangle(Projectile.Center, Radius, targetHitbox);

        public override bool CanHitPvp(Player target) => false;

        public override bool? CanCutTiles() => false;

        public override void AI() {
            if (Projectile.localAI[0] == 0f) {
                Projectile.rotation = Projectile.ai[0];
                if (!Main.dedServ)
                    Burst();
            }
            Projectile.frame = Math.Min((int)Projectile.localAI[0] / FrameTicks, FrameCount - 1);
            Projectile.scale = BaseScale;
            Projectile.localAI[0]++;
            if (!Main.dedServ)
                Lighting.AddLight(Projectile.Center, BlastLight * (Projectile.timeLeft / (float)Lifetime));
        }

        private void Burst() {
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = SoundVolume, Pitch = SoundPitch, PitchVariance = SoundPitchRange, MaxInstances = SoundInstances, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew }, Projectile.Center);
            for (int i = 0; i < SparkCount; i++) {
                float angle = Projectile.rotation + (i - (SparkCount - 1) / 2f) * SparkSpread;
                Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(SparkSpeedMin, SparkSpeedMax);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center, velocity, SparkGold, SparkScale).Configure(false, SparkLife, SparkSquash, true);
            }
        }

        //真透明原色绘制保暗边,十字闪光不随剑刃旋转
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            int frameHeight = tex.Height / FrameCount;
            Rectangle frame = new Rectangle(0, frameHeight * Projectile.frame, tex.Width, frameHeight);
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, Color.White, 0f, frame.Size() / 2f, Projectile.scale, SpriteEffects.None);
            return false;
        }
    }
}
