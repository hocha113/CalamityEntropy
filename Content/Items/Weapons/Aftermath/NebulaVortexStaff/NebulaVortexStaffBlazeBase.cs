using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.NebulaVortexStaff
{
    /// <summary>星云烈焰克隆体基类,复用原版AI并补回半透明绘制、撞墙小判定与消散特效</summary>
    public abstract class NebulaVortexStaffBlazeBase : ModProjectile
    {
        #region 调参旋钮
        public const int FrameCount = 4;            //竖排帧数
        public const int TileBox = 8;               //撞墙边长(px),命中仍40x40
        public const int LifeUpdates = 600;         //寿命(更新,3~4次/帧)
        //拖尾与光晕
        public const int TrailLength = 10;          //更新次数
        public const int TrailMode = 2;             //位置+朝向
        public const float TrailOpacity = 0.5f;
        public const float TrailMinScale = 0.5f;
        public const float GlowVisibleFrac = 0.4f;  //Glow2可见半径占比
        public const float BloomOpacity = 0.6f;
        public const float MuzzleFlashScale = 0.2f; //Glow2缩放(1约100px)
        public const float KillFlashScale = 0.3f;
        //消散特效与音效
        public const int KillSparkCount = 6;
        public const float KillSparkSpread = 0.6f;  //rad
        public const float KillSparkMinSpeed = 3f;  //px/帧
        public const float KillSparkMaxSpeed = 9f;  //px/帧
        public const int KillMoteCount = 6;
        public const float KillVolume = 0.35f;
        public const float KillPitchVariance = 0.15f;
        public const int KillMaxInstances = 4;
        public const float MoteOpacity = 0.9f;
        public const int MuzzleFlashLife = 8;       //帧
        public const int KillFlashLife = 10;        //帧
        public const float KillSparkScale = 0.04f;
        public const int KillSparkLife = 14;        //帧
        public const float KillMoteRadius = 10f;    //px
        public const float KillMoteSpeed = 2.5f;    //px/帧
        public const float KillMoteMinScale = 0.25f;
        public const float KillMoteMaxScale = 0.45f;
        public const int KillMoteLife = 18;         //帧
        #endregion

        public static readonly Color BodyTint = new Color(255, 255, 255, 127); //原版半透明白
        public static readonly Vector2 SparkSquash = new Vector2(0.4f, 1f);    //火花宽长缩放比

        protected abstract int VanillaType { get; }
        protected abstract Color BloomColor { get; }
        protected abstract Color SparkColor { get; }
        protected abstract float BloomRadius { get; } //px
        protected abstract float KillPitch { get; }   //消散音高偏移

        private bool flashed;

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = FrameCount;
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = TrailMode;
        }

        public override void SetDefaults() {
            Projectile.CloneDefaults(VanillaType);
            AIType = VanillaType;
            Projectile.timeLeft = LifeUpdates;
        }

        public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac) {
            width = height = TileBox;
            return true;
        }

        public override Color? GetAlpha(Color lightColor) => BodyTint * Projectile.Opacity;

        public override void AI() {
            if (flashed) {
                return;
            }
            flashed = true;
            if (!Main.dedServ) {
                OnFirstUpdate();
            }
        }

        /// <summary>各端首次更新时调用(非dedServ)</summary>
        protected virtual void OnFirstUpdate() {
            PRTLoader.NewParticle<PRT_ShineParticle>(Projectile.Center, Vector2.Zero, BloomColor, MuzzleFlashScale).Configure(MoteOpacity, true, PRTDrawModeEnum.AdditiveBlend, 0f, MuzzleFlashLife);
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = KillVolume, Pitch = KillPitch, PitchVariance = KillPitchVariance, MaxInstances = KillMaxInstances }, Projectile.Center);
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < KillSparkCount; i++) {
                Vector2 vel = dir.RotatedByRandom(KillSparkSpread) * Main.rand.NextFloat(KillSparkMinSpeed, KillSparkMaxSpeed);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center, vel, SparkColor, KillSparkScale).Configure(false, KillSparkLife, SparkSquash, true);
            }
            for (int i = 0; i < KillMoteCount; i++) {
                PRTLoader.NewParticle<PRT_Light>(Projectile.Center + CEUtils.randomPointInCircle(KillMoteRadius), CEUtils.randomPointInCircle(KillMoteSpeed), BloomColor, Main.rand.NextFloat(KillMoteMinScale, KillMoteMaxScale)).Configure(MoteOpacity, lifetime: KillMoteLife);
            }
            PRTLoader.NewParticle<PRT_ShineParticle>(Projectile.Center, Vector2.Zero, BloomColor, KillFlashScale).Configure(MoteOpacity, true, PRTDrawModeEnum.AdditiveBlend, 0f, KillFlashLife);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            int frameHeight = tex.Height / FrameCount;
            Rectangle frame = new Rectangle(0, Projectile.frame * frameHeight, tex.Width, frameHeight);
            Vector2 origin = frame.Size() / 2f;
            Color body = Projectile.GetAlpha(lightColor);
            //拖尾复用同帧,越旧越淡越小
            for (int i = TrailLength - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)TrailLength;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
                Main.EntitySpriteDraw(tex, pos, frame, body * (TrailOpacity * t), Projectile.oldRot[i], origin, Projectile.scale * MathHelper.Lerp(TrailMinScale, 1f, t), SpriteEffects.None);
            }
            Main.spriteBatch.UseBlendState(BlendState.Additive);
            Texture2D glow = CEExtraAssets.Glow2;
            Main.EntitySpriteDraw(glow, Projectile.Center - Main.screenPosition, null, BloomColor * (BloomOpacity * Projectile.Opacity), 0f, glow.Size() / 2f, BloomRadius / (glow.Width * GlowVisibleFrac), SpriteEffects.None);
            Main.spriteBatch.ExitShaderRegion();
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, body, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None);
            return false;
        }
    }
}
