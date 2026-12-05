using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 彩虹射线:先亮彩虹预警线,到点变成 6 格粗、边缘波动的彩虹射线;由 VSlimeRenderer 用 VSlimeRainbowBeam 着色器画
    /// 两种用法:
    /// ai[2] 为本体下标时从本体中心向外射,角度从 ai[0] 起按匀加速扫过 ai[1](带符号,0 为不转),一阶段扫 270 度、二阶段每段 75 度
    /// ai[2] 为 -1 时是一条钉在原地、两头都伸出去的直线,彩虹激光 2.0 用
    /// velocity 不用于移动:X 是 预警帧数 + 1000 × 熄灭帧数,Y 是射线持续帧数,出生时一并过线;伤害 164 / 328 / 492
    /// </summary>
    public class VSlimeRainbowBeam : VSlimeBatchedProjectile
    {
        /// <summary>视觉半宽比 6 格粗的设计略宽,外沿是柔和的光</summary>
        private const float DrawHalfWidth = 62f;
        private const float WarnHalfWidth = 5f;
        /// <summary>从本体中心往外这么远才开始有判定,射线从史莱姆体内穿出来</summary>
        private const float RootSkip = 40f;

        public override string Texture => CEUtils.WhiteTexPath;

        private int Warn => (int)Projectile.velocity.X % 1000;
        private int Fade => Math.Max(1, (int)Projectile.velocity.X / 1000);
        private int Active => (int)Projectile.velocity.Y;
        private bool Anchored => Projectile.ai[2] >= 0f;
        private float Age => Projectile.localAI[0];
        private bool Live => Age >= Warn && Age < Warn + Active;
        internal override float CullMargin => 6000f;

        /// <summary>编码 velocity:预警、熄灭、持续三段帧数</summary>
        public static Vector2 Timing(int warn, int active, int fade) => new Vector2(warn + 1000 * fade, active);

        public override void SetExtraDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Warn + Active + Fade;
                Projectile.rotation = Projectile.ai[0];
            }
            Projectile.localAI[0]++;
            if (Anchored) {
                var boss = OwnerBoss(Projectile.ai[2]);
                if (boss == null) {
                    Projectile.Kill();
                    return;
                }
                Projectile.Center = boss.NPC.Center;
            }
            Projectile.rotation = AngleAt(Age - Warn);
            if (Age == Warn && !Main.dedServ) {
                VSlimeVfx.Cue("void_laser", Projectile.Center, 1.15f, 0.55f, 3);
                SoundEngine.PlaySound(SoundID.Item72 with { Volume = 0.5f, Pitch = 0.4f, MaxInstances = 4 }, Projectile.Center);
            }
            if (Live && !Main.dedServ) {
                (Vector2 a, Vector2 b) = Ends();
                DelegateMethods.v3_1 = new Vector3(0.6f, 0.5f, 0.9f);
                Utils.PlotTileLine(a, b, 26f, DelegateMethods.CastLightOpen);
            }
        }

        /// <summary>
        /// 匀加速扫掠:角速度从 LaserSpinStart 线性加到 LaserSpinEnd,扫完正好走完 ai[1];不转时恒为 ai[0]
        /// 只依赖出生参数与存活帧,各端一致
        /// </summary>
        private float AngleAt(float t) {
            float sweep = Projectile.ai[1];
            if (sweep == 0f || Active <= 0) {
                return Projectile.ai[0];
            }
            float T = Active;
            float tt = MathHelper.Clamp(t, 0f, T);
            float w0 = VSlimeDirector.LaserSpinStart;
            float w1 = VSlimeDirector.LaserSpinEnd;
            float s = w0 * tt + 0.5f * (w1 - w0) * tt * tt / T;
            float total = 0.5f * (w0 + w1) * T;
            return Projectile.ai[0] + sweep * (s / total);
        }

        private (Vector2, Vector2) Ends() {
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            if (Anchored) {
                return (Projectile.Center + dir * RootSkip, Projectile.Center + dir * VSlimeDirector.LaserLength);
            }
            return (Projectile.Center - dir * VSlimeDirector.LaserLength, Projectile.Center + dir * VSlimeDirector.LaserLength);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!Live || Age < Warn + 3) {
                return false;
            }
            (Vector2 a, Vector2 b) = Ends();
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, VSlimeDirector.LaserHitHalfWidth * 2f, ref point);
        }

        internal override bool GetLine(out VSlimeLine line) {
            (Vector2 a, Vector2 b) = Ends();
            if (Anchored) {
                a = Projectile.Center;
            }
            if (Age < Warn) {
                float p = Age / Math.Max(1, Warn);
                float flicker = p > 0.75f ? 0.7f + 0.3f * MathF.Sin(Age * 1.7f) : 1f;
                line = new VSlimeLine {
                    Start = a,
                    End = b,
                    HalfWidth = WarnHalfWidth + 3f * p,
                    Intensity = GodDraw.Span(Age, 0f, 6f) * (0.55f + 0.45f * p) * flicker,
                    Hue = Projectile.ai[0] * 0.16f,
                };
                return true;
            }
            //点亮 6 帧涨满,熄灭段收细收暗
            float ignite = GodDraw.Span(Age, Warn, Warn + 6) * GodDraw.Span(Projectile.timeLeft, 0f, Fade);
            line = new VSlimeLine {
                Start = a,
                End = b,
                HalfWidth = DrawHalfWidth * (0.55f + 0.45f * ignite),
                Intensity = ignite,
                Hue = Projectile.ai[0] * 0.16f,
                Wobble = 1f,
                Beam = true,
            };
            return ignite > 0.01f;
        }
    }
}
