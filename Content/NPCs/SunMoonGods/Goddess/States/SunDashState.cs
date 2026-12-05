using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 猛冲,对应原版 case 8 / 9,去掉了预警线和飞到玩家侧面对准的过程:
    /// 0-40 原地蓄势,金色残影绕身旋转、本体化进残影里,6-40 无敌,20 帧冲刺音效;40 帧锁定航向直接起冲
    /// 航向以水平为基准朝玩家一侧,按玩家位置偏转,偏离水平不超过 24°(ftw 60°);40-90 速度以 0.05 逼近 50
    /// 公平阀:蓄势 40 帧本身就是读招信号(残影收拢 + 音效),锁向后不再追瞄
    /// </summary>
    [VaultState((int)SunStateIndex.Dash, typeof(SunStateContext))]
    public class SunDashState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Dash;

        public override Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.DashAnchor.X, SunDirector.DashAnchor.Y);

        /// <summary>从本体当前所在的一侧起手,不越过玩家头顶去换边</summary>
        public override void OnPicked(SunStateContext ctx) {
            ctx.SideDir = ctx.Npc.Center.X >= ctx.Target.Center.X ? 1 : -1;
        }

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int windup = SunDirector.DashWindup;
            int flyEnd = windup + SunDirector.DashFlyFrames;
            Direct(ctx);

            //原版绘制:num7 残影展开度,num9 本体化进残影的程度
            float spin = Utils.GetLerpValue(0f, 30f, Timer, true) * Utils.GetLerpValue(90f, 30f, Timer, true);
            float dissolve = Utils.GetLerpValue(0f, 15f, Timer, true) * Utils.GetLerpValue(45f, 30f, Timer, true);
            ctx.DashSpin = spin;
            ctx.DashSpinClock = Timer;
            ctx.AlphaDeclared = Math.Max(0.3f, 1f - dissolve);

            if (Timer < windup) {
                npc.velocity *= 0.9f;
                ctx.Invulnerable = Timer >= SunDirector.DashInvulnStart;
                float p = Timer / (float)windup;
                ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.5f + 0.5f * p);
                ctx.WingPose = 0.6f * p;
                ctx.ArmLeft = 1;
                ctx.ArmRight = 1;
                ctx.BodyGlow = 0.4f * p;
                if (Timer % 2 == 0) {
                    SunVfx.Converge(npc.Center, 90f, 220f);
                }
            }
            else if (Timer < flyEnd) {
                Vector2 dir = ctx.LockedAngle.ToRotationVector2();
                npc.velocity = Vector2.Lerp(npc.velocity, dir * SunDirector.DashSpeed, SunDirector.DashLerp);
                ctx.DashTrail = Utils.GetLerpValue(windup - 10f, windup + 30f, Timer, true);
                ctx.TiltOverride = 0.3f * Math.Sign(dir.X);
                ctx.WingPose = 0.45f;
                ctx.HaloGlow = 1f;
                ctx.ArmLeft = dir.X >= 0f ? 5 : 6;
                ctx.ArmRight = dir.X >= 0f ? 6 : 5;
                SunVfx.Embers(npc.Center - dir * 30f, 2, 1f, 4f);
            }
            else {
                npc.velocity *= 0.92f;
            }

            if (At(SunDirector.DashSoundFrame)) {
                SunVfx.Sound(SoundID.Item160, npc.Center);
            }
            if (At(windup)) {
                //锁向各端都按同一式子算,权威端的值随包覆盖
                ctx.LockedAngle = DashAngle(ctx);
                npc.velocity *= 0.3f;
                ctx.HaloPulse = 1f;
                SunVfx.Burst(npc.Center, 1.6f);
                SunVfx.Shake(npc.Center, 5f, 2000f);
                SunVfx.Sound(SoundID.DD2_PhantomPhoenixShot with { Volume = 0.9f, Pitch = -0.3f }, npc.Center);
                MarkNetUpdate(ctx);
            }
            if (At(flyEnd)) {
                npc.velocity *= SunDirector.DashEndKeep;
            }
            return Timer >= flyEnd + SunDirector.DashTail(ctx.Phase) ? EndAttack(ctx) : null;
        }

        /// <summary>朝玩家一侧的水平方向,按玩家相对高度偏转,钳在 ±DashMaxTilt 内</summary>
        private static float DashAngle(SunStateContext ctx) {
            Vector2 diff = ctx.Target.Center - ctx.Npc.Center;
            int side = Math.Abs(diff.X) < 1f ? -ctx.SideDir : Math.Sign(diff.X);
            float tilt = MathF.Atan2(diff.Y, Math.Max(1f, Math.Abs(diff.X)));
            tilt = MathHelper.Clamp(tilt, -SunDirector.DashMaxTilt, SunDirector.DashMaxTilt);
            return side > 0 ? tilt : MathHelper.Pi - tilt;
        }
    }
}
