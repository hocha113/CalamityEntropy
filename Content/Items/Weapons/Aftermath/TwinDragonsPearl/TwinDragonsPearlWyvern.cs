using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.TwinDragonsPearl
{
    /// <summary>金色飞龙幻影,沿圆弧穿过宝珠后溶散(Center定在宝珠处)</summary>
    //ai[0]弦方向(rad),ai[1]弯向(±1),各端同输入算同轨迹
    public class TwinDragonsPearlWyvern : ModProjectile
    {
        #region 调参旋钮
        private static readonly int[] PartFrames = { 0, 2, 1, 2, 1, 3, 4, 5 }; //图集帧号(NPC87..92)
        public const int FrameWidth = 58;               //单帧宽(px)
        public const int FrameHeight = 152;             //单帧高(px)
        public static readonly Vector2 FrameOrigin = new Vector2(20f, 78f); //旋转原点(px)
        public const float DrawScale = 0.85f;
        public const float SegmentGap = 42f * DrawScale; //节段间距(px)
        public const float HalfGap = SegmentGap / 2f;
        public const float ChordLength = 18f * 16f;     //弦长(px,18格)
        public const float BendAngle = 0.45f;           //弯角(rad)
        public const float OvershootLength = 10f * 16f; //穿珠后弧长(px,10格)
        public const float HeadSpeed = 22f;             //沿弧速度(px/帧)
        public const float FadeInLength = 40f;          //淡入弧长(px)
        public const float FadeOutLength = 56f;         //淡出弧长(px)
        public const float HitVisibility = 0.5f;        //可伤害可见度阈值
        public const float HitWidth = 26f;              //碰撞线宽(px)
        public const float SnoutReach = 64f;            //吻端延伸(px)
        public const float TailReach = 62f;             //尾尖延伸(px)
        public const int FlareBurnTime = 120;           //耀斑灼烧(帧,2秒)
        public const float BodyOpacity = 0.8f;
        public const float GlowOpacity = 0.45f;
        public const float GlowScale = 1.08f;
        public const float HeadGlowRadius = 46f;        //px
        public const float LightStrength = 0.8f;
        public const float DiveVolume = 0.3f;
        public const float DivePitchVariance = 0.25f;
        public const int DiveMaxInstances = 3;
        public const float DissolveDustChance = 0.3f;
        public const int CullFluff = 1200;              //屏外剔除余量(px)
        public const int HitboxSize = 16;               //占位边长(px),判定走Colliding
        public const int LightStride = 3;               //照明节段步长
        public const float RingStartScale = 0.05f;
        public const float PearlRingScale = 0.5f;       //环贴图156px
        public const int RingLife = 14;                 //帧
        public const float GlitterRadius = 8f;          //px
        public const float GlitterBack = 2f;            //px/帧
        public const float GlitterMinScale = 0.2f;
        public const float GlitterMaxScale = 0.35f;
        public const int GlitterLife = 14;              //帧
        public const float DissolveRadius = 14f;        //px
        public const float DissolveDrift = 3f;          //px/帧
        public const float DissolveJitter = 1.5f;       //px/帧
        public const float DissolveMinScale = 0.2f;
        public const float DissolveMaxScale = 0.4f;
        public const int DissolveLife = 18;             //帧
        public const float MoteOpacity = 0.9f;
        public const float HeadGlowOpacity = 0.5f;
        public const float GlowVisibleFrac = 0.4f;      //Glow2可见半径占比
        #endregion

        //圆弧半径、起点至宝珠弧长、终点弧长(px)
        public static readonly float ArcRadius = ChordLength / (2f * MathF.Sin(BendAngle));
        public static readonly float ArcToPearl = 2f * BendAngle * ArcRadius;
        public static readonly float ArcEnd = ArcToPearl + OvershootLength;
        public static readonly int Lifetime = (int)MathF.Ceiling((ArcEnd + (PartFrames.Length - 1) * SegmentGap) / HeadSpeed) + 1; //帧

        public static readonly Color GoldBody = new Color(255, 236, 190);
        public static readonly Color GoldGlow = new Color(255, 170, 50);
        public static readonly Color GoldSpark = new Color(255, 220, 120);

        private int age;

        private float Chord => Projectile.ai[0];
        private float Bend => Projectile.ai[1] >= 0f ? 1f : -1f;
        private float HeadArc => age * HeadSpeed;
        private Vector2 Start => Projectile.Center - Chord.ToRotationVector2() * ChordLength;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = CullFluff;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = HitboxSize;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanCutTiles() => false;

        /// <summary>采样弧长s处位置与航向(s=0起点,ArcToPearl宝珠)</summary>
        private void Sample(float s, out Vector2 pos, out float heading) {
            float b = Bend;
            float h0 = Chord - b * BendAngle;
            heading = h0 + b * s / ArcRadius;
            pos = Start + new Vector2(MathF.Sin(heading) - MathF.Sin(h0), MathF.Cos(h0) - MathF.Cos(heading)) * (ArcRadius * b);
        }

        private static float Visibility(float s) {
            float fadeIn = MathHelper.Clamp(s / FadeInLength, 0f, 1f);
            float fadeOut = MathHelper.Clamp((ArcEnd - s) / FadeOutLength, 0f, 1f);
            return fadeIn * fadeOut;
        }

        public override void AI() {
            float prevHead = HeadArc;
            age++;
            float head = HeadArc;
            Sample(head, out Vector2 headPos, out float headHeading);
            Projectile.direction = MathF.Cos(headHeading) >= 0f ? 1 : -1;
            int last = PartFrames.Length - 1;
            for (int k = 0; k <= last; k += LightStride) {
                float s = head - k * SegmentGap;
                Sample(s, out Vector2 p, out _);
                Lighting.AddLight(p, GoldGlow.ToVector3() * LightStrength * Visibility(s));
            }
            if (Main.dedServ) {
                return;
            }
            Vector2 forward = headHeading.ToRotationVector2();
            if (age == 1) {
                SoundEngine.PlaySound(SoundID.DD2_WyvernDiveDown with { Volume = DiveVolume, PitchVariance = DivePitchVariance, MaxInstances = DiveMaxInstances }, Start);
            }
            //头部穿珠时生金环
            if (prevHead < ArcToPearl && head >= ArcToPearl) {
                PRTLoader.NewParticle<PRT_PulseRing>(Projectile.Center, Vector2.Zero, GoldGlow, RingStartScale).Configure(PearlRingScale, RingLife);
            }
            float headVis = Visibility(head);
            if (headVis > 0f) {
                PRTLoader.NewParticle<PRT_Light>(headPos + CEUtils.randomPointInCircle(GlitterRadius), -forward * GlitterBack, GoldSpark * headVis, Main.rand.NextFloat(GlitterMinScale, GlitterMaxScale)).Configure(MoteOpacity, lifetime: GlitterLife);
            }
            for (int k = 0; k <= last; k++) {
                float s = head - k * SegmentGap;
                if (s < ArcEnd - FadeOutLength || s > ArcEnd || Main.rand.NextFloat() > DissolveDustChance) {
                    continue;
                }
                Sample(s, out Vector2 p, out float h);
                Vector2 drift = h.ToRotationVector2() * DissolveDrift + CEUtils.randomPointInCircle(DissolveJitter);
                PRTLoader.NewParticle<PRT_Light>(p + CEUtils.randomPointInCircle(DissolveRadius), drift, GoldSpark, Main.rand.NextFloat(DissolveMinScale, DissolveMaxScale)).Configure(MoteOpacity, lifetime: DissolveLife);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float head = HeadArc;
            int last = PartFrames.Length - 1;
            for (int k = 0; k <= last; k++) {
                float s = head - k * SegmentGap;
                if (Visibility(s) < HitVisibility) {
                    continue;
                }
                float front = k == 0 ? s + SnoutReach : s + HalfGap;
                float back = k == last ? s - TailReach : s - HalfGap;
                Sample(front, out Vector2 a, out _);
                Sample(back, out Vector2 b, out _);
                float point = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, HitWidth, ref point)) {
                    return true;
                }
            }
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<FlareBurn>(), FlareBurnTime);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            //弦朝左时水平翻转并镜像原点,保持背鳍朝上
            bool flip = Chord.ToRotationVector2().X < 0f;
            SpriteEffects fx = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origin = flip ? new Vector2(FrameWidth - FrameOrigin.X, FrameOrigin.Y) : FrameOrigin;
            float head = HeadArc;
            int last = PartFrames.Length - 1;
            for (int k = last; k >= 0; k--) {
                DrawPart(tex, k, head - k * SegmentGap, origin, fx, GoldBody * BodyOpacity, DrawScale);
            }
            Main.spriteBatch.UseBlendState(BlendState.Additive);
            for (int k = last; k >= 0; k--) {
                DrawPart(tex, k, head - k * SegmentGap, origin, fx, GoldGlow * GlowOpacity, DrawScale * GlowScale);
            }
            Texture2D glow = CEExtraAssets.Glow2;
            float headVis = Visibility(head);
            if (glow != null && headVis > 0f) {
                Sample(head + HalfGap, out Vector2 hp, out _);
                Main.EntitySpriteDraw(glow, hp - Main.screenPosition, null, GoldGlow * (HeadGlowOpacity * headVis), 0f, glow.Size() / 2f, HeadGlowRadius / (glow.Width * GlowVisibleFrac), SpriteEffects.None);
            }
            Main.spriteBatch.ExitShaderRegion();
            return false;
        }

        private void DrawPart(Texture2D tex, int k, float s, Vector2 origin, SpriteEffects fx, Color color, float scale) {
            float vis = Visibility(s);
            if (vis <= 0f) {
                return;
            }
            Sample(s, out Vector2 pos, out float heading);
            Rectangle frame = new Rectangle(0, PartFrames[k] * FrameHeight, FrameWidth, FrameHeight);
            Main.EntitySpriteDraw(tex, pos - Main.screenPosition, frame, color * vis, heading + MathHelper.PiOver2, origin, scale, fx);
        }
    }
}
