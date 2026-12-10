using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.PhoenixBreath
{
    /// <summary>
    /// 凤凰涅槃的复苏特效,纯画面:由复活的玩家那端生成,随生成包同步到各端;跟着玩家,50 帧内一对金色火翼从背后展开再散成火星
    /// 开头一声凤鸣、一圈金色冲击环、白光一闪
    /// </summary>
    public class PhoenixBreathRebirth : ModProjectile
    {
        private const int Life = 50;
        private const int WingPoints = 14;
        private const float WingSpan = 120f;
        private const float WingLift = 70f;
        private static readonly Color Gold = new(255, 196, 70);
        private static readonly Color Flame = new(255, 120, 30);

        public override string Texture => CEUtils.WhiteTexPath;

        private float Age => Projectile.localAI[0];

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Life;
        }

        public override bool? CanDamage() => false;

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            Projectile.Center = owner.Center;
            if (Age == 0f && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.DD2_BetsyScream with { Volume = 0.55f, Pitch = 0.4f }, owner.Center);
                SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.7f, Pitch = 0.3f }, owner.Center);
                PRTLoader.NewParticle<PRT_PulseRing>(owner.Center, Vector2.Zero, Gold, 0.1f).Configure(2.4f, 26);
                PRTLoader.NewParticle<PRT_SparkleCal>(owner.Center, Vector2.Zero, Color.White, 2.2f).Configure(Gold, 20, 0f, 3f);
                if (owner.whoAmI == Main.myPlayer) {
                    CalamityEntropy.FlashEffectStrength = Math.Max(CalamityEntropy.FlashEffectStrength, 0.35f);
                }
            }
            Projectile.localAI[0]++;
            Lighting.AddLight(owner.Center, Gold.ToVector3() * 1.5f * (1f - Age / Life));
            if (!Main.dedServ && Age % 2 == 0) {
                Vector2 vel = new Vector2(Main.rand.NextFloat(-3f, 3f), -Main.rand.NextFloat(2f, 6f));
                PRTLoader.NewParticle<PRT_GlowSparkCal>(owner.Center + Main.rand.NextVector2Circular(30f, 30f), vel, Color.Lerp(Gold, Flame, Main.rand.NextFloat()), 0.045f)
                    .Configure(false, 24, new Vector2(0.4f, 1.4f), true);
            }
        }

        private static readonly Vector2[] wing = new Vector2[WingPoints];

        /// <summary>两道从肩后弯向上的火翼,先张开再淡去,外层火焰纹理、内层金芯</summary>
        public override bool PreDraw(ref Color lightColor) {
            float t = Age / Life;
            float open = GodDraw.EaseOut(Math.Min(1f, t * 3f));
            float fade = 1f - GodDraw.EaseIn(t);
            Vector2 center = Projectile.Center;
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(Gold, 0.7f * fade), 0f, 1.4f * open);
            for (int side = -1; side <= 1; side += 2) {
                for (int i = 0; i < WingPoints; i++) {
                    float u = i / (float)(WingPoints - 1);
                    float x = side * WingSpan * u * open;
                    float y = -WingLift * MathF.Sin(u * MathHelper.Pi * 0.85f) * open + 20f * u * u;
                    wing[i] = center + new Vector2(x, y);
                }
                GodDraw.Strip(GodDraw.FireStreak, wing, u => 26f * (1f - u * 0.6f) * open, u => GodDraw.Add(Color.Lerp(Gold, Flame, u), 0.85f * fade), Age * 0.05f, Age * 0.05f + 1f);
                GodDraw.Strip(GodDraw.SoftLine, wing, u => 8f * (1f - u) * open, u => GodDraw.Add(Color.White, 0.8f * fade * (1f - u)));
            }
            GodDraw.End();
            return false;
        }
    }
}
