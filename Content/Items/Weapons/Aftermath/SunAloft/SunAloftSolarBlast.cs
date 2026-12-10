using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.SunAloft
{
    //日上三竿命中特效与白天日耀爆炸(复用晨曦6帧200x190贴图)
    //ai[0]1刀身命中/2首击震屏;ai[1]0白天爆炸/1夜晚纯视觉/2突刺大号
    public class SunAloftSolarBlast : ModProjectile
    {
        public const int Frames = 6;
        public const int TicksPerFrame = 3;
        public const int Lifetime = Frames * TicksPerFrame;
        public const int DamageFrames = 6;
        public const float HitRadius = 56f;
        //贴图光环半径约80px,按判定半径折算
        public const float DrawScale = HitRadius / 80f;
        public const float ThrustDrawScale = 0.9f;
        private const int SparkCount = 4;
        private const float SparkSpread = 0.4f;
        private const float SparkSpeedMin = 5f;
        private const float SparkSpeedMax = 9f;
        private const float SparkScale = 0.035f;
        private const int SparkLife = 10;

        public static readonly Color SparkGold = new(255, 190, 70);
        private static readonly Vector2 SparkSquash = new(0.4f, 1f);
        private static readonly Vector3 BlastLight = new(0.95f, 0.58f, 0.22f);

        private int age;

        public override string Texture => "CalamityEntropy/Content/Items/Weapons/BossLoot/Dawnlight/DawnlightBlast";

        private bool VisualOnly => Projectile.ai[1] >= 1f;
        private float Fade => Projectile.timeLeft / (float)Lifetime;

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
        }

        public override void SetDefaults() {
            Projectile.width = (int)(HitRadius * 2f);
            Projectile.height = (int)(HitRadius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override void AI() {
            if (age == 0) {
                Projectile.rotation = Projectile.velocity.ToRotation();
                SpawnVfx();
            }
            Projectile.frame = Math.Min(Frames - 1, age / TicksPerFrame);
            Projectile.scale = Projectile.ai[1] >= 2f ? ThrustDrawScale : DrawScale;
            age++;
            if (!Main.dedServ) {
                Lighting.AddLight(Projectile.Center, BlastLight * Fade);
            }
        }

        private void SpawnVfx() {
            if (Main.dedServ) {
                return;
            }
            Vector2 c = Projectile.Center;
            if (!VisualOnly) {
                CEUtils.PlaySound("cinderExplosion", Main.rand.NextFloat(1.15f, 1.3f), c, 3, 0.45f);
            }
            if (Projectile.ai[0] >= SunAloft.BladeHit) {
                CEUtils.PlaySound(Main.rand.NextBool() ? "SwordHit0" : "SwordHit1", Main.rand.NextFloat(1f, 1.15f), c, 4, 0.6f * CEUtils.WeapSound);
            }
            if (Projectile.ai[0] == SunAloft.FirstBladeHit) {
                CEUtils.SetShake(c, SunAloft.HitShake, SunAloft.ShakeRange);
            }
            float baseAngle = Projectile.rotation;
            for (int i = 0; i < SparkCount; i++) {
                float angle = baseAngle + (i - (SparkCount - 1) / 2f) * SparkSpread;
                Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(SparkSpeedMin, SparkSpeedMax);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(c, velocity, SparkGold, SparkScale).Configure(false, SparkLife, SparkSquash, true);
            }
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanDamage() => !VisualOnly && age <= DamageFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => targetHitbox.Distance(Projectile.Center) <= HitRadius;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (!VisualOnly) {
                target.AddBuff(ModContent.BuffType<FlareBurn>(), SunAloft.FlareBurnFrames);
            }
        }

        //真透明原色绘制保暗边,十字闪光不旋转
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = Projectile.GetTexture();
            int frameHeight = tex.Height / Frames;
            Rectangle frame = new Rectangle(0, frameHeight * Projectile.frame, tex.Width, frameHeight);
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, Color.White, 0f, frame.Size() / 2f, Projectile.scale, SpriteEffects.None);
            return false;
        }
    }
}
