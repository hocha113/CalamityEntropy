using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 空灵长枪的金橙版:出生定在原地 60 帧画预告线,之后沿 ai[0] 以 40 直飞,贴图与判定照原版 919
    /// ai[0] 朝向角,ai[1] 色相进度 0..1,ai[2] 为 1 时是金雾长枪;localAI[0] 存活帧
    /// </summary>
    public class SunGoddessLance : GodHostileProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + SpriteId;
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.LanceLife;

        /// <summary>淡入完成前不判定,原版 20 帧淡入</summary>
        private const int HarmlessFrames = 20;

        protected virtual int SpriteId => ProjectileID.FairyQueenLance;
        protected virtual float SpriteScale => 1f;
        protected virtual float FlySpeed => SunDirector.LanceSpeed;
        protected virtual float HitHalfLength => SunDirector.LanceHitHalfLength;
        protected virtual float HitWidth => SunDirector.LanceHitWidth;
        /// <summary>定住画预告线的帧数,满了才飞</summary>
        protected virtual int TelegraphFrames => SunDirector.LanceTelegraphFrames;
        protected virtual bool Misted => Projectile.ai[2] >= 1f;
        protected virtual Color BodyColor => new(255, 214, 140);

        private float Age => Projectile.localAI[0];
        private bool Flying => Age >= TelegraphFrames;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)SunDirector.LanceLaneLength + 200;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 24;
            Projectile.height = 24;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            Projectile.rotation = Projectile.ai[0];
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            if (!Flying) {
                Projectile.velocity = Vector2.Zero;
                if (Misted && !Main.dedServ && Main.rand.NextBool(4)) {
                    //金丝从两侧收拢到枪身
                    Vector2 from = Projectile.Center + dir.RotatedBy(MathHelper.PiOver2 * (Main.rand.NextBool() ? 1 : -1)) * Main.rand.NextFloat(30f, 70f);
                    Dust d = Dust.NewDustPerfect(from, DustID.GoldFlame, (Projectile.Center - from) * 0.08f, 0, default, Main.rand.NextFloat(0.9f, 1.3f));
                    d.noGravity = true;
                }
                return;
            }
            Projectile.velocity = dir * FlySpeed;
            Lighting.AddLight(Projectile.Center, 1f, 0.72f, 0.3f);
            if (!Main.dedServ && Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center - dir * Main.rand.NextFloat(0f, 40f), Misted ? DustID.GoldFlame : DustID.SolarFlare,
                    -dir * 2f, 100, default, Main.rand.NextFloat(0.8f, 1.2f));
                d.noGravity = true;
            }
        }

        public override bool? CanDamage() => Age >= HarmlessFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 half = Projectile.rotation.ToRotationVector2() * HitHalfLength;
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - half, Projectile.Center + half,
                HitWidth, ref point);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = SunGoddessFx.Vanilla(SpriteId);
            Vector2 origin = tex.Size() / 2f;
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            Vector2 center = Projectile.Center;
            Vector2 pos = center - Main.screenPosition;
            float age = Age;
            float appear = MathHelper.Clamp(age / 20f, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);
            if (appear <= 0.01f) {
                return false;
            }
            float time = Main.GlobalTimeWrappedHourly;
            Color hue = SunGoddessFx.Band(0.3f + 0.4f * Projectile.ai[1]);

            if (!Flying) {
                DrawTelegraph(center, dir, normal, age, hue, time);
            }

            //原版:预告末段长枪从 0.7 倍长到满尺寸
            float scale = MathHelper.Lerp(0.7f, 1f, MathHelper.Clamp((age - (TelegraphFrames - 5f)) / 5f, 0f, 1f)) * SpriteScale;
            if (Misted) {
                DrawMist(center, dir, appear, scale, time);
            }

            if (Flying) {
                //原版:飞行时身后 6 个残影,拉开 120
                for (float k = 1f; k > 0f; k -= 1f / 6f) {
                    Vector2 back = -dir * 120f * k;
                    Main.spriteBatch.Draw(tex, pos + back, null, SunGoddessFx.Glow(hue, 0.9f * (1f - k) * appear), Projectile.rotation, origin, scale, SpriteEffects.None, 0f);
                    Main.spriteBatch.Draw(tex, pos + back, null, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.35f * (1f - k) * appear), Projectile.rotation, origin,
                        scale * 0.85f, SpriteEffects.None, 0f);
                }
                if (Misted) {
                    //枪尖破空的锥环,压扁的光环横在前进方向上
                    Vector2 tip = center + dir * 52f;
                    Texture2D ring = CEUtils.getExtraTex("BloomRing");
                    float pulse = 0.75f + 0.25f * MathF.Sin(time * 30f + Projectile.whoAmI);
                    SunGoddessFx.Dot(ring, tip, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.9f * appear), new Vector2(26f, 70f) * pulse, Projectile.rotation);
                    SunGoddessFx.Dot(ring, tip - dir * 22f, SunGoddessFx.Glow(SunGoddessFx.Orange, 0.6f * appear), new Vector2(20f, 96f) * pulse, Projectile.rotation);
                }
            }

            //实体:四向暗琥珀描边垫底,再压金白枪身,最后白热芯
            for (int i = 0; i < 4; i++) {
                Vector2 offset = (MathHelper.PiOver2 * i + MathHelper.PiOver4 + Projectile.rotation).ToRotationVector2() * 2.5f;
                Main.spriteBatch.Draw(tex, pos + offset, null, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.9f * appear), Projectile.rotation, origin, scale,
                    SpriteEffects.None, 0f);
            }
            Main.spriteBatch.Draw(tex, pos, null, SunGoddessFx.Solid(BodyColor, appear), Projectile.rotation, origin, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, null, SunGoddessFx.Glow(hue, 0.55f * appear), Projectile.rotation, origin, scale * 1.1f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, null, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.6f * appear), Projectile.rotation, origin, scale * 0.8f, SpriteEffects.None, 0f);
            return false;
        }

        /// <summary>预告线:暗底衬线 + 随进度变亮变粗的金芯,沿线朝前推的光段,末 5 帧熄灭</summary>
        private void DrawTelegraph(Vector2 center, Vector2 dir, Vector2 normal, float age, Color hue, float time) {
            float telegraph = TelegraphFrames;
            float p = age / telegraph;
            float tele = MathHelper.Clamp(age / 10f, 0f, 1f) * MathHelper.Clamp((telegraph - age) / 5f, 0f, 1f);
            if (tele <= 0.01f) {
                return;
            }
            Texture2D streak = SunGoddessFx.Streak;
            Vector2 end = center + dir * SunDirector.LanceLaneLength;
            SunGoddessFx.Segment(streak, center, end, 4.5f + 2f * p, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.42f * tele));
            SunGoddessFx.Segment(streak, center, end, 1.4f + 1.8f * p, SunGoddessFx.Glow(hue, (0.45f + 0.55f * p) * tele));

            //沿线朝前推进的光段,越接近出手跑得越快
            float spacing = 420f;
            float run = (time * (600f + 900f * p) + Projectile.whoAmI * 97f) % spacing;
            for (float d = run; d < SunDirector.LanceLaneLength * 0.6f; d += spacing) {
                Vector2 a = center + dir * d;
                SunGoddessFx.Segment(streak, a, a + dir * 90f, 2.6f, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.5f * tele * (1f - d / (SunDirector.LanceLaneLength * 0.6f))));
            }

            if (Misted) {
                //金雾长枪:两缕金丝从两侧收拢成光痕
                float spread = (1f - GodEase(p)) * 46f;
                for (int side = -1; side <= 1; side += 2) {
                    Vector2 off = normal * spread * side;
                    SunGoddessFx.Segment(streak, center + off, center + dir * 1400f + off * 2.2f, 1.2f, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.7f * tele));
                }
            }
        }

        /// <summary>金雾鞘:三团慢转的烟沿枪身铺开,飞行时拖成一条往后翻卷的雾带</summary>
        private void DrawMist(Vector2 center, Vector2 dir, float appear, float scale, float time) {
            Texture2D smoke = SunGoddessFx.Smoke;
            float trail = Flying ? 1f : 0.45f;
            for (int i = 0; i < 4; i++) {
                float along = 30f - i * 34f * (Flying ? 1.6f : 1f);
                Vector2 at = center + dir * along;
                float spin = time * (1.6f + 0.4f * i) * (i % 2 == 0 ? 1f : -1f) + Projectile.whoAmI;
                float size = (70f + 16f * i) * scale * (Flying ? 1f + 0.25f * i : 1f);
                float fade = appear * (1f - i * 0.18f) * trail;
                SunGoddessFx.Dot(smoke, at, SunGoddessFx.Solid(SunGoddessFx.Amber, 0.16f * fade), new Vector2(size * 1.25f, size * 0.62f), Projectile.rotation + spin * 0.15f);
                SunGoddessFx.Dot(smoke, at, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.42f * fade), new Vector2(size, size * 0.55f), Projectile.rotation - spin * 0.2f);
            }
            SunGoddessFx.Dot(SunGoddessFx.Soft, center, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.35f * appear), new Vector2(150f, 46f) * scale, Projectile.rotation);
        }

        private static float GodEase(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return 1f - (1f - t) * (1f - t);
        }
    }

    /// <summary>
    /// 金色泰拉棱镜:晨曦剑影划出的棱镜墙,贴图换成原版泰拉棱镜放大 1.3 倍,飞行速度 36
    /// ai[2] 是在 60 帧预告之外多等的帧数,同一排先放的多等一些,整排齐射
    /// </summary>
    public class SunGoddessPrism : SunGoddessLance
    {
        protected override int SpriteId => ProjectileID.EmpressBlade;
        protected override float SpriteScale => 1.3f;
        protected override float FlySpeed => SunDirector.PrismSpeed;
        protected override float HitHalfLength => 56f;
        protected override float HitWidth => 12f;
        protected override int TelegraphFrames => SunDirector.LanceTelegraphFrames + (int)Projectile.ai[2];
        protected override bool Misted => false;
        protected override Color BodyColor => new(255, 228, 120);
    }
}
