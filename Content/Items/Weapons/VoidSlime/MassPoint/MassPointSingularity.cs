using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.MassPoint
{
    //跟随悠悠球的黑洞,久未命中或收回时快速塌缩
    //ai[0]宿主悠悠球identity,ai[1]=1塌缩(主人端同步)
    public class MassPointSingularity : ModProjectile
    {
        public const float Radius = 80f;                //判定半径(px,5格)
        public const int HitCooldown = 6;               //局部无敌帧
        public const int IdleFrames = 180;              //无命中塌缩阈值(帧,3秒)
        private const int GrowFrames = 40;              //成长(帧)
        private const int CollapseFrames = 20;          //塌缩(帧)
        private const int KeepAliveFrames = 2;
        private const float MinDamageSize = 0.25f;      //开判定尺寸阈值
        private const float CoreFraction = 0.6f;        //黑盘占旋流盘比
        private const float Spin = 1.6f;
        //VDScreenFx引力透镜
        private const float LensStrength = 0.09f;
        private const float LensRadius = 240f;          //px
        //多层吸积环与视界参数(按判定半径倍率)
        private const float HazeScale = 3.6f;
        private const float HazeOpacity = 0.75f;
        private const float RedRingRadius = 1.32f;
        private const float RedRingHalf = 0.34f;
        private const float OrangeRingRadius = 1.14f;
        private const float OrangeRingHalf = 0.16f;
        private const float YellowRingRadius = 1.04f;
        private const float YellowRingHalf = 0.07f;
        private const float HorizonRadius = 0.99f;
        private const float PhotonRingHalf = 0.028f;
        private const int Streaks = 5;
        private const float StreakRadiusMin = 1.25f;
        private const float StreakRadiusMax = 1.75f;
        private const float StreakArc = 1.4f;           //细流弧长(rad)
        private const float StreakHalf = 0.018f;
        private const float StreakSpin = 0.9f;          //rad/秒
        private const int InwardSparks = 2;
        private const float SparkSpawnReach = 1.6f;     //半径倍率
        private const int SparkLife = 14;               //帧
        private const int BurstCount = 10;
        private const int SoundInstances = 2;
        private const float FormVolume = 0.5f;
        private const float CollapseVolume = 0.45f;

        private static readonly Color DiskColor = new(255, 96, 30);
        private static readonly Color HotColor = new(255, 214, 110);
        private static readonly Color HaloColor = new(120, 26, 70);
        private static readonly Color RedColor = new(220, 40, 30);
        private static readonly Color OrangeColor = new(255, 120, 30);
        private static readonly Color YellowColor = new(255, 214, 90);
        private static readonly Color PhotonColor = new(255, 250, 230);

        private int growTimer;
        private int collapseTimer;
        private bool formSoundPlayed;
        private bool collapseSoundPlayed;

        private bool Collapsing => Projectile.ai[1] == 1f;

        private float Size {
            get {
                float grow = GodDraw.EaseOut(growTimer / (float)GrowFrames);
                return grow * (1f - GodDraw.EaseIn(collapseTimer / (float)CollapseFrames));
            }
        }

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetDefaults() {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.MeleeNoSpeed;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.timeLeft = KeepAliveFrames;
            Projectile.hide = true;
        }

        public override bool ShouldUpdatePosition() => false;

        private Projectile FindYoyo() {
            int type = ModContent.ProjectileType<MassPointYoyo>();
            int identity = (int)Projectile.ai[0];
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == Projectile.owner && p.type == type && p.identity == identity)
                    return p;
            }
            return null;
        }

        public override void AI() {
            Projectile.timeLeft = KeepAliveFrames;
            Projectile yoyo = FindYoyo();
            if (yoyo != null)
                Projectile.Center = yoyo.Center;
            if (Projectile.owner == Main.myPlayer && !Collapsing) {
                if (yoyo?.ModProjectile is not MassPointYoyo host || host.FramesSinceHit >= IdleFrames) {
                    Projectile.ai[1] = 1f;
                    Projectile.netUpdate = true;
                }
            }
            if (Collapsing) {
                if (++collapseTimer >= CollapseFrames) {
                    Projectile.Kill();
                    return;
                }
            }
            else if (growTimer < GrowFrames) {
                growTimer++;
            }
            if (Main.dedServ)
                return;
            PlayCues();
            float size = Size;
            VDScreenFx.ReportLens(Projectile.Center, LensStrength * size, LensRadius * Math.Max(size, MinDamageSize));
            if (Collapsing)
                return;
            for (int i = 0; i < InwardSparks; i++) {
                Vector2 dir = Main.rand.NextVector2Unit();
                float reach = Radius * size * SparkSpawnReach * Main.rand.NextFloat(0.8f, 1.2f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center + dir * reach, (-dir).RotatedBy(0.5f) * Main.rand.NextFloat(3f, 5f), HotColor * 0.8f, 0.035f)
                    .Configure(false, SparkLife, new Vector2(0.5f, 1.3f));
            }
        }

        private void PlayCues() {
            if (!formSoundPlayed) {
                formSoundPlayed = true;
                CEUtils.PlaySound("VoidAnticipation", 1.2f, Projectile.Center, SoundInstances, CEUtils.WeapSound * FormVolume);
            }
            if (Collapsing && !collapseSoundPlayed) {
                collapseSoundPlayed = true;
                CEUtils.PlaySound("voidSound", 1.3f, Projectile.Center, SoundInstances, CEUtils.WeapSound * CollapseVolume);
            }
        }

        public override bool? CanDamage() => !Collapsing && Size >= MinDamageSize ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => targetHitbox.Distance(Projectile.Center) <= Radius * Size;

        public override void OnKill(int timeLeft) {
            if (Main.dedServ)
                return;
            for (int i = 0; i < BurstCount; i++) {
                Vector2 dir = Main.rand.NextVector2Unit();
                PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center + dir * Radius * 0.3f, dir * Main.rand.NextFloat(3f, 7f), HotColor, 0.04f)
                    .Configure(false, SparkLife, new Vector2(0.5f, 1.4f));
            }
        }

        //画在NPC后避免遮挡敌人
        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
            behindNPCs.Add(index);
        }

        public override bool PreDraw(ref Color lightColor) {
            float size = Size;
            if (size <= 0.01f)
                return false;
            float radius = Radius * size;
            Vector2 c = Projectile.Center;
            Texture2D glow = GodDraw.Glow;
            Texture2D line = GodDraw.SoftLine;
            float time = Main.GlobalTimeWrappedHourly;
            float tilt = -0.34f + 0.08f * MathF.Sin(time * 0.9f + Projectile.whoAmI);

            //后层:深紫暗晕 + 多层引力透镜环 + 后半倾斜吸积盘
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, c, GodDraw.Add(HaloColor, HazeOpacity * size), 0f, radius * HazeScale / (glow.Width * 0.4f));
            GodDraw.RingStrip(line, c, radius * RedRingRadius, radius * RedRingHalf, GodDraw.Add(RedColor, 0.5f * size), 0f, MathHelper.TwoPi, 64);
            GodDraw.RingStrip(line, c, radius * OrangeRingRadius, radius * OrangeRingHalf, GodDraw.Add(OrangeColor, 0.75f * size), 0f, MathHelper.TwoPi, 64);
            GodDraw.RingStrip(line, c, radius * YellowRingRadius, radius * YellowRingHalf, GodDraw.Add(YellowColor, 0.85f * size), 0f, MathHelper.TwoPi, 64);
            Content.NPCs.VoidSlime.VoidSlime.DrawTiltedDiskHalf(c, radius * 2.2f, radius * 0.4f, tilt, radius * 0.24f, RedColor * (0.7f * size), false);
            Content.NPCs.VoidSlime.VoidSlime.DrawTiltedDiskHalf(c, radius * 1.9f, radius * 0.32f, tilt, radius * 0.13f, OrangeColor * (0.85f * size), false);
            Content.NPCs.VoidSlime.VoidSlime.DrawTiltedDiskHalf(c, radius * 1.65f, radius * 0.25f, tilt, radius * 0.055f, PhotonColor * (0.75f * size), false);
            GodDraw.End();

            //中层:升级版VDSingularity(纯黑视界 + ISCO暗缝 + 炽白光子环 + 高对比等离子旋流)
            DrawSwirl(c, radius / CoreFraction, CoreFraction, DiskColor, HotColor, Spin, size);

            //前层:横越黑洞正面的赤道吸积带 + 外圈星流细弧 + 白金光子锐缘
            GodDraw.BeginAdditive();
            Content.NPCs.VoidSlime.VoidSlime.DrawTiltedDiskHalf(c, radius * 2.2f, radius * 0.4f, tilt, radius * 0.22f, RedColor * (0.72f * size), true);
            Content.NPCs.VoidSlime.VoidSlime.DrawTiltedDiskHalf(c, radius * 1.9f, radius * 0.32f, tilt, radius * 0.12f, OrangeColor * (0.95f * size), true);
            Content.NPCs.VoidSlime.VoidSlime.DrawTiltedDiskHalf(c, radius * 1.68f, radius * 0.26f, tilt, radius * 0.052f, PhotonColor * (0.95f * size), true);
            for (int i = 0; i < Streaks; i++) {
                float k = i / (float)(Streaks - 1);
                float r = MathHelper.Lerp(StreakRadiusMin, StreakRadiusMax, k) * radius;
                float start = time * StreakSpin * (1.3f - 0.6f * k) + i * 2.4f;
                GodDraw.RingStrip(line, c, r, Math.Max(1.5f, radius * StreakHalf), GodDraw.Add(OrangeColor, (0.68f - 0.35f * k) * size), start, StreakArc, 24);
            }
            GodDraw.RingStrip(line, c, radius * HorizonRadius, Math.Max(2f, radius * PhotonRingHalf), GodDraw.Add(PhotonColor, 0.92f * size), 0f, MathHelper.TwoPi, 72);
            GodDraw.End();
            return false;
        }

        //VDSingularity预乘配AlphaBlend,着色器缺失回退普通绘制
        private static void DrawSwirl(Vector2 center, float half, float coreFraction, Color disk, Color hot, float spin, float opacity) {
            Effect shader = CEEffectAssets.VDSingularity?.Value;
            if (shader == null) {
                Texture2D disc = GodDraw.Disc;
                GodDraw.BeginAdditive();
                GodDraw.Centered(GodDraw.BloomRing, center, GodDraw.Add(disk, opacity), 0f, GodDraw.RingScale(half * 0.75f));
                GodDraw.End();
                Main.spriteBatch.Draw(disc, center - Main.screenPosition, null, Color.Black * opacity, 0f, disc.Size() / 2f, half * coreFraction * 2f / disc.Width, SpriteEffects.None, 0f);
                return;
            }
            Texture2D quad = CEUtils.getExtraTex("white");
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            Main.spriteBatch.EnterShaderRegion(BlendState.AlphaBlend, shader);
            gd.Textures[1] = CEUtils.getExtraTex("TurbulentNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            shader.Parameters["uColor"]?.SetValue(disk.ToVector3());
            shader.Parameters["uColor2"]?.SetValue(hot.ToVector3());
            shader.Parameters["uCoreRadius"]?.SetValue(coreFraction);
            shader.Parameters["uOpacity"]?.SetValue(opacity);
            shader.Parameters["uSpin"]?.SetValue(spin);
            shader.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Draw(quad, center - Main.screenPosition, null, Color.White, 0f, quad.Size() / 2f, half * 2f / quad.Width, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();
            gd.Textures[1] = null;
        }
    }
}
