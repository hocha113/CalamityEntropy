using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 尾杀的星系:双臂旋涡、四臂旋涡、棒旋、椭圆、环状五种,由 VSlimeRenderer 用 VSlimeGalaxy 着色器一个批次画完
    /// ai[0] 类型 0..4,ai[1] 种子 0..1,ai[2] 色相 0..1;大小、倾角、朝向都由种子推出,各端一致
    /// 匀速直线飞,出生 30 帧内从小长大,飞满 115 格前 30 帧淡出;判定是收窄到三成大小的椭圆;伤害 150 / 300 / 450
    /// </summary>
    public class VSlimeGalaxy : VSlimeBatchedProjectile
    {
        public const int Kinds = 5;
        /// <summary>倾角(短轴比长轴)的下限,椭圆星系另取 0.5 到 0.9</summary>
        private const float TiltMin = 0.38f;
        /// <summary>判定椭圆的长半轴占大小的比例,再给玩家留 14 像素</summary>
        private const float HitScale = 0.3f;
        private const float PlayerPad = 14f;
        private const int Grow = 30;
        private const int FadeFrames = 30;
        /// <summary>刚出生时的大小比例</summary>
        private const float BirthScale = 0.3f;

        public override string Texture => CEUtils.WhiteTexPath;

        private int Kind => (int)Projectile.ai[0];
        private float Seed => Projectile.ai[1];
        private float Hue => Projectile.ai[2];
        private float Size => MathHelper.Lerp(VSlimeDirector.GalaxySizeMin, VSlimeDirector.GalaxySizeMax, Frac(Seed * 7.13f));
        private float Tilt => Kind == 3 ? 0.5f + 0.4f * Frac(Seed * 3.71f) : MathHelper.Lerp(TiltMin, 1f, Frac(Seed * 3.71f));
        private float Facing => Frac(Seed * 5.37f) * MathHelper.Pi;
        private float Age => Projectile.localAI[0];
        private float Life => VSlimeDirector.GalaxyTravel / Math.Max(1f, Projectile.velocity.Length());
        private float Grown => GodDraw.EaseOut(GodDraw.Span(Age, 0f, Grow));
        private float Appear => GodDraw.Span(Age, 0f, Grow * 0.5f) * (1f - GodDraw.Span(Age, Life - FadeFrames, Life));
        internal override float CullMargin => VSlimeDirector.GalaxySizeMax;
        internal override bool DrawsGalaxy => true;

        private static float Frac(float v) => v - MathF.Floor(v);

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = (int)Life + 2;
            }
            Projectile.localAI[0]++;
            Projectile.rotation = Facing;
            if (!Main.dedServ) {
                Vector3 light = Vector3.Lerp(Main.hslToRgb(Hue, 0.8f, 0.6f).ToVector3(), Vector3.One, 0.4f) * (0.9f * Appear);
                Lighting.AddLight(Projectile.Center, light);
            }
        }

        /// <summary>把目标中心转进星系自己的坐标系,按收窄过的椭圆算</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Appear < 0.6f) {
                return false;
            }
            Vector2 d = (targetHitbox.Center.ToVector2() - Projectile.Center).RotatedBy(-Facing);
            float a = Size * Grown * HitScale + PlayerPad;
            float b = Size * Grown * HitScale * Tilt + PlayerPad;
            return d.X * d.X / (a * a) + d.Y * d.Y / (b * b) <= 1f;
        }

        /// <summary>白像素拉成星系的外接矩形,顶点色编码类型、种子、色相与不透明度,着色器按它画</summary>
        internal override void DrawGalaxy(SpriteBatch sb) {
            float k = Appear;
            if (k <= 0.01f) {
                return;
            }
            float size = Size * MathHelper.Lerp(BirthScale, 1f, Grown);
            Color code = new Color((Kind + 0.5f) / Kinds, Seed, Hue, k);
            sb.Draw(CEUtils.pixelTex, Projectile.Center - Main.screenPosition, null, code, Facing, new Vector2(0.5f), new Vector2(size, size * Tilt), SpriteEffects.None, 0f);
        }
    }
}
