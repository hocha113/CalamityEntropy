using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 尾杀吸入星系(150/300/450,VSlimeGalaxy合批):5种形态120帧盘旋没入本体
    /// ai[0]类型0..4,ai[1]种子0..1,ai[2]色相0..1,velocity存吸收中心(不移动)
    /// </summary>
    public class VSlimeGalaxy : VSlimeBatchedProjectile
    {
        public const int Kinds = 5;
        private const float TiltMin = 0.38f; //短长轴比下限(椭圆0.5..0.9)
        private const float HitScale = 0.3f; //判定椭圆半轴比例
        private const float PlayerPad = 14f; //px
        private const int Grow = 20; //帧
        private const float BirthScale = 0.3f; //出生缩放
        private const float EndScale = 0.12f; //没入缩放

        public override string Texture => CEUtils.WhiteTexPath;

        private int Kind => (int)Projectile.ai[0];
        private float Seed => Projectile.ai[1];
        private float Hue => Projectile.ai[2];
        private Vector2 Core => Projectile.velocity;
        private float Size => MathHelper.Lerp(VSlimeDirector.GalaxySizeMin, VSlimeDirector.GalaxySizeMax, Frac(Seed * 7.13f));
        private float Tilt => Kind == 3 ? 0.5f + 0.4f * Frac(Seed * 3.71f) : MathHelper.Lerp(TiltMin, 1f, Frac(Seed * 3.71f));
        private float Turn => Frac(Seed * 9.17f) > 0.5f ? 1f : -1f;
        private float Age => Projectile.localAI[0];
        private float Flight => Math.Min(1f, Age / VSlimeDirector.FinaleGalaxyFlight);
        private float Facing => Frac(Seed * 5.37f) * MathHelper.Pi + Turn * VSlimeDirector.FinaleGalaxySwirl * 0.5f * Flight;
        private float Grown => GodDraw.EaseOut(GodDraw.Span(Age, 0f, Grow));
        private float Scale => MathHelper.Lerp(BirthScale, 1f, Grown) * MathHelper.Lerp(1f, EndScale, Flight * Flight);
        private float Appear => GodDraw.Span(Age, 0f, Grow * 0.5f) * (1f - GodDraw.Span(Flight, 0.9f, 1f));
        internal override float CullMargin => VSlimeDirector.GalaxySizeMax;
        internal override bool DrawsGalaxy => true;

        private Vector2 start; //首帧出生点

        private static float Frac(float v) => v - MathF.Floor(v);

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = VSlimeDirector.FinaleGalaxyFlight + 2;
                start = Projectile.Center;
            }
            Projectile.localAI[0]++;
            float p = Flight;
            float ease = p * p;
            Projectile.Center = Core + (start - Core).RotatedBy(Turn * VSlimeDirector.FinaleGalaxySwirl * p) * (1f - ease);
            Projectile.rotation = Facing;
            if (!Main.dedServ) {
                Vector3 light = Vector3.Lerp(Main.hslToRgb(Hue, 0.8f, 0.6f).ToVector3(), Vector3.One, 0.4f) * (0.9f * Appear);
                Lighting.AddLight(Projectile.Center, light);
            }
            if (Age >= VSlimeDirector.FinaleGalaxyFlight) {
                Absorbed();
                Projectile.Kill();
            }
        }

        /// <summary>没入落点白光星芒</summary>
        private void Absorbed() {
            if (Main.dedServ) {
                return;
            }
            Color tint = Color.Lerp(Main.hslToRgb(Hue, 0.8f, 0.7f), Color.White, 0.5f);
            PRTLoader.NewParticle<PRT_SparkleCal>(Core, Vector2.Zero, Color.White, 1.4f).Configure(tint, 18, 0f, 2.2f);
            PRTLoader.NewParticle<PRT_PulseRing>(Core, Vector2.Zero, tint, 0.1f).Configure(1.2f, 16);
            SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.4f, Pitch = 0.6f, MaxInstances = 4 }, Core);
        }

        /// <summary>转至星系局部坐标系做椭圆碰撞</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Appear < 0.6f) {
                return false;
            }
            Vector2 d = (targetHitbox.Center.ToVector2() - Projectile.Center).RotatedBy(-Facing);
            float size = Size * Scale;
            float a = size * HitScale + PlayerPad;
            float b = size * HitScale * Tilt + PlayerPad;
            return d.X * d.X / (a * a) + d.Y * d.Y / (b * b) <= 1f;
        }

        /// <summary>顶点色编码类型/种子/色相/透明度供着色器绘制</summary>
        internal override void DrawGalaxy(SpriteBatch sb) {
            float k = Appear;
            if (k <= 0.01f) {
                return;
            }
            float size = Size * Scale;
            Color code = new Color((Kind + 0.5f) / Kinds, Seed, Hue, k);
            sb.Draw(CEUtils.pixelTex, Projectile.Center - Main.screenPosition, null, code, Facing, new Vector2(0.5f), new Vector2(size, size * Tilt), SpriteEffects.None, 0f);
        }
    }
}
