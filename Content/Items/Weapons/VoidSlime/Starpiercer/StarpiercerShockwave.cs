using CalamityEntropy.Assets.Register;
using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.Starpiercer
{
    /// <summary>
    /// 脉冲星命中时迸出的圆形冲击波。以命中点为圆心向四周360°迅速扩大,扫过的敌人各受一次伤害,最多 6 个
    /// 不打被脉冲星直接命中的那个敌人;命中数自己计,打满也让波纹画完
    /// ai[0] 被直接命中的敌人序号;localAI[0] 已过帧数;localAI[1] 仅拥有者端,已命中的敌人数
    /// </summary>
    public class StarpiercerShockwave : ModProjectile
    {
        private const int MaxTargets = 6;               //最多命中的敌人数
        private const float StartRadius = 16f;          //刚迸出时的半径,像素
        private const float EndRadius = 240f;           //扩到头的半径,像素,15 格
        private const float ExpandFrames = 16f;         //扩到头所需帧数,期间才有伤害
        private const float FadeFrames = 8f;            //扩到头后淡出的帧数
        private const int Size = 16;                    //自身判定边长,像素,只影响绘制裁剪
        private const int DrawFluff = 320;              //绘制裁剪放宽,像素,大于最大半径
        private const float CircleRadiusAtOne = 1024f;  //HollowCircleSoftEdge 贴图半边长,像素
        private const float LeadScale = 1.07f;          //前导光环相对本体的半径比例
        private const float LeadOpacity = 0.65f;
        private const float BodyOpacity = 0.85f;
        private const int LightPoints = 8;              //沿圆周均匀布光的点数
        private const float BlastPitch = 1.1f;          //爆发声音高,CEUtils.PlaySound 以 1 为原调
        private const float BlastVolume = 0.6f;
        private const int BlastInstances = 3;           //爆发声同时最多几个
        private static readonly Color BodyColor = new Color(223, 248, 255, 220);   //波环本体
        private static readonly Color LeadColor = new Color(115, 150, 253);       //前导光环
        private static readonly Vector3 LightRGB = new Vector3(0.4f, 0.55f, 1f);   //照明,RGB 0-1

        private ref float Age => ref Projectile.localAI[0];
        private ref float Hits => ref Projectile.localAI[1];

        private float Radius => MathHelper.Lerp(StartRadius, EndRadius, EaseOut(Math.Min(Age / ExpandFrames, 1f)));

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = DrawFluff;
        }

        public override void SetDefaults() {
            Projectile.width = Size;
            Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = (int)(ExpandFrames + FadeFrames);
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        private static float EaseOut(float x) {
            float left = 1f - x;
            return 1f - left * left;
        }

        public override void AI() {
            Age++;
            if (Age == 1f) {
                CEUtils.PlaySound("shockBlast", BlastPitch, Projectile.Center, BlastInstances, BlastVolume);
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            float radius = Radius;
            for (int i = 0; i < LightPoints; i++) {
                float a = MathHelper.TwoPi * i / LightPoints;
                Lighting.AddLight(Projectile.Center + a.ToRotationVector2() * radius, LightRGB);
            }
        }

        public override bool? CanHitNPC(NPC target) {
            if (Age > ExpandFrames || Hits >= MaxTargets || target.whoAmI == (int)Projectile.ai[0]) {
                return false;
            }
            return null;
        }

        //圆形冲击波判定:目标判定框与当前扩散圆相交即命中
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            return EGlobalProjectile.CircleIntersectsRectangle(Projectile.Center, Radius, targetHitbox);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            Hits++;
        }

        public override bool ShouldUpdatePosition() {
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            float opacity = Age <= ExpandFrames ? 1f : Utils.GetLerpValue(ExpandFrames + FadeFrames, ExpandFrames, Age, true);
            float radius = Radius;
            Vector2 center = Projectile.Center - Main.screenPosition;
            Texture2D ring = CEExtraAssets.HollowCircleSoftEdge;
            float ringScale = radius / CircleRadiusAtOne;

            //内层半透明冰蓝柔光场 + 实体圆环
            Texture2D glow = CEExtraAssets.Glow;
            Main.EntitySpriteDraw(glow, center, null, LeadColor with { A = 0 } * (0.22f * opacity), 0f, glow.Size() * 0.5f, radius * 1.9f / glow.Width, SpriteEffects.None);
            Main.spriteBatch.UseBlendState(BlendState.NonPremultiplied, SamplerState.LinearClamp);
            Main.EntitySpriteDraw(ring, center, null, BodyColor with { A = (byte)MathHelper.Clamp(255f * BodyOpacity * opacity, 0f, 255f) }, 0f, ring.Size() * 0.5f, ringScale, SpriteEffects.None);
            Main.spriteBatch.UseBlendState(BlendState.Additive, SamplerState.LinearClamp);
            Main.EntitySpriteDraw(ring, center, null, LeadColor * (LeadOpacity * opacity), 0f, ring.Size() * 0.5f, ringScale * LeadScale, SpriteEffects.None);
            Main.spriteBatch.ExitShaderRegion();

            //外缘高能锐利光环
            GodDraw.BeginAdditive();
            GodDraw.RingStrip(GodDraw.SoftLine, Projectile.Center, radius, MathHelper.Lerp(10f, 4f, Math.Min(Age / ExpandFrames, 1f)), GodDraw.Add(BodyColor, 0.9f * opacity), 0f, MathHelper.TwoPi, 48);
            GodDraw.End();
            return false;
        }
    }
}
