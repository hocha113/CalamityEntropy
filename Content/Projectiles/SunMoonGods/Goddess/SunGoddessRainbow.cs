using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 永恒彩虹的金橙版:速度每帧偏转 ai[0],偏转量 30 帧爬到 π/360,画出外扩的螺旋火带
    /// 照原版 872:寿命 660,前后各 60 帧淡入淡出,拖尾 80 个旧位置都参与判定
    /// ai[0] 当前每帧偏转角,ai[1] 色相进度 0..1
    /// </summary>
    public class SunGoddessRainbow : GodHostileProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.HallowBossLastingRainbow;
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.RainbowLife;

        /// <summary>火带头部可见半宽,尾端收到 HalfWidthTail</summary>
        private const float HalfWidthHead = 15f;
        private const float HalfWidthTail = 3f;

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
            int life = SunDirector.RainbowLife;
            Projectile.Opacity = Utils.GetLerpValue(0f, 60f, Projectile.timeLeft, true) * Utils.GetLerpValue(life, life - 60f, Projectile.timeLeft, true);
            Projectile.velocity = Projectile.velocity.RotatedBy(Projectile.ai[0]);
            if (Projectile.ai[0] < SunDirector.RainbowTurnMax) {
                Projectile.ai[0] += SunDirector.RainbowTurnMax / SunDirector.RainbowTurnRamp;
            }
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, 0.9f * Projectile.Opacity, 0.55f * Projectile.Opacity, 0.2f * Projectile.Opacity);
        }

        public override bool? CanDamage() => Projectile.Opacity > 0.4f ? null : false;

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

            //火带:暗琥珀衬底 → 橙色主体 → 金白芯,两两相邻旧位置拉一段,头宽尾窄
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

            //头部:原版左半是星芒头,右半是拖光,先压暗点再叠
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
