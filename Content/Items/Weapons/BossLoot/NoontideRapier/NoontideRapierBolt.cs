using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.NoontideRapier
{
    /// <summary>太阳火球,直飞25帧减速后追踪敌人,命中引发金色爆炸</summary>
    //ai[0]目标NPC(-1无,主人端改同步),ai[1..2]无目标落点(鼠标)
    public class NoontideRapierBolt : ModProjectile
    {
        //单位:px/更新,更新次数(2次/帧)
        public const float DamageMult = 2f;
        public const float KnockbackMult = 0.5f;
        public const int ExtraUpdates = 1;
        public const int Lifetime = 220;
        public const int Size = 22;                     //px
        public const float SpawnOffset = 24f;           //手前偏移(px)
        public const float LaunchSpeed = 9f;
        public const float SpreadMin = 0.45f;           //出手偏角(rad)
        public const float SpreadMax = 0.95f;
        public const float SeekRadius = 400f;           //鼠标索敌半径(px,25格)
        public const float ResearchRadius = 480f;       //重索敌半径(px,30格)
        public const int HomingDelay = 25 * (ExtraUpdates + 1);   //延迟追踪(25帧)
        public const float DelayDrag = 0.97f;           //直飞阻尼
        public const float HomingSpeed = 18f;
        public const float HomingLerp = 0.1f;
        public const int HomingRamp = 24;               //追踪爬升更新数
        public const float ArriveDistance = 32f;
        public const int FadeIn = 6;
        public const int FadeOut = 20;
        public const int TrailLength = 20;
        public const float TrailScale = 0.6f;
        public const float TrailEndScale = 1.4f;
        //本体光晕(Glow2 256px)、白核与旋转星芒
        public const float HaloScale = 0.36f;
        public const float HaloAlpha = 0.75f;
        public const float CoreScale = 0.09f;
        public const float StarSpin = 1.6f;             //rad/秒
        public const float StarPulse = 0.18f;
        public const float StarPulseSpeed = 10f;        //rad/秒
        public static readonly Vector2 StarLong = new(0.32f, 2.4f);
        public static readonly Vector2 StarShort = new(0.22f, 1.2f);
        //星尘
        public const int StardustInterval = 3;          //每几次更新洒一粒
        public const float StardustSpread = 10f;
        public const float StardustDrift = 0.8f;
        //月耀爆炸
        public const float BlastVolume = 0.35f;
        public const float BlastPitchVariance = 0.2f;
        public const int MaxSounds = 3;
        public const float BlastBloomScale = 1.3f;
        public const int BlastBloomLife = 16;
        public const float BlastRingStart = 0.12f;
        public const float BlastRingEnd = 0.9f;
        public const int BlastRingLife = 18;
        public const int BlastFlameDust = 10;
        public const int BlastSmokeDust = 4;
        public const int BlastSparks = 8;
        public const float BlastSparkMinSpeed = 3f;
        public const float BlastSparkMaxSpeed = 10f;
        public const float BlastSparkScale = 0.045f;
        public const int BlastSparkLife = 16;

        public static readonly Color TrailHead = new(255, 214, 90, 120);
        public static readonly Color TrailTail = new(255, 120, 20, 50);
        public static readonly Color HaloColor = new(255, 196, 70, 0);
        public static readonly Color CoreColor = new(255, 252, 232, 255);
        public static readonly Color StarColor = new(255, 236, 160, 0);
        public static readonly Color StardustGold = new(255, 210, 90);
        public static readonly Color SparkGold = new(255, 220, 120);
        public static readonly Color BlastGold = new(255, 186, 60);
        public static readonly Vector2 SparkSquash = new(0.4f, 1f);
        public static readonly Vector2 RingSquish = new(1f, 1f);
        public static readonly Vector3 LightColor = new(0.8f, 0.6f, 0.2f);
        private static readonly SoundStyle BlastSound = SoundID.Item14 with { Volume = BlastVolume, PitchVariance = BlastPitchVariance, MaxInstances = MaxSounds, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.HallowBossRainbowStreak;

        private int TargetIndex {
            get => (int)Projectile.ai[0];
            set => Projectile.ai[0] = value;
        }

        private Vector2 FallbackPoint => new(Projectile.ai[1], Projectile.ai[2]);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = Size;
            Projectile.height = Size;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.friendly = true;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.timeLeft = Lifetime;
            Projectile.Opacity = 0f;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            float age = Projectile.localAI[0];
            Projectile.Opacity = Utils.GetLerpValue(0f, FadeIn, age, true);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, LightColor * Projectile.Opacity);
            if (!Main.dedServ && (int)age % StardustInterval == 0) {
                Stardust();
            }
            if (age <= HomingDelay) {
                Projectile.velocity *= DelayDrag;
                return;
            }

            NPC target = Main.npc.IndexInRange(TargetIndex) ? Main.npc[TargetIndex] : null;
            if (target != null && !target.CanBeChasedBy(Projectile))
                target = null;
            if (target == null && Main.myPlayer == Projectile.owner) {
                target = CEUtils.FindTarget_HomingProj(Projectile, Projectile.Center, ResearchRadius);
                int index = target?.whoAmI ?? -1;
                if (index != TargetIndex) {
                    TargetIndex = index;
                    Projectile.netUpdate = true;
                }
            }

            Vector2 heading = Projectile.velocity.SafeNormalize(Vector2.UnitY);
            Vector2 desired = heading * HomingSpeed;
            if (target != null)
                desired = (target.Center - Projectile.Center).SafeNormalize(heading) * HomingSpeed;
            else if (Projectile.localAI[1] == 0f) {
                if (Projectile.Distance(FallbackPoint) < ArriveDistance)
                    Projectile.localAI[1] = 1f;
                else
                    desired = (FallbackPoint - Projectile.Center).SafeNormalize(heading) * HomingSpeed;
            }
            float homing = HomingLerp * Utils.GetLerpValue(HomingDelay, HomingDelay + HomingRamp, age, true);
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, homing);
        }

        private void Stardust() {
            Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitY);
            Vector2 pos = Projectile.Center + Main.rand.NextVector2Circular(StardustSpread, StardustSpread);
            Vector2 vel = back * Main.rand.NextFloat(0.3f, 1.2f) + Main.rand.NextVector2Circular(StardustDrift, StardustDrift);
            PRTLoader.NewParticle<PRT_SparkleCal>(pos, vel, Color.White, Main.rand.NextFloat(0.14f, 0.26f))
                .Configure(StardustGold, Main.rand.Next(14, 24), 0.04f, 1.4f);
            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, vel, 0, default, Main.rand.NextFloat(0.8f, 1.2f));
                d.noGravity = true;
            }
        }

        //金色爆炸特效与音效
        public override void OnKill(int timeLeft) {
            if (Main.dedServ)
                return;
            SoundEngine.PlaySound(BlastSound, Projectile.Center);
            PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, CoreColor, BlastBloomScale).Configure(HaloColor, BlastBloomLife, 0f, 2.2f);
            PRTLoader.NewParticle<PRT_DirectionalPulseRing>(Projectile.Center, Vector2.Zero, BlastGold, BlastRingStart).Configure(RingSquish, 0f, BlastRingEnd, BlastRingLife);
            for (int i = 0; i < BlastFlameDust; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(6f, 6f), 0, default, Main.rand.NextFloat(1.6f, 2.4f));
                d.noGravity = true;
            }
            for (int i = 0; i < BlastSmokeDust; i++) {
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Smoke, 0f, 0f, 100, default, 1.5f);
            }
            for (int i = 0; i < BlastSparks; i++) {
                Vector2 vel = Main.rand.NextVector2Unit() * Main.rand.NextFloat(BlastSparkMinSpeed, BlastSparkMaxSpeed);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center, vel, SparkGold, BlastSparkScale).Configure(false, BlastSparkLife, SparkSquash, true);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = Projectile.GetTexture();
            Vector2 origin = tex.Size() / 2f;
            Vector2 offset = Projectile.Size / 2f - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
            float fade = Projectile.Opacity * Utils.GetLerpValue(0f, FadeOut, Projectile.timeLeft, true);
            int count = Projectile.oldPos.Length;
            for (int i = count - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;
                float t = i / (float)count;
                Color c = Color.Lerp(TrailHead, TrailTail, t) * ((1f - t) * fade);
                Main.EntitySpriteDraw(tex, Projectile.oldPos[i] + offset, null, c, Projectile.oldRot[i], origin, TrailScale * MathHelper.Lerp(1f, TrailEndScale, t), SpriteEffects.None);
            }

            Vector2 head = Projectile.Center - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
            Texture2D glow = CEExtraAssets.Glow;
            Texture2D star = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            float time = Main.GlobalTimeWrappedHourly;
            float pulse = fade * (1f + StarPulse * MathF.Cos(time * StarPulseSpeed + Projectile.whoAmI));
            float spin = time * StarSpin + Projectile.whoAmI;
            Main.EntitySpriteDraw(glow, head, null, HaloColor * (HaloAlpha * fade), 0f, glow.Size() / 2f, HaloScale * pulse, SpriteEffects.None);
            Main.EntitySpriteDraw(glow, head, null, CoreColor * fade, 0f, glow.Size() / 2f, CoreScale, SpriteEffects.None);
            Vector2 so = star.Size() / 2f;
            Main.EntitySpriteDraw(star, head, null, StarColor * pulse, spin, so, StarLong * pulse, SpriteEffects.None);
            Main.EntitySpriteDraw(star, head, null, StarColor * pulse, spin + MathHelper.PiOver2, so, StarLong * pulse, SpriteEffects.None);
            Main.EntitySpriteDraw(star, head, null, StarColor * (0.6f * pulse), spin + MathHelper.PiOver4, so, StarShort * pulse, SpriteEffects.None);
            Main.EntitySpriteDraw(star, head, null, StarColor * (0.6f * pulse), spin - MathHelper.PiOver4, so, StarShort * pulse, SpriteEffects.None);
            return false;
        }
    }
}
