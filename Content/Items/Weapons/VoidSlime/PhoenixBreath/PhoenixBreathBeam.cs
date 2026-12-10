using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.PhoenixBreath
{
    /// <summary>
    /// 凤凰之息的巨型热射线:钉在持握弹幕的喷口上随瞄准转,8 帧伸到最长,持续 300 帧,最后 15 帧收细熄灭;穿墙、无限穿透,局部无敌 6 帧,命中烈日灼烧 15 秒
    /// 画面由下往上:喷口一圈燃烧的火环、VDBeamTapered 的橙金湍流光束、加法外晕与两侧翻涌的火舌、炽白的芯;沿途往外甩火星,喷射时持续轻微震屏
    /// ai[0] 持握弹幕的 identity;伤害在生成时已乘 500%
    /// </summary>
    public class PhoenixBreathBeam : ModProjectile
    {
        public const float Length = 2200f;
        /// <summary>画面半宽与判定半宽,像素</summary>
        public const float HalfWidth = 46f;
        public const float HitHalfWidth = 40f;
        private const int ExtendFrames = 8;
        private const int FadeFrames = 15;
        private const float FlowWidth = 2.4f;
        private const float RingRadius = 34f;
        private const int RingSegments = 32;
        private const float FlameRepeat = 260f;
        private const float FlameScroll = 4f;
        private const int ShakeInterval = 6;
        private const float ShakeStrength = 1.6f;
        private static readonly Color Outer = new(255, 120, 20);
        private static readonly Color Body = new(255, 190, 60);
        private static readonly Color Core = new(255, 246, 210);

        public override string Texture => CEUtils.WhiteTexPath;

        private float Age => Projectile.localAI[0];
        private Vector2 Dir => Projectile.rotation.ToRotationVector2();
        private float Reach => Length * GodDraw.EaseOut(Math.Min(1f, Age / ExtendFrames));
        private float Power => Math.Min(1f, Age / 4f) * Math.Min(1f, Projectile.timeLeft / (float)FadeFrames);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)Length + 200;
        }

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = PhoenixBreath.BeamHitCooldown;
            Projectile.timeLeft = PhoenixBreath.BeamFrames;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            Projectile held = ((int)Projectile.ai[0]).ToProj_Identity();
            if (held == null || !held.active || held.ModProjectile is not PhoenixBreathHeld h) {
                if (Projectile.timeLeft > FadeFrames) {
                    Projectile.timeLeft = FadeFrames;
                }
            }
            else {
                Projectile.Center = h.Muzzle;
                Projectile.rotation = held.rotation;
            }
            Projectile.localAI[0]++;
            float power = Power;
            DelegateMethods.v3_1 = new Vector3(1.2f, 0.75f, 0.25f) * power;
            Utils.PlotTileLine(Projectile.Center, Projectile.Center + Dir * Reach, HalfWidth * 2f, DelegateMethods.CastLightOpen);
            if (Main.dedServ) {
                return;
            }
            if (Age % ShakeInterval == 0) {
                CEUtils.SetShake(Projectile.Center, ShakeStrength * power);
            }
            if (Age % 12 == 1) {
                SoundEngine.PlaySound(SoundID.Item34 with { Pitch = -0.4f, Volume = 0.7f * power, MaxInstances = 3 }, Projectile.Center);
            }
            Embers(power);
        }

        /// <summary>沿射线随机一点往两侧甩火星,近处多远处少</summary>
        private void Embers(float power) {
            Vector2 normal = Dir.RotatedBy(MathHelper.PiOver2);
            for (int i = 0; i < 3; i++) {
                float along = Reach * Main.rand.NextFloat() * Main.rand.NextFloat();
                float side = Main.rand.NextBool() ? 1f : -1f;
                Vector2 pos = Projectile.Center + Dir * along + normal * side * HalfWidth * Main.rand.NextFloat(0.6f, 1.1f);
                Vector2 vel = normal * side * Main.rand.NextFloat(2f, 6f) + Dir * Main.rand.NextFloat(1f, 4f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(pos, vel, Color.Lerp(Body, Outer, Main.rand.NextFloat()), Main.rand.NextFloat(0.03f, 0.05f) * power)
                    .Configure(false, Main.rand.Next(14, 24), new Vector2(0.4f, 1.4f), true);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Power < 0.5f) {
                return false;
            }
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, Projectile.Center + Dir * Reach, HitHalfWidth * 2f, ref point);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<SunblazeBurn>(), PhoenixBreath.BeamBurnFrames);
        }

        private static readonly Vector2[] ring = new Vector2[RingSegments + 1];
        private static readonly Vector2[] edge = new Vector2[24];

        public override bool PreDraw(ref Color lightColor) {
            float power = Power;
            if (power <= 0.01f) {
                return false;
            }
            Vector2 start = Projectile.Center;
            Vector2 dir = Dir;
            float reach = Reach;
            float half = HalfWidth * (0.35f + 0.65f * power);
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 end = start + dir * reach;

            VDBeamDraw.Draw(start, dir, reach, half * FlowWidth, Outer, Body, 1f, 0.9f * power, Projectile.identity * 0.37f);

            GodDraw.BeginAdditive();
            GodDraw.Line(start, end, half * 1.9f, GodDraw.Add(Outer, 0.5f * power), 0.04f);
            GodDraw.Line(start, end, half * 1.1f, GodDraw.Add(Body, 0.85f * power), 0.04f);
            //两侧翻涌的火舌:沿射线的折线按两层正弦摆动,火焰纹理往外滚
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            float scroll = time * FlameScroll;
            for (int side = -1; side <= 1; side += 2) {
                for (int i = 0; i < edge.Length; i++) {
                    float t = i / (float)(edge.Length - 1);
                    float along = t * reach;
                    float wave = MathF.Sin(along * 0.015f - time * 9f * side) + 0.5f * MathF.Sin(along * 0.037f + time * 13f);
                    edge[i] = start + dir * along + normal * side * half * (0.85f + 0.22f * wave);
                }
                GodDraw.Strip(GodDraw.FireStreak, edge, t => half * 0.55f * MathF.Sin(MathHelper.Clamp(t, 0.02f, 0.98f) * MathHelper.Pi) + 3f,
                    t => GodDraw.Add(Color.Lerp(Body, Outer, t), 0.7f * power), -scroll, reach / FlameRepeat - scroll);
            }
            GodDraw.Line(start, end, half * 0.38f, GodDraw.Add(Core, power), 0.04f);
            //喷口火环:贴着枪口的一圈火,沿射线方向压扁,慢慢转
            for (int i = 0; i <= RingSegments; i++) {
                float a = time * 3f + MathHelper.TwoPi * i / RingSegments;
                ring[i] = start + dir * (MathF.Cos(a) * RingRadius * 0.35f) + normal * (MathF.Sin(a) * RingRadius * (0.9f + 0.1f * power));
            }
            GodDraw.Strip(GodDraw.FireStreak, ring, _ => 7f * power, _ => GodDraw.Add(Outer, 0.9f * power), time * 2f, time * 2f + 3f);
            GodDraw.Centered(GodDraw.Glow, start, GodDraw.Add(Body, 0.9f * power), 0f, RingRadius * 4f / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.Glow, start, GodDraw.Add(Core, power), 0f, RingRadius * 1.8f / GodDraw.Glow.Width);
            GodDraw.End();
            return false;
        }
    }
}
