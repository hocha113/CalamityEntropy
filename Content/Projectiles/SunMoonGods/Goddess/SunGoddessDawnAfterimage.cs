using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 晨曦冲刺沿途留下的金色剑形残影:原地不动,40 帧淡出,第 4 到 26 帧判定;身后接一段细锐金线连到上一道残影,连起来是一条剑影链
    /// ai[0] 朝向角
    /// </summary>
    public class SunGoddessDawnAfterimage : GodHostileProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.EmpressBlade;
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.DawnAfterimageLife;

        private const float SpriteScale = 1.2f;
        private const float HitHalfLength = 50f;
        private const float HitWidth = 14f;
        private const int HarmlessFrames = 4;
        private const int HarmfulUntil = 26;

        private float Age => SunDirector.DawnAfterimageLife - Projectile.timeLeft;

        public override void SetExtraDefaults() {
            Projectile.width = 24;
            Projectile.height = 24;
        }

        public override void AI() {
            Projectile.rotation = Projectile.ai[0];
            Projectile.velocity = Vector2.Zero;
            float fade = 1f - Age / SunDirector.DawnAfterimageLife;
            Lighting.AddLight(Projectile.Center, 0.8f * fade, 0.65f * fade, 0.25f * fade);
        }

        public override bool? CanDamage() => Age >= HarmlessFrames && Age < HarmfulUntil ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 half = Projectile.rotation.ToRotationVector2() * HitHalfLength;
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - half, Projectile.Center + half, HitWidth, ref point);
        }

        public override bool PreDraw(ref Color lightColor) {
            float age = Age;
            float fade = MathHelper.Clamp(1f - age / SunDirector.DawnAfterimageLife, 0f, 1f);
            if (fade <= 0.01f) {
                return false;
            }
            //判定窗里更亮,过了判定窗只剩一层淡金
            float hot = age < HarmfulUntil ? 1f : 0.45f;
            Vector2 center = Projectile.Center;
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            Texture2D streak = SunGoddessFx.Streak;
            Vector2 back = center - dir * SunDirector.DawnAfterimageSpacing;
            SunGoddessFx.Segment(streak, back, center, 1.2f, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.75f * fade));
            SunGoddessFx.Segment(streak, back, center, 0.5f, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.55f * fade));

            float pop = MathHelper.Lerp(1.2f, 1f, MathHelper.Clamp(age / 6f, 0f, 1f));
            SunGoddessDawnSword.DrawSword(center, Projectile.rotation, SpriteScale * pop, fade * hot, 0f, Main.GlobalTimeWrappedHourly);
            return false;
        }
    }
}
