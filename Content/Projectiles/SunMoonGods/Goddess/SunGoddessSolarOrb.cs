using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 太阳火球:白金十字星芒核、金色光晕,身后撒一串星点火花;直飞或按 ai[0] 每帧偏转画出螺旋,速度逐帧乘到上限
    /// ai[0] 每帧偏转角,正为顺时针;localAI[0] 存活帧
    /// </summary>
    public class SunGoddessSolarOrb : GodHostileProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.SolarOrbLife;

        /// <summary>出生淡入,淡入完才判定</summary>
        private const int FadeInFrames = 8;
        private const int FadeOutFrames = 15;

        private float Age => Projectile.localAI[0];
        private float SizeScale => Projectile.ai[1] > 0f ? Projectile.ai[1] : 1f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = SunDirector.SolarOrbTrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 22;
            Projectile.height = 22;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            if (Projectile.ai[0] != 0f) {
                Projectile.velocity = Projectile.velocity.RotatedBy(Projectile.ai[0]);
            }
            float speed = Projectile.velocity.Length();
            if (speed < SunDirector.SolarOrbMaxSpeed) {
                Projectile.velocity *= Math.Min(SunDirector.SolarOrbAccel, SunDirector.SolarOrbMaxSpeed / Math.Max(speed, 0.01f));
            }
            Projectile.rotation += 0.12f;
            Lighting.AddLight(Projectile.Center, 1f, 0.75f, 0.3f);
            if (!Main.dedServ && Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(8f, 8f), DustID.GoldFlame,
                    -Projectile.velocity * 0.15f + Main.rand.NextVector2Circular(0.6f, 0.6f), 0, default, Main.rand.NextFloat(0.6f, 1f));
                d.noGravity = true;
            }
        }

        public override bool? CanDamage() => Age >= FadeInFrames ? null : false;

        public override void ModifyDamageHitbox(ref Rectangle hitbox) {
            float s = SizeScale;
            if (s != 1f) {
                int half = (int)(11f * s);
                hitbox = new Rectangle((int)Projectile.Center.X - half, (int)Projectile.Center.Y - half, half * 2, half * 2);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float fade = MathHelper.Clamp(Age / FadeInFrames, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / (float)FadeOutFrames, 0f, 1f);
            if (fade <= 0.01f) {
                return false;
            }
            Vector2 half = Projectile.Size / 2f;
            Texture2D soft = SunGoddessFx.Soft;
            Texture2D spark = SunGoddessFx.Spark;
            float time = Main.GlobalTimeWrappedHourly;

            float s = SizeScale;
            //星点拖尾:越往后越小越暗,每三个点里亮一颗小星芒
            int count = Projectile.oldPos.Length;
            for (int i = count - 1; i >= 1; i--) {
                Vector2 old = Projectile.oldPos[i];
                if (old == Vector2.Zero) {
                    continue;
                }
                float t = i / (float)count;
                Vector2 p = old + half;
                float k = (1f - t) * fade;
                SunGoddessFx.Dot(soft, p, SunGoddessFx.Glow(Color.Lerp(SunGoddessFx.Gold, SunGoddessFx.Orange, t), 0.5f * k), 30f * s * (1f - 0.7f * t));
                if (i % 3 == 0) {
                    SunGoddessFx.Dot(spark, p, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.7f * k), 16f * s * (1f - 0.5f * t), time * 3f + i);
                }
            }

            DrawBody(Projectile.Center, s, fade, Projectile.rotation, Projectile.whoAmI);
            return false;
        }

        /// <summary>火球本体:暗底、橙金光晕、白热芯、两层错开 45° 的十字星芒;烈日裁决的公转火球按纵深传 scale</summary>
        public static void DrawBody(Vector2 c, float scale, float fade, float rotation, int seed) {
            Texture2D soft = SunGoddessFx.Soft;
            Texture2D spark = SunGoddessFx.Spark;
            //实体暗底,亮天上靠它出轮廓
            SunGoddessFx.Dot(soft, c, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.55f * fade), 46f * scale);
            SunGoddessFx.Dot(soft, c, SunGoddessFx.Glow(SunGoddessFx.Orange, 0.55f * fade), 88f * scale);
            SunGoddessFx.Dot(soft, c, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.8f * fade), 52f * scale);
            SunGoddessFx.Dot(soft, c, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, fade), 24f * scale);
            float twinkle = 0.85f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 16f + seed);
            SunGoddessFx.Dot(spark, c, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, fade), 66f * twinkle * scale, rotation);
            SunGoddessFx.Dot(spark, c, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.7f * fade), 42f * twinkle * scale, rotation + MathHelper.PiOver4);
        }
    }
}
