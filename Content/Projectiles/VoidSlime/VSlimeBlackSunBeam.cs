using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 黑日激光:先亮一道金色细预警线,到点射出两头贯屏的细射线,黑芯金边,画法见 VSlimeDarkBeam
    /// ai[0] 朝向,ai[1] 预警帧数,ai[2] 射出帧数;位置钉死,出生包带齐参数;点亮 4 帧、收束 8 帧,亮度过半才有判定;伤害 150 / 300 / 450
    /// </summary>
    public class VSlimeBlackSunBeam : VSlimeBatchedProjectile
    {
        private const int IgniteFrames = 4;
        private const int FadeFrames = 8;
        private const float WarnHalf = 2.5f;
        private static readonly Color WarnColor = new(255, 196, 90);

        public override string Texture => CEUtils.WhiteTexPath;

        private float Angle => Projectile.ai[0];
        private int Warn => Math.Max(1, (int)Projectile.ai[1]);
        private int Fire => Math.Max(IgniteFrames + FadeFrames, (int)Projectile.ai[2]);
        private float Age => Projectile.localAI[0];
        private Vector2 Dir => Angle.ToRotationVector2();
        internal override float CullMargin => VSlimeDirector.BlackSunLength;

        private float Power => Age < Warn ? 0f
            : GodDraw.EaseOut(GodDraw.Span(Age, Warn, Warn + IgniteFrames)) * GodDraw.Span(Warn + Fire - Age, 0f, FadeFrames);

        public override void SetExtraDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Warn + Fire + 1;
                Projectile.rotation = Angle;
            }
            Projectile.localAI[0]++;
            if (Main.dedServ) {
                return;
            }
            if (Age == Warn) {
                float along = MathHelper.Clamp(Vector2.Dot(Main.LocalPlayer.Center - Projectile.Center, Dir), -VSlimeDirector.BlackSunLength, VSlimeDirector.BlackSunLength);
                Vector2 near = Projectile.Center + Dir * along;
                VSlimeVfx.Cue("void_laser", near, 1.25f, 0.45f, 4);
                SoundEngine.PlaySound(SoundID.Item72 with { Volume = 0.4f, Pitch = -0.2f, MaxInstances = 4 }, near);
                VSlimeVfx.Shake(near, 2.5f);
            }
            float power = Power;
            if (power > 0.1f) {
                DelegateMethods.v3_1 = new Vector3(1f, 0.7f, 0.25f) * power;
                Utils.PlotTileLine(Projectile.Center - Dir * VSlimeDirector.BlackSunLength, Projectile.Center + Dir * VSlimeDirector.BlackSunLength, 24f, DelegateMethods.CastLightOpen);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Power < 0.5f) {
                return false;
            }
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - Dir * VSlimeDirector.BlackSunLength,
                Projectile.Center + Dir * VSlimeDirector.BlackSunLength, VSlimeDirector.BlackSunHitHalfWidth * 2f, ref point);
        }

        /// <summary>预警:金色细线,最后 10 帧闪烁</summary>
        internal override void DrawLight(SpriteBatch sb) {
            if (Age >= Warn) {
                return;
            }
            float p = Age / Warn;
            float flicker = Age > Warn - 10 ? 0.6f + 0.4f * MathF.Sin(Age * 1.9f) : 1f;
            float k = GodDraw.Span(Age, 0f, 5f) * (0.55f + 0.45f * p) * flicker;
            Texture2D soft = GodDraw.SoftLine;
            Vector2 scale = new Vector2(VSlimeDirector.BlackSunLength * 2f / soft.Width, (WarnHalf + 2f * p) * 2f / soft.Height);
            sb.Draw(soft, Projectile.Center - Main.screenPosition, null, GodDraw.Add(WarnColor, 0.9f * k), Angle, soft.Size() / 2f, scale, SpriteEffects.None, 0f);
        }

        internal override void QueueDarkBeam() {
            float power = Power;
            if (power <= 0.01f) {
                return;
            }
            VSlimeDarkBeam.Add(Projectile.Center - Dir * VSlimeDirector.BlackSunLength, Projectile.Center + Dir * VSlimeDirector.BlackSunLength,
                VSlimeDirector.BlackSunHalfWidth * (0.3f + 0.7f * power), power);
        }
    }
}
