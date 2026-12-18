using CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.Moonrise
{
    /// <summary>
    /// 月上梢头新月模式黏附蓝星:穿墙追踪36格内目标,视觉为放大版暗夜繁星青蓝彗星
    /// 接触目标后黏附于模型边缘并造成75%面板伤害、10局部无敌帧与3秒深空冰蚀,1秒后缩小消散
    /// ai[0]=目标NPC序号(-1无),ai[1]=阶段(0飞行/1黏附),ai[2]=黏附帧数,latchOffset经SendExtraAI同步
    /// </summary>
    public class MoonriseStickyFlame : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/BossLoot/StarryNight/StarryNightCometLarge";

        public const float DamageMult = 0.75f;
        public const float LaunchSpeed = 16f;
        public const float HomingSpeed = 19f;
        public const float HomingLerp = 0.11f;
        public const float HomingRange = 36f * 16f; //36格(576px)
        public const int HomingDelay = 6;
        public const int HitCooldown = 10; //局部无敌帧
        public const int IgnoredDefense = 35;
        public const int DebuffFrames = 3 * 60; //3秒深空冰蚀
        public const int FlightLife = 150;
        public const int LatchDamageFrames = 60; //黏附判伤帧数
        public const int ShrinkFrames = 16; //停止判伤后缩小消失
        public const int Size = 42;
        private const float SpriteScale = 1.85f; //大于暗夜繁星青蓝大彗星(1.25f)
        private const float GlowRadius = 46f;
        private const float TrailScale = 3.35f;
        private const float CoreTrailWidth = 0.4f;
        private const int TrailPoints = 26;
        private const int TrailFadeFrames = 12;
        private const int SparkleInterval = 2; //帧
        private const int StarSpeckInterval = 4; //帧
        private static readonly Vector2 Pivot = new(50f, 9f); //60x18星核中心
        private static readonly Vector2 TwinkleScale = new(0.68f, 0.42f);

        private static readonly Color GlowColor = new(120, 196, 255);
        private static readonly Color TrailColor = new(100, 200, 255);
        private static readonly Color CoreTrailColor = new(255, 250, 240);
        private static readonly Color StarGold = new(255, 226, 110);
        private static readonly Color NebulaSoftWhite = new(235, 242, 255);
        private static readonly Color NebulaWhite = new(220, 236, 255);

        private Vector2 latchOffset;
        private bool latchSfxPlayed;
        private Vector2 lastDir = Vector2.UnitX;
        private PRT_TrailParticle trail;
        private PRT_TrailParticle coreTrail;

        private int TargetIndex {
            get => (int)Projectile.ai[0];
            set => Projectile.ai[0] = value;
        }
        private bool Latched => Projectile.ai[1] >= 1f;
        private ref float LatchAge => ref Projectile.ai[2];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 520;
        }

        public override void SetDefaults() {
            Projectile.width = Size;
            Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = FlightLife;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.ArmorPenetration = IgnoredDefense;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            int age = (int)Projectile.localAI[0];
            if (age == 1 && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.DD2_BetsysWrathShot with { Volume = 0.58f, Pitch = 0.14f, PitchVariance = 0.12f, MaxInstances = 4 }, Projectile.Center);
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Color.White, 0.85f).Configure(GlowColor, 12, 0f, 1.6f);
            }
            if (Latched) {
                if (!latchSfxPlayed) {
                    latchSfxPlayed = true;
                    if (!Main.dedServ) {
                        SoundEngine.PlaySound(SoundID.DD2_BetsysWrathShot with { Volume = 0.48f, Pitch = 0.34f, PitchVariance = 0.12f, MaxInstances = 5 }, Projectile.Center);
                        PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Color.White, 1.05f).Configure(GlowColor, 14, 0.12f, 1.8f);
                    }
                }
                Projectile.velocity = Vector2.Zero;
                Projectile.rotation += 0.16f;
                NPC host = ValidTarget(TargetIndex);
                if (host != null) {
                    Projectile.Center = host.Center + latchOffset;
                }
                else if (LatchAge < LatchDamageFrames) {
                    LatchAge = LatchDamageFrames;
                }
                LatchAge++;
                Projectile.timeLeft = Math.Max(2, LatchDamageFrames + ShrinkFrames - (int)LatchAge + 2);
                if (LatchAge >= LatchDamageFrames + ShrinkFrames) {
                    Projectile.Kill();
                    return;
                }
            }
            else {
                if (age >= HomingDelay) {
                    if (Projectile.owner == Main.myPlayer && (ValidTarget(TargetIndex) == null || age % 8 == 0)) {
                        Retarget();
                    }
                    NPC target = ValidTarget(TargetIndex);
                    if (target != null && Projectile.Distance(target.Center) <= HomingRange) {
                        Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * HomingSpeed;
                        Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, HomingLerp);
                    }
                }
                if (Projectile.velocity.LengthSquared() > 0.01f) {
                    lastDir = Projectile.velocity.SafeNormalize(lastDir);
                    Projectile.rotation = lastDir.ToRotation();
                }
            }

            float shrink = CurrentShrink();
            Lighting.AddLight(Projectile.Center, GlowColor.ToVector3() * (1.05f * shrink));
            if (!Main.dedServ) {
                UpdateVisuals(age, shrink);
            }
        }

        private void UpdateVisuals(int age, float shrink) {
            if (!Latched) {
                if (trail == null || !trail.active) {
                    trail = NewTrail(TrailColor, TrailScale);
                }
                if (coreTrail == null || !coreTrail.active) {
                    coreTrail = NewTrail(CoreTrailColor, TrailScale * CoreTrailWidth);
                }
                FeedTrail(trail, TrailColor, shrink);
                FeedTrail(coreTrail, CoreTrailColor, shrink);
            }
            if (age % SparkleInterval == 0) {
                Vector2 offset = CEUtils.randomPointInCircle(Latched ? 18f * shrink : 9f);
                Vector2 vel = Latched ? Main.rand.NextVector2Circular(1.8f, 1.8f) : Projectile.velocity * 0.06f;
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center + offset, vel, Color.White,
                    Main.rand.NextFloat(0.28f, 0.44f) * shrink).Configure(GlowColor, 16, 0.08f, 1.35f);
            }
            if (!Latched && age % StarSpeckInterval == 0) {
                Vector2 side = lastDir.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-1f, 1f) * (Size * 0.9f);
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center + side, -Projectile.velocity * 0.06f, StarGold,
                    Main.rand.NextFloat(0.22f, 0.34f) * shrink).Configure(StarGold, 24, 0.08f, 1.3f);
            }
        }

        private PRT_TrailParticle NewTrail(Color color, float scale) {
            PRT_TrailParticle t = PRTLoader.NewParticle<PRT_TrailParticle>(Projectile.Center, Vector2.Zero, color, scale);
            if (t == null) {
                return null;
            }
            t.maxLength = TrailPoints;
            t.ShouldKillWhenOffScreen = false;
            t.Configure(1f, true, PRTDrawModeEnum.AdditiveBlend);
            return t;
        }

        private void FeedTrail(PRT_TrailParticle t, Color color, float opacity) {
            if (t == null || !t.active) {
                return;
            }
            t.Lifetime = t.Time + TrailFadeFrames;
            t.Position = Projectile.Center;
            t.Color = color * opacity;
            t.AddPoint(Projectile.Center + Projectile.velocity);
        }

        private float CurrentShrink() {
            if (!Latched) {
                return Utils.GetLerpValue(0f, 14f, Projectile.timeLeft, true);
            }
            if (LatchAge < LatchDamageFrames) {
                return 1f;
            }
            return MathHelper.Clamp(1f - (LatchAge - LatchDamageFrames) / ShrinkFrames, 0f, 1f);
        }

        private NPC ValidTarget(int idx) {
            if (idx < 0 || idx >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[idx];
            return npc.active && npc.CanBeChasedBy(Projectile) ? npc : null;
        }

        private void Retarget() {
            NPC found = CEUtils.FindTarget_HomingProj(Projectile, Projectile.Center, HomingRange);
            int idx = found?.whoAmI ?? -1;
            if (idx != TargetIndex) {
                TargetIndex = idx;
                Projectile.netUpdate = true;
            }
        }

        public override bool? CanDamage() {
            if (Latched && LatchAge >= LatchDamageFrames) {
                return false;
            }
            return null;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<DeepSpaceFrostbite>(), DebuffFrames);
            if (!Latched && Projectile.owner == Main.myPlayer) {
                TargetIndex = target.whoAmI;
                Vector2 edge = ClampToHitboxEdge(Projectile.Center, target.Hitbox);
                latchOffset = edge - target.Center;
                Projectile.Center = edge;
                Projectile.velocity = Vector2.Zero;
                Projectile.ai[1] = 1f;
                LatchAge = 0f;
                Projectile.netUpdate = true;
            }
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ || (!Latched && timeLeft <= 0)) {
                return;
            }
            //暗夜繁星同款星云星尘消散
            for (int i = 0; i < 12; i++) {
                Vector2 at = Projectile.Center + Main.rand.NextVector2Circular(18f, 18f);
                Color c = Main.rand.NextBool(3) ? Color.White : GlowColor;
                Dust d = Dust.NewDustPerfect(at, DustID.RainbowMk2, Main.rand.NextVector2Circular(4f, 4f), 0, c, Main.rand.NextFloat(1.1f, 1.6f));
                d.noGravity = true;
                Dust s = Dust.NewDustPerfect(at, DustID.RainbowMk2, Main.rand.NextVector2Circular(2.5f, 2.5f), 0, NebulaSoftWhite, Main.rand.NextFloat(0.75f, 1f));
                s.noGravity = true;
                s.fadeIn = 1f;
            }
            for (int i = 0; i < 6; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(12f, 12f), DustID.RainbowMk2,
                    Main.rand.NextVector2Circular(5f, 5f), 0, NebulaWhite, Main.rand.NextFloat(1.2f, 1.6f));
                d.noGravity = true;
            }
        }

        /// <summary>将落点夹紧到目标判定框外轮廓边缘</summary>
        private static Vector2 ClampToHitboxEdge(Vector2 point, Rectangle box) {
            Vector2 clamped = Vector2.Clamp(point, box.TopLeft(), box.BottomRight());
            if (point.X > box.Left && point.X < box.Right && point.Y > box.Top && point.Y < box.Bottom) {
                float dLeft = point.X - box.Left;
                float dRight = box.Right - point.X;
                float dTop = point.Y - box.Top;
                float dBottom = box.Bottom - point.Y;
                float min = MathF.Min(MathF.Min(dLeft, dRight), MathF.Min(dTop, dBottom));
                if (min == dLeft) clamped.X = box.Left;
                else if (min == dRight) clamped.X = box.Right;
                else if (min == dTop) clamped.Y = box.Top;
                else clamped.Y = box.Bottom;
            }
            return clamped;
        }

        public override void SendExtraAI(BinaryWriter writer) {
            writer.WriteVector2(latchOffset);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            latchOffset = reader.ReadVector2();
        }

        public override bool PreDraw(ref Color lightColor) {
            float shrink = CurrentShrink();
            if (shrink <= 0.01f) {
                return false;
            }
            float time = Main.GlobalTimeWrappedHourly;
            float pulse = 1f + 0.16f * MathF.Sin(time * 9.5f + Projectile.identity);
            float scale = SpriteScale * shrink;

            //光晕与脉动星芒在下,放大版青蓝像素星体在上
            GodDraw.BeginAdditive();
            Texture2D glow = GodDraw.Glow;
            GodDraw.Centered(glow, Projectile.Center, GodDraw.Add(GlowColor, 0.56f * shrink), 0f, GlowRadius * 2f * shrink / glow.Width);
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(Color.White, 0.92f * shrink), Projectile.rotation, TwinkleScale * (pulse * scale));
            if (Latched) {
                GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(GlowColor, 0.72f * shrink), -Projectile.rotation * 0.75f + MathHelper.PiOver4,
                    new Vector2(0.54f, 0.54f) * (pulse * scale));
                GodDraw.Centered(GodDraw.StarSolid, Projectile.Center, GodDraw.Add(CoreTrailColor, 0.95f * shrink), Projectile.rotation * 0.5f, 0.36f * pulse * shrink);
                GodDraw.End();
                return false;
            }
            GodDraw.End();

            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Color.White * shrink, Projectile.rotation, Pivot, scale, SpriteEffects.None);
            return false;
        }
    }
}
