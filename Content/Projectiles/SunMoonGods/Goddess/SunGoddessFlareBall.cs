using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 耀斑火球:猛冲途中像日耀柱那样向上抛出,受重力先升后落,拖一条火焰尾,核心是压暗底的白热球
    /// localAI[0] 存活帧
    /// </summary>
    public class SunGoddessFlareBall : GodHostileProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.FlareLife;

        private const int FadeInFrames = 6;
        private const int TrailLength = 14;
        /// <summary>火尾头部与尾端的可见半宽</summary>
        private const float TrailHead = 13f;
        private const float TrailTail = 3f;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 600;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 26;
            Projectile.height = 26;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + SunDirector.FlareGravity, SunDirector.FlareMaxFall);
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, 1.1f, 0.6f, 0.2f);
            if (!Main.dedServ) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(10f, 10f), DustID.SolarFlare,
                    -Projectile.velocity * 0.2f + Main.rand.NextVector2Circular(1f, 1f), 100, default, Main.rand.NextFloat(0.9f, 1.4f));
                d.noGravity = true;
            }
        }

        public override bool? CanDamage() => Age >= FadeInFrames ? null : false;

        public override void OnKill(int timeLeft) {
            SunVfx.Embers(Projectile.Center, 10, 2f, 6f);
        }

        public override bool PreDraw(ref Color lightColor) {
            float fade = MathHelper.Clamp(Age / FadeInFrames, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);
            if (fade <= 0.01f) {
                return false;
            }
            Texture2D streak = SunGoddessFx.Streak;
            Texture2D soft = SunGoddessFx.Soft;
            Vector2 half = Projectile.Size / 2f;
            float time = Main.GlobalTimeWrappedHourly;

            //火尾:暗琥珀衬底 → 橙身 → 白热芯,头宽尾窄
            Vector2 prev = Projectile.Center;
            int count = Projectile.oldPos.Length;
            for (int i = 1; i < count; i++) {
                Vector2 old = Projectile.oldPos[i];
                if (old == Vector2.Zero) {
                    break;
                }
                Vector2 point = old + half;
                float t = i / (float)count;
                float w = MathHelper.Lerp(TrailHead, TrailTail, t);
                float k = fade * (1f - t * t);
                SunGoddessFx.Segment(streak, prev, point, w * 1.5f, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.4f * k));
                SunGoddessFx.Segment(streak, prev, point, w, SunGoddessFx.Glow(Color.Lerp(SunGoddessFx.Orange, SunGoddessFx.Amber, t), 0.8f * k));
                SunGoddessFx.Segment(streak, prev, point, w * 0.35f, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.6f * k * (1f - t)));
                prev = point;
            }

            Vector2 c = Projectile.Center;
            float flicker = 0.9f + 0.1f * MathF.Sin(time * 22f + Projectile.whoAmI * 1.7f);
            SunGoddessFx.Dot(soft, c, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.6f * fade), 50f);
            SunGoddessFx.Dot(SunGoddessFx.Smoke, c, SunGoddessFx.Glow(SunGoddessFx.Orange, 0.45f * fade), 76f * flicker, time * 2f + Projectile.whoAmI);
            SunGoddessFx.Dot(soft, c, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.85f * fade), 44f * flicker);
            SunGoddessFx.Dot(soft, c, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, fade), 22f);
            return false;
        }
    }
}
