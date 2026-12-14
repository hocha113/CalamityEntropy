using CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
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
    /// 月上梢头新月模式黏附追踪火焰:大团淡蓝色动态火焰带白色拖尾,追踪半径36格内目标
    /// 接触目标后黏附于模型边缘,造成75%面板伤害、10局部无敌帧与3秒深空冰蚀,黏附1秒后停止判伤并缩小消失
    /// 发射与命中黏附均使用双足翼龙怒气发射音效
    /// ai[0]=目标NPC序号(-1无),ai[1]=阶段(0飞行/1黏附),ai[2]=黏附帧数(主人端同步),latchOffset经SendExtraAI同步
    /// </summary>
    public class MoonriseStickyFlame : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Flames;

        public const float DamageMult = 0.75f;
        public const float LaunchSpeed = 16f;
        public const float HomingSpeed = 19f;
        public const float HomingLerp = 0.11f;
        public const float HomingRange = 36f * 16f;     //36格(576px)
        public const int HomingDelay = 6;
        public const int HitCooldown = 10;              //10点局部无敌帧
        public const int IgnoredDefense = 35;
        public const int DebuffFrames = 3 * 60;         //3秒深空冰蚀
        public const int FlightLife = 150;
        public const int LatchDamageFrames = 60;        //黏附1秒内造成伤害
        public const int ShrinkFrames = 16;             //停止判伤后缩小消失
        public const int Size = 38;
        private const int SheetFrames = 7;
        private const int TrailLength = 18;

        private static readonly Color DeepIce = new(38, 86, 178);
        private static readonly Color PaleBlue = new(136, 214, 255);
        private static readonly Color BrightIce = new(202, 240, 255);
        private static readonly Color WhiteCore = new(246, 252, 255);
        private static readonly Vector2[] trailPts = new Vector2[TrailLength + 1];

        private Vector2 latchOffset;
        private bool latchSfxPlayed;

        private int TargetIndex {
            get => (int)Projectile.ai[0];
            set => Projectile.ai[0] = value;
        }
        private bool Latched => Projectile.ai[1] >= 1f;
        private ref float LatchAge => ref Projectile.ai[2];

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = SheetFrames;
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = Size;
            Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = FlightLife;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.ArmorPenetration = IgnoredDefense;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            float age = Projectile.localAI[0];
            if (age == 1f && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.DD2_BetsysWrathShot with { Volume = 0.58f, Pitch = 0.14f, PitchVariance = 0.12f, MaxInstances = 4 }, Projectile.Center);
            }
            if (Latched) {
                if (!latchSfxPlayed) {
                    latchSfxPlayed = true;
                    if (!Main.dedServ) {
                        SoundEngine.PlaySound(SoundID.DD2_BetsysWrathShot with { Volume = 0.48f, Pitch = 0.34f, PitchVariance = 0.12f, MaxInstances = 5 }, Projectile.Center);
                    }
                }
                Projectile.tileCollide = false;
                Projectile.velocity = Vector2.Zero;
                NPC host = ValidTarget(TargetIndex);
                if (host != null) {
                    Projectile.Center = host.Center + latchOffset;
                }
                else if (LatchAge < LatchDamageFrames) {
                    //目标死亡后立刻进入缩小消散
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
                    if (Projectile.owner == Main.myPlayer && (ValidTarget(TargetIndex) == null || (int)age % 8 == 0)) {
                        Retarget();
                    }
                    NPC target = ValidTarget(TargetIndex);
                    if (target != null && Projectile.Distance(target.Center) <= HomingRange) {
                        Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * HomingSpeed;
                        Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, HomingLerp);
                    }
                }
                Projectile.rotation = Projectile.velocity.ToRotation();
            }

            float shrink = CurrentShrink();
            Lighting.AddLight(Projectile.Center, PaleBlue.ToVector3() * (0.85f * shrink));
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Vector2 vel = Latched ? Main.rand.NextVector2Circular(1.6f, 1.6f) - Vector2.UnitY * 0.8f : -Projectile.velocity * 0.12f + Main.rand.NextVector2Circular(1f, 1f);
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(18f, 18f) * shrink, Main.rand.NextBool(3) ? DustID.WhiteTorch : DustID.IceTorch, vel, 0, default, Main.rand.NextFloat(1.05f, 1.6f) * shrink);
                d.noGravity = true;
            }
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

        public override bool OnTileCollide(Vector2 oldVelocity) {
            //撞墙直接进入缩小消散
            if (!Latched) {
                Projectile.velocity = Vector2.Zero;
                Projectile.ai[1] = 1f;
                LatchAge = LatchDamageFrames;
                TargetIndex = -1;
                Projectile.netUpdate = true;
            }
            return false;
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
            Vector2 half = Projectile.Size * 0.5f;
            float trailFade = Latched ? MathHelper.Clamp(1f - LatchAge / 10f, 0f, 1f) : shrink;

            //纯白核心配淡蓝柔边拖尾
            if (trailFade > 0.02f) {
                int n = 0;
                trailPts[n++] = Projectile.Center;
                for (int i = 0; i < Projectile.oldPos.Length && n < trailPts.Length; i++) {
                    if (Projectile.oldPos[i] == Vector2.Zero || (i > 0 && Projectile.oldPos[i] == Projectile.oldPos[i - 1])) {
                        break;
                    }
                    trailPts[n++] = Projectile.oldPos[i] + half;
                }
                if (n >= 3) {
                    ArraySegment<Vector2> seg = new(trailPts, 0, n);
                    GodDraw.BeginAdditive();
                    GodDraw.Strip(GodDraw.SoftLine, seg, t => 20f * trailFade * (1f - t),
                        t => GodDraw.Add(Color.Lerp(PaleBlue, DeepIce, t), 0.38f * trailFade * (1f - t)));
                    GodDraw.Strip(GodDraw.SoftLine, seg, t => 10f * trailFade * (1f - t),
                        t => GodDraw.Add(Color.White, 0.86f * trailFade * (1f - t)));
                    GodDraw.End();
                }
            }

            //大团淡蓝色动态火焰本体:先在AlphaBlend下用深冰压底+多层跳动淡蓝火舌保留层次,再克制叠加冰白芯光防漂白
            Texture2D flameTex = TextureAssets.Projectile[Type].Value;
            int frameIdx = 1 + (int)(time * 13f + Projectile.whoAmI * 2) % 4;
            Rectangle frameA = flameTex.Frame(1, SheetFrames, 0, frameIdx);
            Rectangle frameB = flameTex.Frame(1, SheetFrames, 0, 1 + (frameIdx + 1) % 4);
            Rectangle frameC = flameTex.Frame(1, SheetFrames, 0, 1 + (frameIdx + 2) % 4);
            Vector2 flameOrigin = frameA.Size() * 0.5f;
            float pulse = (0.92f + 0.12f * MathF.Sin(time * 15f + Projectile.whoAmI)) * shrink;
            float wobble = MathF.Sin(time * 10f + Projectile.whoAmI * 1.3f) * 3.2f * shrink;
            Vector2 center = Projectile.Center;
            Vector2 screenCenter = center - Main.screenPosition;

            //深蓝暗底托出清晰轮廓
            Main.spriteBatch.Draw(GodDraw.Glow, screenCenter, null, DeepIce * (0.5f * shrink), 0f, GodDraw.Glow.Size() * 0.5f, 0.36f * pulse, SpriteEffects.None, 0f);

            //AlphaBlend动态淡蓝火舌簇(不触发加色过曝,淡蓝纹理与跳动火舌清晰可见)
            Color deepTongue = new Color(72, 160, 238, 190) * shrink;
            Color paleTongue = new Color(138, 218, 255, 185) * shrink;
            Color brightTongue = new Color(200, 240, 255, 155) * shrink;
            for (int i = 0; i < 3; i++) {
                float a = time * 4.2f + MathHelper.TwoPi * i / 3f + Projectile.whoAmI;
                Vector2 off = a.ToRotationVector2() * (6.5f * shrink) + new Vector2(0f, -wobble * 0.35f);
                Main.spriteBatch.Draw(flameTex, screenCenter + off, frameA, deepTongue, a * 0.55f, flameOrigin, 0.84f * pulse, SpriteEffects.None, 0f);
            }
            Main.spriteBatch.Draw(flameTex, screenCenter + new Vector2(0f, -1.5f * shrink), frameB, paleTongue, -time * 4.8f + Projectile.whoAmI, flameOrigin, 0.72f * pulse, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(flameTex, screenCenter + new Vector2(wobble * 0.3f, -2.5f * shrink), frameC, brightTongue, time * 5.6f, flameOrigin, 0.52f * pulse, SpriteEffects.None, 0f);

            //克制加色层(总叠加峰值<=1.0,仅提亮外缘氛围光与火芯冰白高光)
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(PaleBlue, 0.28f * shrink), 0f, 0.44f * pulse);
            Main.spriteBatch.Draw(flameTex, screenCenter, frameB, GodDraw.Add(BrightIce, 0.3f * shrink), time * 6.2f + Projectile.whoAmI, flameOrigin, 0.4f * pulse, SpriteEffects.None, 0f);
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(WhiteCore, 0.42f * shrink), 0f, 0.14f * pulse);
            GodDraw.End();
            return false;
        }
    }
}
