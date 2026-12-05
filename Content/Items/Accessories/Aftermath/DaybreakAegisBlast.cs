using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>
    /// 破晓爆炸:破晓冲刺每次第一次撞中敌人时由拥有者生成,开头几帧结算圆形范围伤害,之后只放火球与冲击环
    /// velocity 是冲刺方向的单位向量,只给火星定向,弹幕本身不动
    /// </summary>
    public class DaybreakAegisBlast : ModProjectile
    {
        [VaultLoaden("CalamityEntropy/Assets/Particles/FlameExplosion")]
        private static Asset<Texture2D> ringTex;

        #region 调参旋钮
        public const float HitRadius = 80f;             //像素,5 格
        public const int DamageFrames = 2;
        //原版 612 日耀爆炸贴图 5 帧 52x52
        public const int Frames = 5;
        public const int TicksPerFrame = 4;
        public const int Lifetime = Frames * TicksPerFrame;
        public const float SheetScale = 3.1f;           //52 像素放大到约等于判定直径
        //FlameExplosion 圆环外沿在 1 倍缩放下半径约 836 像素
        public const float RingTexRadius = 836f;
        public const float RingStart = 30f;             //冲击环外沿半径,像素
        public const float RingEnd = 150f;
        public const int GlowPuffs = 10;
        public const int SmokePuffs = 6;
        public const int Sparks = 16;
        public const float Shake = 5f;
        public static readonly Color WhiteGold = new(255, 244, 214);
        public static readonly Color Gold = new(255, 214, 120);
        public static readonly Color Ember = new(255, 120, 36);
        public static readonly Color Soot = new(58, 30, 22);
        private static readonly SoundStyle FireSound = SoundID.Item74 with { Volume = 0.5f, Pitch = -0.2f, PitchVariance = 0.1f, MaxInstances = 2 };
        #endregion

        private int age;

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.SolarWhipSwordExplosion;

        private float Progress => Math.Clamp(age / (float)Lifetime, 0f, 1f);

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = (int)(HitRadius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanDamage() => age <= DamageFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => targetHitbox.Distance(Projectile.Center) <= HitRadius;

        public override bool? CanCutTiles() => false;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<FlareBurn>(), DaybreakAegis.FlareBurnFrames);
        }

        public override void AI() {
            if (age == 0) {
                Projectile.rotation = Projectile.velocity.ToRotation();
                if (!Main.dedServ) {
                    Burst();
                }
            }
            age++;
            Projectile.frame = Math.Min(Frames - 1, age / TicksPerFrame);
            Lighting.AddLight(Projectile.Center, Ember.ToVector3() * 2.2f * (1f - Progress));
        }

        private void Burst() {
            Vector2 c = Projectile.Center;
            CEUtils.PlaySound("cinderExplosion", Main.rand.NextFloat(0.85f, 0.95f), c, 3, 0.75f);
            SoundEngine.PlaySound(FireSound, c);
            CEUtils.SetShake(c, Shake);
            PRTLoader.NewParticle<PRT_ShineParticle>(c, Vector2.Zero, Ember, 2.2f).Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, 0f, 12);
            PRTLoader.NewParticle<PRT_ShineParticle>(c, Vector2.Zero, WhiteGold, 1f).Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, 0f, 10);
            //火球体积:一圈发光烟团往外翻,外面再压一层暗烟
            for (int i = 0; i < GlowPuffs; i++) {
                Vector2 dir = (MathHelper.TwoPi * i / GlowPuffs + Main.rand.NextFloat(-0.3f, 0.3f)).ToRotationVector2();
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(c + dir * Main.rand.NextFloat(8f, 24f), dir * Main.rand.NextFloat(3f, 7f), Color.Lerp(Ember, Gold, Main.rand.NextFloat()), Main.rand.NextFloat(0.7f, 1.1f))
                    .Configure(0.85f, Main.rand.Next(26, 34), 0.03f, true);
            }
            for (int i = 0; i < SmokePuffs; i++) {
                Vector2 vel = Main.rand.NextVector2Circular(3.5f, 3.5f) - Vector2.UnitY * 1.2f;
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(c + Main.rand.NextVector2Circular(30f, 30f), vel, Soot, Main.rand.NextFloat(0.8f, 1.2f))
                    .Configure(0.55f, Main.rand.Next(40, 55), 0.02f);
            }
            Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < Sparks; i++) {
                //一半顺着冲刺方向喷,一半四散
                Vector2 dir = i % 2 == 0 ? forward.RotatedByRandom(0.8f) : Main.rand.NextVector2Unit();
                Color col = i % 4 == 0 ? Color.White : Color.Lerp(Ember, Gold, Main.rand.NextFloat());
                PRTLoader.NewParticle<PRT_GlowSparkCal>(c, dir * Main.rand.NextFloat(8f, 18f), col, Main.rand.NextFloat(0.03f, 0.05f))
                    .Configure(false, Main.rand.Next(14, 22), new Vector2(0.35f, 1.4f));
            }
            for (int i = 0; i < 10; i++) {
                Dust d = Dust.NewDustPerfect(c, DustID.SolarFlare, Main.rand.NextVector2Circular(9f, 9f), 0, default, Main.rand.NextFloat(1.2f, 1.8f));
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Vector2 pos = Projectile.Center - Main.screenPosition;
            float p = Progress;
            float fade = 1f - p;
            //冲击环:真透明火环打底,外面一圈加亮
            Texture2D ring = ringTex?.Value;
            if (ring != null) {
                float radius = MathHelper.Lerp(RingStart, RingEnd, 1f - MathF.Pow(1f - p, 3f));
                float scale = radius / RingTexRadius;
                Vector2 origin = ring.Size() / 2f;
                Main.EntitySpriteDraw(ring, pos, null, Color.Lerp(Gold, Ember, p) * (0.75f * fade), Projectile.rotation, origin, scale, SpriteEffects.None);
                Main.EntitySpriteDraw(ring, pos, null, (WhiteGold with { A = 0 }) * (0.5f * fade * fade), Projectile.rotation, origin, scale * 0.94f, SpriteEffects.None);
            }
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Rectangle frame = tex.Frame(1, Frames, 0, Projectile.frame);
            Vector2 fo = frame.Size() / 2f;
            Main.EntitySpriteDraw(tex, pos, frame, Color.White * (0.7f + 0.3f * fade), Projectile.rotation, fo, SheetScale, SpriteEffects.None);
            Main.EntitySpriteDraw(tex, pos, frame, (Gold with { A = 0 }) * (0.55f * fade), Projectile.rotation, fo, SheetScale * 1.08f, SpriteEffects.None);
            return false;
        }
    }
}
