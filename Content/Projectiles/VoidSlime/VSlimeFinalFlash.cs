using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using VSlimeScreenFx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeScreenFx;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 最终闪光6道旋转黑洞射线(260/520/780,中微子死亡文本):90帧预警后射420帧,闭式积分保各端一致
    /// ai[0]起始角(玩家居中),ai[1]转向±1,ai[2]本体下标
    /// </summary>
    public class VSlimeFinalFlash : VSlimeBatchedProjectile, NPCs.VoidSlime.IVSlimeAnnihilator
    {
        private const float RootSkip = 40f; //射线起始偏移(px)
        private const float WarnHalf = 4f;
        private const float VacuumPeak = 0.6f;
        private const float InvertRadius = 380f;
        private const float LensStrength = 0.06f;
        private const float LensRadius = 520f;
        private static readonly Color WarnColor = new(210, 170, 255);
        private static readonly Color RootColor = new(255, 214, 110);

        public override string Texture => CEUtils.WhiteTexPath;

        private float Age => Projectile.localAI[0];
        private float Spin => Projectile.ai[1] >= 0f ? 1f : -1f;
        private static int Warn => VSlimeDirector.FlashWarn;
        private static int Fire => VSlimeDirector.FlashFire;
        private bool Firing => Age >= Warn;
        internal override float CullMargin => VSlimeDirector.FlashLength;

        /// <summary>射线强度(6帧起满,末30帧渐隐)</summary>
        private float Power => !Firing ? 0f
            : GodDraw.Span(Age, Warn, Warn + 6) * (1f - GodDraw.Span(Age, Warn + Fire - VSlimeDirector.FlashFadeOut, Warn + Fire));

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        public override bool ShouldUpdatePosition() => false;

        /// <summary>第t帧累计转角(射线段smoothstep角速度闭式积分)</summary>
        private static float Turned(float t) {
            float warn = Warn;
            float w = VSlimeDirector.FlashWarnSpin;
            if (t <= warn) {
                return w * t;
            }
            float u = t - warn;
            float r = VSlimeDirector.FlashSpinRamp;
            float s = VSlimeDirector.FlashSpinStart;
            float e = VSlimeDirector.FlashSpinEnd;
            float swept;
            if (u <= r) {
                float x = u / r;
                swept = s * u + (e - s) * r * (x * x * x - 0.5f * x * x * x * x);
            }
            else {
                swept = s * r + (e - s) * r * 0.5f + e * (u - r);
            }
            return w * warn + swept;
        }

        private float RayAngle(int k) => Projectile.ai[0] + Spin * Turned(Age) + MathHelper.TwoPi * k / VSlimeDirector.FlashRays;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Warn + Fire + 2;
                if (!Main.dedServ) {
                    VSlimeVfx.Cue("blackholeCharge", Projectile.Center, 0.85f, 1f, 2);
                    VSlimeVfx.Cue("lasercharge", Projectile.Center, 0.6f, 0.8f, 2);
                }
            }
            Projectile.localAI[0]++;
            var boss = OwnerBoss(Projectile.ai[2]);
            if (boss == null) {
                Projectile.Kill();
                return;
            }
            Projectile.Center = boss.NPC.Center;
            if (Main.dedServ) {
                return;
            }
            if (!Firing) {
                float k = Age / Warn;
                VSlimeScreenFx.ReportVacuum(Projectile.Center, VacuumPeak * k * k);
                return;
            }
            if (Age == Warn) {
                VSlimeVfx.Flash(Projectile.Center, 0.6f);
                VSlimeVfx.SkyFlash(1f);
                VSlimeVfx.Shake(Projectile.Center, 14f);
                VSlimeScreenFx.FireInvert(Projectile.Center, InvertRadius);
                VSlimeVfx.Cue("AshesBeam", Projectile.Center, 0.8f, 1f, 2);
                SoundEngine.PlaySound(SoundID.Item122 with { Volume = 1f, Pitch = -0.4f }, Projectile.Center);
            }
            float power = Power;
            NPCs.VoidDestroyer.VDScreenFx.ReportLens(Projectile.Center, LensStrength * power, LensRadius);
            if (Age % 8 == 0) {
                VSlimeVfx.Shake(Projectile.Center, 2.5f * power);
            }
            if (Age % 2 == 0) {
                DelegateMethods.v3_1 = new Vector3(1f, 0.75f, 0.3f) * power;
                for (int k = 0; k < VSlimeDirector.FlashRays; k++) {
                    Vector2 dir = RayAngle(k).ToRotationVector2();
                    Utils.PlotTileLine(Projectile.Center, Projectile.Center + dir * 1600f, 60f, DelegateMethods.CastLightOpen);
                }
                //外泄熔金紫白火星
                for (int k = 0; k < VSlimeDirector.FlashRays; k++) {
                    if (!Main.rand.NextBool(3)) {
                        continue;
                    }
                    Vector2 dir = RayAngle(k).ToRotationVector2();
                    Vector2 normal = new(-dir.Y, dir.X);
                    float along = Main.rand.NextFloat(RootSkip + 30f, 960f);
                    float side = Main.rand.NextBool() ? 1f : -1f;
                    Vector2 pos = Projectile.Center + dir * along + normal * (side * VSlimeDirector.FlashHalfWidth * Main.rand.NextFloat(0.6f, 1.3f));
                    Vector2 vel = dir * Main.rand.NextFloat(7f, 15f) + normal * (side * Main.rand.NextFloat(1f, 3.5f));
                    Dust d = Dust.NewDustPerfect(pos, Main.rand.NextBool(3) ? DustID.GemAmethyst : DustID.GoldFlame, vel, 0, default, Main.rand.NextFloat(0.9f, 1.45f) * power);
                    d.noGravity = true;
                }
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Power < 0.5f) {
                return false;
            }
            for (int k = 0; k < VSlimeDirector.FlashRays; k++) {
                Vector2 dir = RayAngle(k).ToRotationVector2();
                float point = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center + dir * RootSkip,
                    Projectile.Center + dir * VSlimeDirector.FlashLength, VSlimeDirector.FlashHitHalfWidth * 2f, ref point)) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>预警段紫金细线与聚环;射线段奇点日冕与根部闪耀</summary>
        internal override void DrawLight(SpriteBatch sb) {
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Texture2D glow = GodDraw.Glow;
            Texture2D star = GodDraw.ThinStar;
            Texture2D ring = GodDraw.BloomRing;
            Texture2D corona = GodDraw.Corona;
            float time = Main.GlobalTimeWrappedHourly;
            if (!Firing) {
                float p = Age / Warn;
                float flicker = Age > Warn - 15 ? 0.65f + 0.35f * MathF.Sin(Age * 1.7f) : 1f;
                float k = GodDraw.Span(Age, 0f, 8f) * (0.5f + 0.5f * p) * flicker;
                Texture2D soft = GodDraw.SoftLine;
                Vector2 origin = new Vector2(0f, soft.Height / 2f);
                Vector2 outerScale = new Vector2(VSlimeDirector.FlashLength / soft.Width, (WarnHalf * 2.4f + 6f * p) * 2f / soft.Height);
                Vector2 coreScale = new Vector2(VSlimeDirector.FlashLength / soft.Width, (WarnHalf * 0.75f + 2f * p) * 2f / soft.Height);
                for (int r = 0; r < VSlimeDirector.FlashRays; r++) {
                    float angle = RayAngle(r);
                    Vector2 from = pos + angle.ToRotationVector2() * RootSkip;
                    sb.Draw(soft, from, null, GodDraw.Add(WarnColor, 0.55f * k), angle, origin, outerScale, SpriteEffects.None, 0f);
                    sb.Draw(soft, from, null, GodDraw.Add(RootColor, 0.85f * k), angle, origin, coreScale, SpriteEffects.None, 0f);
                }
                float shrink = 1.4f - 0.85f * p;
                sb.Draw(ring, pos, null, GodDraw.Add(WarnColor, 0.65f * k), time * 1.5f, ring.Size() / 2f, GodDraw.RingScale(110f * shrink), SpriteEffects.None, 0f);
                sb.Draw(glow, pos, null, GodDraw.Add(RootColor, (0.35f + 0.55f * p) * k), 0f, glow.Size() / 2f, 0.5f + 0.55f * p, SpriteEffects.None, 0f);
                sb.Draw(star, pos, null, GodDraw.Add(Color.White, 0.9f * k), -time * 2f, star.Size() / 2f, 0.35f + 0.55f * p, SpriteEffects.None, 0f);
                return;
            }
            float power = Power;
            float pulse = 0.9f + 0.1f * MathF.Sin(time * 24f);
            sb.Draw(corona, pos, null, GodDraw.Add(new Color(180, 90, 255), 0.45f * power), -time * 1.1f, corona.Size() / 2f, 0.58f * pulse, SpriteEffects.None, 0f);
            sb.Draw(corona, pos, null, GodDraw.Add(new Color(255, 160, 50), 0.6f * power), time * 1.5f, corona.Size() / 2f, 0.46f * pulse, SpriteEffects.None, 0f);
            sb.Draw(ring, pos, null, GodDraw.Add(RootColor, 0.85f * power), 0f, ring.Size() / 2f, GodDraw.RingScale(86f * pulse), SpriteEffects.None, 0f);
            sb.Draw(glow, pos, null, GodDraw.Add(RootColor, 0.95f * power), 0f, glow.Size() / 2f, 1.35f * pulse, SpriteEffects.None, 0f);
            sb.Draw(glow, pos, null, GodDraw.Add(Color.White, power), 0f, glow.Size() / 2f, 0.65f * pulse, SpriteEffects.None, 0f);
            sb.Draw(star, pos, null, GodDraw.Add(RootColor, 0.9f * power), -Age * 0.045f, star.Size() / 2f, 1.45f * pulse, SpriteEffects.None, 0f);
            sb.Draw(star, pos, null, GodDraw.Add(Color.White, power), Age * 0.03f, star.Size() / 2f, 1.05f * pulse, SpriteEffects.None, 0f);
            for (int r = 0; r < VSlimeDirector.FlashRays; r++) {
                float angle = RayAngle(r);
                Vector2 root = pos + angle.ToRotationVector2() * (RootSkip + 14f);
                sb.Draw(glow, root, null, GodDraw.Add(RootColor, 0.7f * power), 0f, glow.Size() / 2f, 0.38f, SpriteEffects.None, 0f);
                sb.Draw(star, root, null, GodDraw.Add(Color.White, 0.85f * power), angle, star.Size() / 2f, new Vector2(0.55f, 0.3f) * power, SpriteEffects.None, 0f);
            }
        }

        internal override void QueueDarkBeam() {
            float power = Power;
            if (power <= 0.01f) {
                return;
            }
            float half = VSlimeDirector.FlashHalfWidth * (0.4f + 0.6f * power);
            for (int k = 0; k < VSlimeDirector.FlashRays; k++) {
                Vector2 dir = RayAngle(k).ToRotationVector2();
                VSlimeDarkBeam.Add(Projectile.Center + dir * RootSkip, Projectile.Center + dir * VSlimeDirector.FlashLength, half, power, true);
            }
        }
    }
}
