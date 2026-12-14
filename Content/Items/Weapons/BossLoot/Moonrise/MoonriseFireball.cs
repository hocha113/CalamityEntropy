using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon;
using CalamityEntropy.Content.Particles;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.Moonrise
{
    /// <summary>月上梢头追踪火球,延迟后追踪视线内敌人,无视35防御</summary>
    //ai[0]目标NPC(主人端同步),ai[1]速度倍率(0按1,新月2),localAI[0]飞行帧数
    public class MoonriseFireball : ModProjectile
    {
        public const float NoTarget = -1f;              //ai[0]无目标
        public const float LaunchSpeed = 14f;           //出膛速度(px/帧)
        private const int Frames = 4;                   //竖排帧数
        private const int FrameTicks = 4;               //每帧停留(帧)
        private const int Size = 16;                    //判定边长(px)
        private const int LifeFrames = 150;             //寿命(帧,2.5秒)
        private const int FadeFrames = 15;              //淡出帧数
        private const int IgnoredDefense = 35;          //无视防御
        private const int TrailRecordMode = 2;          //位置+朝向
        private const int HomingDelay = 8;              //延迟追踪(帧)
        private const float HomingRange = 640f;         //索敌半径(px,40格)
        private const int RetargetInterval = 10;        //重索敌间隔(帧)
        private const float HomingSpeed = 16f;          //追踪速度(px/帧)
        private const float HomingInertia = 9f;         //转向惯性
        private const float HeadX = 14f;                //单帧(24x20)头部原点(px)
        private const float HeadY = 11f;
        private const int TrailLength = 10;
        private const float TrailOpacity = 0.55f;
        private const float TrailScaleEnd = 0.35f;
        private const float GlowSize = 48f;             //光晕直径(px)
        private const float GlowOpacity = 0.6f;
        private const float TrailDustChance = 0.4f;
        private const float TrailDustRadius = 5f;       //px
        private const float TrailDustInherit = 0.2f;
        private const float TrailDustScaleMin = 0.9f;
        private const float TrailDustScaleMax = 1.3f;
        private const int BurstDust = 14;
        private const float BurstDustSpeed = 4f;        //px/帧
        private const float BurstDustScaleMin = 1.1f;
        private const float BurstDustScaleMax = 1.6f;
        private const int BurstSparks = 6;
        private const float SparkSpread = 0.6f;         //火花偏转上限(rad)
        private const float SparkSpeedMin = 3f;         //px/帧
        private const float SparkSpeedMax = 7f;
        private const float SparkScaleMin = 0.05f;
        private const float SparkScaleMax = 0.09f;
        private const int SparkLifetime = 18;           //帧
        private const int FizzleDust = 5;
        private const float FizzleDustSpeed = 2f;       //px/帧
        private const float LaunchPitchMin = 1.2f;      //出膛音高(1为原调)
        private const float LaunchPitchMax = 1.4f;
        private const float LaunchVolume = 0.3f;
        private const int LaunchInstances = 3;
        private const float HitPitchMin = 1.2f;
        private const float HitPitchMax = 1.5f;
        private const float HitVolume = 0.35f;
        private const int HitInstances = 4;
        private const int HitSoundVariants = 2;         //moonlighthit0/1
        //蓝拖尾叠细金边、头部金边白核与火星
        private const float RimTrailScale = 0.6f;
        private const float RimTrailOpacity = 0.45f;
        private const float RimGlowSize = 26f;          //金边直径(px)
        private const float RimGlowOpacity = 0.55f;
        private const float CoreGlowSize = 12f;         //白核直径(px)
        private const float EmberChance = 0.35f;
        private const float EmberScale = 0.04f;
        private const int EmberLife = 14;               //帧
        private static readonly Color TrailColor = new Color(170, 204, 255);
        private static readonly Color RimGold = new Color(255, 214, 130);
        private static readonly Color CoreWhite = new Color(236, 244, 255, 220);
        private static readonly Color GlowColor = new Color(115, 150, 253);
        private static readonly Color SparkColor = new Color(190, 220, 255);
        private static readonly Vector3 LightRGB = new Vector3(0.35f, 0.5f, 0.9f);  //RGB 0-1

        private ref float Age => ref Projectile.localAI[0];

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = TrailRecordMode;
        }

        public override void SetDefaults() {
            Projectile.width = Size;
            Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = LifeFrames;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.ArmorPenetration = IgnoredDefense;
        }

        public override void AI() {
            Age++;
            if (Age == 1f) {
                CEUtils.PlaySound("LunarStar", Main.rand.NextFloat(LaunchPitchMin, LaunchPitchMax), Projectile.Center, LaunchInstances, LaunchVolume);
            }
            if (++Projectile.frameCounter >= FrameTicks) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Frames;
            }
            if (Age >= HomingDelay) {
                if (Projectile.owner == Main.myPlayer && (!HasTarget(out _) || (Age - HomingDelay) % RetargetInterval == 0f)) {
                    Retarget();
                }
                if (HasTarget(out NPC target)) {
                    float speedMult = Projectile.ai[1] > 0f ? Projectile.ai[1] : 1f;
                    Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.Zero) * (HomingSpeed * speedMult);
                    Projectile.velocity = (Projectile.velocity * (HomingInertia - 1f) + desired) / HomingInertia;
                }
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.Opacity = Utils.GetLerpValue(0f, FadeFrames, Projectile.timeLeft, true);
            Lighting.AddLight(Projectile.Center, LightRGB * Projectile.Opacity);
            if (!Main.dedServ && Main.rand.NextFloat() < TrailDustChance) {
                Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(TrailDustRadius, TrailDustRadius), DustID.IceTorch, Projectile.velocity * TrailDustInherit);
                dust.noGravity = true;
                dust.scale = Main.rand.NextFloat(TrailDustScaleMin, TrailDustScaleMax);
            }
            if (!Main.dedServ && Main.rand.NextFloat() < EmberChance) {
                Vector2 velocity = -Projectile.velocity.RotatedByRandom(0.5f) * Main.rand.NextFloat(0.1f, 0.3f);
                PRTLoader.NewParticle<PRT_GlowSpark>(Projectile.Center, velocity, Main.rand.NextBool() ? RimGold : SparkColor, EmberScale)
                    .Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, velocity.ToRotation(), EmberLife);
            }
        }

        //目标仅主人端选,变更时同步
        private void Retarget() {
            NPC target = CEUtils.FindTarget_HomingProj(Projectile, Projectile.Center, HomingRange, CEUtils.HomingWithTileBlockingFilter);
            float index = target == null ? NoTarget : target.whoAmI;
            if (index != Projectile.ai[0]) {
                Projectile.ai[0] = index;
                Projectile.netUpdate = true;
            }
        }

        private bool HasTarget(out NPC target) {
            int index = (int)Projectile.ai[0];
            target = index >= 0 && index < Main.maxNPCs ? Main.npc[index] : null;
            return target != null && target.CanBeChasedBy(Projectile);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<DeepSpaceFrostbite>(), MoonriseStickyFlame.DebuffFrames);
        }

        //击杀同步各端,碎裂特效放此处(timeLeft<=0为到期)
        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            if (timeLeft <= 0) {
                Scatter(FizzleDust, FizzleDustSpeed, TrailDustScaleMin, TrailDustScaleMax);
                return;
            }
            CEUtils.PlaySound("moonlighthit" + Main.rand.Next(HitSoundVariants), Main.rand.NextFloat(HitPitchMin, HitPitchMax), Projectile.Center, HitInstances, HitVolume);
            Scatter(BurstDust, BurstDustSpeed, BurstDustScaleMin, BurstDustScaleMax);
            Vector2 forward = Projectile.oldVelocity.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < BurstSparks; i++) {
                Vector2 velocity = forward.RotatedByRandom(SparkSpread) * Main.rand.NextFloat(SparkSpeedMin, SparkSpeedMax);
                PRTLoader.NewParticle<PRT_GlowSpark>(Projectile.Center, velocity, SparkColor, Main.rand.NextFloat(SparkScaleMin, SparkScaleMax)).Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, velocity.ToRotation(), SparkLifetime);
            }
        }

        private void Scatter(int count, float speed, float scaleMin, float scaleMax) {
            for (int i = 0; i < count; i++) {
                Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.IceTorch, Main.rand.NextVector2Circular(speed, speed));
                dust.noGravity = true;
                dust.scale = Main.rand.NextFloat(scaleMin, scaleMax);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Rectangle frame = texture.Frame(1, Frames, 0, Projectile.frame);
            Vector2 origin = new Vector2(HeadX, HeadY);
            float opacity = Projectile.Opacity;
            //拖尾A=0叠加,越旧越淡越小
            for (int i = TrailLength - 1; i >= 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float progress = i / (float)TrailLength;
                Vector2 position = Projectile.oldPos[i] + Projectile.Size * 0.5f - Main.screenPosition;
                Color color = TrailColor with { A = 0 } * (TrailOpacity * (1f - progress) * opacity);
                float scale = MathHelper.Lerp(1f, TrailScaleEnd, progress) * Projectile.scale;
                Main.EntitySpriteDraw(texture, position, frame, color, Projectile.oldRot[i], origin, scale, SpriteEffects.None);
                Main.EntitySpriteDraw(texture, position, frame, RimGold with { A = 0 } * (RimTrailOpacity * (1f - progress) * (1f - progress) * opacity), Projectile.oldRot[i], origin, scale * RimTrailScale, SpriteEffects.None);
            }
            Texture2D glow = CEExtraAssets.Glow;
            Vector2 center = Projectile.Center - Main.screenPosition;
            Vector2 glowOrigin = glow.Size() * 0.5f;
            Main.EntitySpriteDraw(glow, center, null, GlowColor with { A = 0 } * (GlowOpacity * opacity), 0f, glowOrigin, GlowSize / glow.Width, SpriteEffects.None);
            Main.EntitySpriteDraw(glow, center, null, RimGold with { A = 0 } * (RimGlowOpacity * opacity), 0f, glowOrigin, RimGlowSize / glow.Width, SpriteEffects.None);
            Main.EntitySpriteDraw(texture, center, frame, Color.White * opacity, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None);
            Main.EntitySpriteDraw(glow, center, null, CoreWhite * opacity, 0f, glowOrigin, CoreGlowSize / glow.Width, SpriteEffects.None);
            return false;
        }
    }
}
