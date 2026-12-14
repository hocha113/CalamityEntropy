using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>永恒彩虹金橙火带(ai[0]=每帧偏转角,ai[1]=色相0..1;前30帧虚影无伤,拖尾80点参与判定)</summary>
    public class SunGoddessRainbow : GodHostileProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.HallowBossLastingRainbow;
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.RainbowLife;

        private const float HalfWidthHead = 15f; //px,头部半宽
        private const float HalfWidthTail = 3f; //px,尾部半宽
        private const float GhostOpacity = 0.3f; //虚影期透明度
        private const int ArmFrames = 10; //帧,亮起过渡

        private float Age => SunDirector.RainbowLife - Projectile.timeLeft;
        private bool Armed => Age >= SunDirector.RainbowHarmlessFrames;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = SunDirector.RainbowTrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 30;
            Projectile.height = 30;
        }

        public override void AI() {
            float age = Age;
            float arm = Utils.GetLerpValue(SunDirector.RainbowHarmlessFrames, SunDirector.RainbowHarmlessFrames + ArmFrames, age, true);
            float ghost = GhostOpacity * Utils.GetLerpValue(0f, 12f, age, true);
            Projectile.Opacity = MathHelper.Lerp(ghost, 1f, arm) * Utils.GetLerpValue(0f, 60f, Projectile.timeLeft, true);
            Projectile.velocity = Projectile.velocity.RotatedBy(Projectile.ai[0]);
            if (Projectile.ai[0] < SunDirector.RainbowTurnMax) {
                Projectile.ai[0] += SunDirector.RainbowTurnMax / SunDirector.RainbowTurnRamp;
            }
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, 0.9f * Projectile.Opacity, 0.55f * Projectile.Opacity, 0.2f * Projectile.Opacity);
            if (!Main.dedServ && (int)age == SunDirector.RainbowHarmlessFrames) {
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, SunGoddessFx.WhiteHot, 1.1f).Configure(SunGoddessFx.Gold, 14, 0f, 1.6f);
            }
        }

        public override bool? CanDamage() => Armed && Projectile.Opacity > 0.4f ? null : false;

        public override bool CanHitPlayer(Player target) => base.CanHitPlayer(target) && Armed;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (projHitbox.Intersects(targetHitbox)) {
                return true;
            }
            Rectangle box = projHitbox;
            for (int j = 0; j < Projectile.oldPos.Length; j += 2) {
                Vector2 old = Projectile.oldPos[j];
                if (old == Vector2.Zero) {
                    continue;
                }
                box.X = (int)old.X;
                box.Y = (int)old.Y;
                if (box.Intersects(targetHitbox)) {
                    return true;
                }
            }
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            float opacity = Projectile.Opacity;
            if (opacity <= 0.01f) {
                return false;
            }
            Texture2D streak = SunGoddessFx.Streak;
            Vector2 half = Projectile.Size / 2f;
            int count = Projectile.oldPos.Length;
            Color hue = SunGoddessFx.Band(0.35f + 0.35f * Projectile.ai[1]);

            //分段火带(暗琥珀底+橙主体+白热芯)
            Vector2 prev = Projectile.Center;
            for (int i = 0; i < count; i += 2) {
                Vector2 old = Projectile.oldPos[i];
                if (old == Vector2.Zero) {
                    break;
                }
                Vector2 point = old + half;
                float t = i / (float)count;
                float w = MathHelper.Lerp(HalfWidthHead, HalfWidthTail, t);
                float fade = opacity * (1f - t * t);
                SunGoddessFx.Segment(streak, prev, point, w * 1.45f, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.32f * fade));
                SunGoddessFx.Segment(streak, prev, point, w, SunGoddessFx.Glow(Color.Lerp(hue, SunGoddessFx.Amber, t), 0.7f * fade));
                SunGoddessFx.Segment(streak, prev, point, w * 0.35f, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.55f * fade * (1f - t)));
                prev = point;
            }

            //头部(左半星芒+右半拖光)
            Texture2D tex = SunGoddessFx.Vanilla(ProjectileID.HallowBossLastingRainbow);
            Rectangle head = new Rectangle(0, 0, tex.Width / 2, tex.Height);
            Rectangle tail = new Rectangle(tex.Width / 2, 0, tex.Width / 2, tex.Height);
            Vector2 origin = head.Size() / 2f;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            SunGoddessFx.Dot(SunGoddessFx.Soft, Projectile.Center, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.45f * opacity), 64f);
            Main.spriteBatch.Draw(tex, pos, tail, SunGoddessFx.Glow(SunGoddessFx.Orange, 0.8f * opacity), Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, head, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.9f * opacity), Projectile.rotation, origin, Projectile.scale * 1.1f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, head, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, opacity), Projectile.rotation, origin, Projectile.scale * 0.9f, SpriteEffects.None, 0f);
            float twinkle = 0.8f + 0.2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 14f + Projectile.whoAmI);
            SunGoddessFx.Dot(SunGoddessFx.Spark, Projectile.Center, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.65f * opacity), 46f * twinkle, Projectile.rotation);
            return false;
        }
    }
}
