using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.StarryNight
{
    /// <summary>暗夜繁星彗星基类,落过施法高度后撞墙,样式由<see cref="Look"/>配置</summary>
    //ai[0]目标NPC(-1无,主人端同步),ai[1]开启撞墙的世界Y坐标
    public abstract class StarryNightComet : ModProjectile
    {
        #region 调参旋钮
        //单位:更新(2次/帧),px,px/更新
        public const int ExtraUpdates = 1;
        public const int Life = 240;                    //更新(约2秒)
        public const int FadeInUpdates = 10;
        public const int FadeOutUpdates = 20;
        public const float HomingRange = 800f * 1.3f;   //索敌距离(px,65格)
        public const float LoseRange = 1000f * 1.3f;    //脱锁距离(px)
        public const int RetargetInterval = 6;          //主人端重索敌(更新)
        //转向与彗尾
        public const float TurnRadius = 180f;           //转弯半径(px)
        public const float CloseRange = 240f;           //近距加成半径(px)
        public const float CloseTurnBoost = 3f;
        public const float TurnGain = 0.12f;
        public const float TurnEase = 0.18f;
        public const float SpriteScale = 1.25f;
        public const float CoreTrailWidth = 0.4f;       //炽白芯宽比
        public const int StarSpeckInterval = 7;         //金星间隔(更新)
        public static readonly Color CoreTrailColor = new(255, 250, 240);
        public static readonly Color StarGold = new(255, 226, 110);
        public const int TrailFadeFrames = 12;          //拖尾淡出(帧)
        public const float TwinklePulse = 0.15f;
        public const float TwinkleRate = 9f;            //rad/秒
        //星屑与消散特效
        public const float SparkleRadius = 5f;          //px
        public const float SparkleDrag = 0.06f;
        public const int SparkleLife = 16;              //帧
        public const float SparkleSpin = 0.08f;         //rad/帧
        public const float SparkleBloom = 1.3f;
        public const float SpawnFlashRatio = 0.6f;
        public const float RingStartScale = 0.1f;
        public const int RingLife = 14;                 //帧
        public const int FlashLife = 12;                //帧
        public const float FlashBloom = 1.6f;
        public const float SparkSpread = 0.7f;          //rad
        public const float TileSparkSpread = 1.2f;      //rad
        public const float SparkMinSpeed = 3f;          //px/帧
        public const float SparkMaxSpeed = 9f;          //px/帧
        public const int SparkLife = 12;                //帧
        public const int MoteCount = 4;
        public const float MoteRadius = 8f;             //px
        public const float MoteJitter = 1.5f;           //px/帧
        public const float MoteMinScale = 0.2f;
        public const float MoteMaxScale = 0.34f;
        public const int MoteLife = 16;                 //帧
        public const string ImpactSound = "moonlighthit0";
        public const int ImpactMaxInstances = 4;
        public const int NebulaMainDust = 18;
        public const int NebulaTailDust = 10;
        public const float NebulaRadius = 1.8f;         //乘判定边长
        public const float NebulaCarry = 0.25f;
        public static readonly Color NebulaPink = new(236, 120, 255);
        public static readonly Color NebulaCrimson = new(200, 40, 120);
        public static readonly Color NebulaWhite = new(220, 236, 255);
        #endregion

        public static readonly Vector2 SparkSquash = new(0.3f, 1f); //火花宽长比

        /// <summary>彗星样式与物理参数</summary>
        public sealed class Look
        {
            public float Speed { get; init; }           //px/更新
            public int Hitbox { get; init; }            //px
            public Vector2 Pivot { get; init; }         //星核原点(px)
            public Color Glow { get; init; }
            public float GlowRadius { get; init; }      //px
            public float GlowIntensity { get; init; }
            public float Light { get; init; }
            public Vector2 TwinkleScale { get; init; }  //Star2(128px)
            public float TwinkleIntensity { get; init; }
            public Color Trail { get; init; }
            public float TrailScale { get; init; }      //外带半宽12px倍率
            public int TrailPoints { get; init; }       //点数(每更新1点)
            public int SparkleInterval { get; init; }   //更新
            public float SparkleMinScale { get; init; }
            public float SparkleMaxScale { get; init; }
            public float RingScale { get; init; }       //环贴图156px
            public float FlashScale { get; init; }
            public int SparkCount { get; init; }
            public float SparkScale { get; init; }
            public Color Spark { get; init; }
            public float ImpactPitchMin { get; init; }  //1为原调
            public float ImpactPitchMax { get; init; }
            public float ImpactVolume { get; init; }
        }

        protected abstract Look Style { get; }

        private int age;
        private bool hitTile;
        private Vector2 lastDir = Vector2.UnitY;
        private float turnSpeed;
        private PRT_TrailParticle trail;
        private PRT_TrailParticle coreTrail;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = Style.Hitbox;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.timeLeft = Life;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI() {
            age++;
            //ai[1]随生成包同步,各端同高度开撞墙
            if (!Projectile.tileCollide && Projectile.Center.Y >= Projectile.ai[1]) {
                Projectile.tileCollide = true;
            }
            Home();
            lastDir = Projectile.velocity.SafeNormalize(lastDir);
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.Opacity = MathHelper.Clamp(Math.Min(age / (float)FadeInUpdates, Projectile.timeLeft / (float)FadeOutUpdates), 0f, 1f);
            Lighting.AddLight(Projectile.Center, Style.Glow.ToVector3() * Style.Light * Projectile.Opacity);
            if (!Main.dedServ) {
                Visuals();
            }
        }

        private void Home() {
            NPC target = null;
            int index = (int)Projectile.ai[0];
            if (index >= 0 && index < Main.maxNPCs) {
                NPC npc = Main.npc[index];
                if (npc.CanBeChasedBy(Projectile) && Projectile.DistanceSQ(npc.Center) < LoseRange * LoseRange) {
                    target = npc;
                }
            }
            //仅主人端补找目标并同步
            if (target == null && Projectile.owner == Main.myPlayer && age % RetargetInterval == 0) {
                target = CEUtils.FindTarget_HomingProj(Projectile, Projectile.Center, HomingRange);
                float next = target?.whoAmI ?? -1;
                if (next != Projectile.ai[0]) {
                    Projectile.ai[0] = next;
                    Projectile.netUpdate = true;
                }
            }
            float heading = Projectile.velocity.ToRotation();
            float want = 0f;
            if (target != null) {
                float boost = MathHelper.Lerp(CloseTurnBoost, 1f, Utils.GetLerpValue(0f, CloseRange, Projectile.Distance(target.Center), true));
                float limit = Style.Speed / TurnRadius * boost;
                want = MathHelper.Clamp(MathHelper.WrapAngle(Projectile.AngleTo(target.Center) - heading) * TurnGain * boost, -limit, limit);
            }
            turnSpeed = MathHelper.Lerp(turnSpeed, want, TurnEase);
            Projectile.velocity = (heading + turnSpeed).ToRotationVector2() * Style.Speed;
        }

        private void Visuals() {
            if (age == 1) {
                //生成线入屏时可见
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Color.White, Style.FlashScale * SpawnFlashRatio).Configure(Style.Glow, FlashLife, 0f, FlashBloom);
            }
            //粒子池满或暂停时返回未激活实例,下帧重试
            if (trail == null || !trail.active) {
                trail = NewTrail(Style.Trail, Style.TrailScale);
            }
            if (coreTrail == null || !coreTrail.active) {
                coreTrail = NewTrail(CoreTrailColor, Style.TrailScale * CoreTrailWidth);
            }
            FeedTrail(trail, Style.Trail);
            FeedTrail(coreTrail, CoreTrailColor);
            if (age % Style.SparkleInterval == 0) {
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center + CEUtils.randomPointInCircle(SparkleRadius), Projectile.velocity * SparkleDrag, Color.White,
                    Main.rand.NextFloat(Style.SparkleMinScale, Style.SparkleMaxScale)).Configure(Style.Glow, SparkleLife, SparkleSpin, SparkleBloom);
            }
            if (age % StarSpeckInterval == 0) {
                Vector2 side = lastDir.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-1f, 1f) * Style.Hitbox * 1.5f;
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center + side, -Projectile.velocity * SparkleDrag, StarGold,
                    Main.rand.NextFloat(Style.SparkleMinScale, Style.SparkleMaxScale) * 0.8f).Configure(StarGold, SparkleLife + 8, SparkleSpin, SparkleBloom);
            }
        }

        private PRT_TrailParticle NewTrail(Color color, float scale) {
            PRT_TrailParticle t = PRTLoader.NewParticle<PRT_TrailParticle>(Projectile.Center, Vector2.Zero, color, scale);
            t.maxLength = Style.TrailPoints;
            t.ShouldKillWhenOffScreen = false;
            t.Configure(1f, true, PRTDrawModeEnum.AdditiveBlend);
            return t;
        }

        //存活时延后拖尾寿命;AI早于位移,加velocity对齐头位置
        private void FeedTrail(PRT_TrailParticle t, Color color) {
            t.Lifetime = t.Time + TrailFadeFrames;
            t.Position = Projectile.Center;
            t.Color = color * Projectile.Opacity;
            t.AddPoint(Projectile.Center + Projectile.velocity);
        }

        public override bool OnTileCollide(Vector2 oldVelocity) {
            hitTile = true;
            return true;
        }

        public override void OnKill(int timeLeft) {
            //寿终已淡出,仅拖尾自淡
            if (Main.dedServ || timeLeft <= 0) {
                return;
            }
            CEUtils.PlaySound(ImpactSound, Main.rand.NextFloat(Style.ImpactPitchMin, Style.ImpactPitchMax), Projectile.Center, ImpactMaxInstances, Style.ImpactVolume);
            NebulaBurst();
        }

        /// <summary>仿星云烈焰消散粒子(多颗减半)</summary>
        private void NebulaBurst() {
            Vector2 forward = (hitTile ? -lastDir : lastDir) * Style.Speed * (ExtraUpdates + 1) * NebulaCarry;
            float radius = Style.Hitbox * NebulaRadius;
            for (int i = 0; i < NebulaMainDust; i++) {
                Vector2 at = Projectile.Center + Vector2.UnitY.RotatedByRandom(MathHelper.Pi) * Main.rand.NextFloat() * radius;
                Color c = Main.rand.NextBool() ? NebulaPink : Style.Glow;
                Dust d = Dust.NewDustPerfect(at, DustID.RainbowMk2, Main.rand.NextVector2Circular(3f, 3f) + forward * Main.rand.NextFloat(), 0, c, Main.rand.NextFloat(1.1f, 1.6f));
                d.noGravity = true;
                Dust s = Dust.NewDustPerfect(at, DustID.RainbowMk2, Main.rand.NextVector2Circular(2f, 2f) + forward * Main.rand.NextFloat(), 0, NebulaCrimson, Main.rand.NextFloat(0.7f, 0.9f));
                s.noGravity = true;
                s.fadeIn = 1f;
            }
            for (int i = 0; i < NebulaTailDust; i++) {
                Vector2 at = Projectile.Center + Vector2.UnitX.RotatedByRandom(MathHelper.Pi).RotatedBy(lastDir.ToRotation()) * radius * 0.66f;
                Dust d = Dust.NewDustPerfect(at, DustID.RainbowMk2, forward * (0.6f + 0.6f * Main.rand.NextFloat()), 0, NebulaWhite, Main.rand.NextFloat(1.2f, 1.6f));
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float o = Projectile.Opacity;
            //光晕星芒在下,像素本体在上
            GodDraw.BeginAdditive();
            Texture2D glow = GodDraw.Glow;
            GodDraw.Centered(glow, Projectile.Center, GodDraw.Add(Style.Glow, Style.GlowIntensity * o), 0f, Style.GlowRadius * 2f * SpriteScale / glow.Width);
            float pulse = 1f + TwinklePulse * MathF.Sin(Main.GlobalTimeWrappedHourly * TwinkleRate + Projectile.identity);
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(Color.White, Style.TwinkleIntensity * o), Projectile.rotation, Style.TwinkleScale * (pulse * SpriteScale));
            GodDraw.End();
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Color.White * o, Projectile.rotation, Style.Pivot, SpriteScale, SpriteEffects.None);
            return false;
        }
    }
}
