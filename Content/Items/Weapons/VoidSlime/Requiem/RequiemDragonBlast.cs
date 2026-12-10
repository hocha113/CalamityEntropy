using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.Requiem
{
    /// <summary>
    /// 龙息爆炸:半径 72 像素的圆,开头两帧判伤;画面是熔焰云纹:炽白核一闪、膨胀的橙色火球、几团向外翻卷的发光火云、四溅火星与一道冲击环
    /// ai[0] 1 为判伤的命中爆炸,0 为撞墙的纯画面;只由使用者那端生成
    /// </summary>
    public class RequiemDragonBlast : ModProjectile
    {
        public const float Radius = 72f;
        private const int DamageFrames = 2;
        private const int Lifetime = 24;
        private const int CoreFrames = 6;
        private const int CloudCount = 6;
        private const int SparkCount = 10;
        /// <summary>HollowCircleHardEdge 边长 156,半径 78;柔光贴图缩放 1 时可见半径约 44</summary>
        private const float RingTexRadius = 78f;
        private const float GlowRadiusAtOne = 44f;
        private static readonly Color Flame = new(255, 130, 40);
        private static readonly Color Ember = new(255, 70, 30);
        private static readonly Color Hot = new(255, 236, 180);

        public override string Texture => CEUtils.WhiteTexPath;

        private float Age => Projectile.localAI[0];

        public override void SetDefaults() {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override bool? CanDamage() => Projectile.ai[0] > 0f && Age <= DamageFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => EGlobalProjectile.CircleIntersectsRectangle(Projectile.Center, Radius, targetHitbox);

        public override bool? CanCutTiles() => false;

        public override void AI() {
            if (Age == 0f && !Main.dedServ) {
                Burst();
            }
            Projectile.localAI[0]++;
            Lighting.AddLight(Projectile.Center, Flame.ToVector3() * (1.2f * Projectile.timeLeft / Lifetime));
        }

        private void Burst() {
            Vector2 c = Projectile.Center;
            CEUtils.PlaySound("explosionbig", 1.5f, c, 4, 0.35f);
            PRTLoader.NewParticle<PRT_PulseRing>(c, Vector2.Zero, Flame, 0.1f).Configure(Radius * 1.2f / RingTexRadius, 18);
            for (int i = 0; i < CloudCount; i++) {
                Vector2 v = (MathHelper.TwoPi * i / CloudCount + Main.rand.NextFloat(-0.4f, 0.4f)).ToRotationVector2() * Main.rand.NextFloat(1.5f, 3.5f);
                Color col = Color.Lerp(Flame, Ember, Main.rand.NextFloat());
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(c + v * 4f, v, col, Main.rand.NextFloat(0.7f, 1.1f)).Configure(0.85f, Main.rand.Next(22, 32), Main.rand.NextFloat(-0.06f, 0.06f), true);
            }
            for (int i = 0; i < 3; i++) {
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(c, Main.rand.NextVector2Circular(1.5f, 1.5f), new Color(50, 30, 30), Main.rand.NextFloat(0.8f, 1.2f)).Configure(0.5f, 40, Main.rand.NextFloat(-0.03f, 0.03f));
            }
            for (int i = 0; i < SparkCount; i++) {
                Vector2 v = Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 10f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(c, v, Color.Lerp(Hot, Flame, Main.rand.NextFloat()), 0.04f).Configure(false, 16, new Vector2(0.4f, 1.4f), true);
            }
            for (int i = 0; i < 8; i++) {
                Dust d = Dust.NewDustPerfect(c, DustID.SolarFlare, Main.rand.NextVector2Circular(6f, 6f), 0, default, 1.3f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float t = Age / Lifetime;
            float core = 1f - Age / CoreFrames;
            float grow = 1f - (1f - t) * (1f - t);
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Flame, 0.8f * (1f - t)), 0f, Radius * (0.7f + 0.4f * grow) / GlowRadiusAtOne);
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Ember, 0.5f * (1f - t) * (1f - t)), 0f, Radius * (1.1f + 0.5f * grow) / GlowRadiusAtOne);
            if (core > 0f) {
                GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Hot, core), 0f, Radius * 0.45f / GlowRadiusAtOne);
                GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(Color.White, core), 0f, new Vector2(0.5f, 0.9f) * (0.6f + 0.4f * core));
            }
            GodDraw.End();
            return false;
        }
    }
}
