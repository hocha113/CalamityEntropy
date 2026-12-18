using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 太阳舞的金橙版:贴在本体中心的光柱,原版 923 的寿命、转角与三段线判定,整体放大 20%
    /// ai[0] 起始角,ai[1] 本体下标;localAI[0] 存活帧
    /// </summary>
    public class SunGoddessSunDance : GodHostileProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.FairyQueenSunDance;
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.DanceRayLife + 5;

        /// <summary>原版三段判定:510 长 × 宽 100、660 × 60、800 × 10,宽度再乘 0.7 倍尺寸</summary>
        private static readonly Vector3[] HitBands = { new(510f, 100f, 0f), new(660f, 60f, 0f), new(800f, 10f, 0f) };

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1400;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            if (Age >= SunDirector.DanceRayLife) {
                Projectile.Kill();
                return;
            }
            float grow = MathHelper.Clamp(Age / 20f, 0f, 1f) * MathHelper.Clamp((SunDirector.DanceRayLife - Age) / 60f, 0f, 1f);
            Projectile.scale = grow * SunDirector.DanceRayScale;
            float sweep = Utils.GetLerpValue(SunDirector.DanceSweepStart, SunDirector.DanceRayLife, Age, true);
            Projectile.rotation = Projectile.ai[0] + sweep * SunDirector.DanceRaySweep;
            NPC owner = OwnerNpc<SunGoddess>(Projectile.ai[1]);
            if (owner == null) {
                Projectile.Kill();
                return;
            }
            Projectile.Center = owner.Center;
            Projectile.velocity = Vector2.Zero;

            Vector2 dir = Projectile.rotation.ToRotationVector2();
            float length = 800f * Projectile.scale;
            for (float t = 0f; t <= 1f; t += 1f / 12f) {
                Lighting.AddLight(Projectile.Center + dir * length * t, 0.9f * grow, 0.6f * grow, 0.25f * grow);
            }
        }

        public override bool? CanDamage() => Age > SunDirector.DanceHarmlessFrames && Projectile.scale > 0.35f ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            float widthScale = Projectile.scale * 0.7f;
            float point = 0f;
            foreach (Vector3 band in HitBands) {
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, Projectile.Center + dir * band.X * Projectile.scale,
                    band.Y * widthScale, ref point)) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 原版两帧:上帧描边、下帧实心;这里先压一层放大的暗琥珀实心做轮廓,
        /// 再叠半透明橙身、金色发光身与白热描边,宽度随出场从 0.25 撑到 0.7
        /// </summary>
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = SunGoddessFx.Vanilla(ProjectileID.FairyQueenSunDance);
            Rectangle outline = tex.Frame(1, 2, 0, 0);
            Rectangle body = tex.Frame(1, 2, 0, 1);
            Vector2 origin = outline.Size() * new Vector2(0.03f, 0.5f);
            Vector2 pos = Projectile.Center - Main.screenPosition;
            float life = SunDirector.DanceRayLife;
            float fade = MathHelper.Clamp(Age / 30f, 0f, 1f) * MathHelper.Clamp((life - Age) / 30f, 0f, 1f);
            if (fade <= 0.01f || Projectile.scale <= 0.01f) {
                return false;
            }
            float open = Utils.GetLerpValue(40f, 60f, Age, true);
            Vector2 scale = new Vector2(1f, MathHelper.Lerp(0.25f, 0.7f, open)) * Projectile.scale;
            float shimmer = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 9f + Projectile.ai[0] * 3f);
            Color warm = SunGoddessFx.Band(0.45f + 0.25f * shimmer);

            Main.spriteBatch.Draw(tex, pos, body, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.5f * fade), Projectile.rotation, origin,
                scale * new Vector2(1.02f, 1.32f), SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, body, SunGoddessFx.Solid(SunGoddessFx.Amber, 0.55f * fade), Projectile.rotation, origin, scale * 1.2f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, body, SunGoddessFx.Glow(SunGoddessFx.Orange, 0.75f * fade), Projectile.rotation, origin, scale * 1.1f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, outline, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.5f * fade), Projectile.rotation, origin, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, body, SunGoddessFx.Glow(warm, (0.35f + 0.65f * open) * fade), Projectile.rotation, origin, scale, SpriteEffects.None, 0f);
            //根部的白热点,光柱从本体里迸出
            SunGoddessFx.Dot(SunGoddessFx.Soft, Projectile.Center, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.5f * fade), 120f * Projectile.scale);
            return false;
        }
    }
}
