using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.Requiem
{
    /// <summary>
    /// 安魂曲的绿色治疗脉冲:从命中点弹出后拐回使用者,碰到就回 2 点生命;不伤敌,回血只在使用者那端结算(原版 Heal 自带同步)
    /// </summary>
    public class RequiemHealPulse : ModProjectile
    {
        public const int HealAmount = 1; //每30帧回复1点生命值
        public const float Speed = 14f;
        public const float Turn = 0.12f;
        public const float ReachDistance = 24f;
        public const int LifeFrames = 180;
        public const int TrailLength = 10;
        private static readonly Color Green = new(90, 255, 140);

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = LifeFrames;
        }

        public override bool? CanDamage() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead) {
                Projectile.Kill();
                return;
            }
            Vector2 to = owner.Center - Projectile.Center;
            float dist = to.Length();
            Vector2 want = to / Math.Max(dist, 1f) * Speed;
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, Turn);
            Lighting.AddLight(Projectile.Center, Green.ToVector3() * 0.5f);
            if (dist < ReachDistance) {
                if (Projectile.owner == Main.myPlayer && !owner.moonLeech) {
                    owner.Heal(HealAmount);
                }
                if (!Main.dedServ) {
                    PRTLoader.NewParticle<PRT_SparkleCal>(owner.Center, Vector2.Zero, Color.White, 0.6f).Configure(Green, 14, 0f, 1.4f);
                }
                Projectile.Kill();
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                GodDraw.Centered(GodDraw.Glow, Projectile.oldPos[i] + Projectile.Size / 2f, GodDraw.Add(Green, 0.4f * t), 0f, 0.12f * t);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Green, 0.8f), 0f, 0.18f);
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(Color.White, 0.9f), Main.GlobalTimeWrappedHourly * 4f, 0.2f);
            GodDraw.End();
            return false;
        }
    }
}
