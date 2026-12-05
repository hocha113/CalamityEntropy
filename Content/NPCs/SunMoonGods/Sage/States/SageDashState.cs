using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>
    /// 先知 1 号冲刺:三次锁向、反向弹开后突进,第三次是重击并沿途向两侧撒侧弹,收尾闪到玩家周围
    /// 按策划去掉预警线,也不先与玩家对齐:从当前位置朝玩家的提前点锁向;读招信号是起冲前 12 帧星光向嘴前收拢,和锁向那一帧的反向弹开
    /// 推进窗由 Timer 推出,不另存;接触伤害整招都开,与先知一致
    /// </summary>
    [VaultState((int)SageStateIndex.Dash, typeof(SageStateContext))]
    public class SageDashState : SageKitState
    {
        private static readonly int[] Beats = { ProphetDirector.DashBeatA, ProphetDirector.DashBeatB, ProphetDirector.DashBeatC };

        public override SageStateIndex StateIndex => SageStateIndex.Dash;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.Dash);
        protected override int TailFrom(SageStateContext ctx) => ProphetDirector.DashExitBeat;
        protected override bool Contact => true;

        /// <summary>本帧所在的推进窗:返回已推进的帧数,不在窗里返回 -1;heavy 为第三冲</summary>
        private int ThrustElapsed(out bool heavy) {
            heavy = false;
            for (int k = 0; k < Beats.Length; k++) {
                bool isHeavy = Beats[k] == ProphetDirector.DashBeatC;
                int length = (int)(isHeavy ? ProphetDirector.DashThrustFramesHeavy : ProphetDirector.DashThrustFramesNormal);
                int elapsed = Timer - (Duration - Beats[k]);
                if (elapsed >= 0 && elapsed < length) {
                    heavy = isHeavy;
                    return elapsed;
                }
            }
            return -1;
        }

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = Difficult(ctx);
            int phase = ctx.Phase;
            int cd = Cd;

            foreach (int beat in Beats) {
                GatherBefore(ctx, beat);
                if (OnCd(beat)) {
                    Lock(ctx, beat == ProphetDirector.DashBeatC, difficult, phase);
                }
            }

            int elapsed = ThrustElapsed(out bool heavy);
            if (elapsed >= 0) {
                Vector2 dir = ctx.LockedAngle.ToRotationVector2();
                npc.velocity += dir * difficult * (heavy ? ProphetDirector.DashThrustHeavyMult : ProphetDirector.DashThrust)
                    * (phase == 1 ? 1f : ProphetDirector.DashThrustPhase2Mult);
                npc.velocity *= ProphetDirector.DashDrag;
                FaceTo(ctx, ctx.LockedAngle);
                ctx.WingSpread = -0.8f;
                ctx.BodyGlow = 0.35f;
                ctx.Owner.KeepDashTrail();
                int remaining = (int)ProphetDirector.DashThrustFramesHeavy - elapsed;
                if (heavy && remaining < ProphetDirector.DashSideBulletWindow) {
                    int period = Math.Max(1, (int)((phase == 1 ? ProphetDirector.DashSideBulletPeriodP1 : ProphetDirector.DashSideBulletPeriodP2) / difficult));
                    if (cd % period == 0) {
                        CEUtils.PlaySound("crystalsound" + Main.rand.Next(1, 3), Main.rand.NextFloat(0.7f, 1.3f), npc.Center);
                        float side = ProphetDirector.DashSideBulletSpeedFactor * difficult;
                        float maxSpeed = ProphetDirector.DashSideBulletMaxSpeed * difficult;
                        Fire<SageRuneBullet>(ctx, npc.Center, npc.velocity.RotatedBy(MathHelper.PiOver2) * side, maxSpeed);
                        Fire<SageRuneBullet>(ctx, npc.Center, npc.velocity.RotatedBy(-MathHelper.PiOver2) * side, maxSpeed);
                    }
                }
            }
            else {
                npc.velocity *= ProphetDirector.DashBrakeDrag;
            }

            if (OnCd(ProphetDirector.DashExitBeat)) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2() * ProphetDirector.DashExitRadius);
            }
        }

        /// <summary>锁向那一拍:朝玩家提前点定航向,反向弹开;二阶段起手再打一把加速的扇形洪流</summary>
        private static void Lock(SageStateContext ctx, bool heavy, float difficult, int phase) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            //各端都算,权威端的值随包覆盖,客户端最多偏一帧
            ctx.LockedAngle = (PredictTarget(ctx, ProphetDirector.DashLeadFrames) - npc.Center).ToRotation();
            MarkNetUpdate(ctx);
            npc.velocity += ctx.LockedAngle.ToRotationVector2() * -(heavy ? ProphetDirector.DashBackstepHeavy : ProphetDirector.DashBackstepNormal);
            ctx.CrestPulse = heavy ? 1f : 0.6f;
            ctx.Owner.KeepDashTrail();
            SageVfx.Cue("RuneDash", npc.Center, heavy ? 0.85f : 1f, 0.9f, 3);
            if (phase <= 1) {
                return;
            }
            CrystalCue(npc);
            Vector2 aim = (target.Center - npc.Center).normalize();
            int layers = heavy ? ProphetDirector.DashVolleyLayersHeavy : ProphetDirector.DashVolleyLayersNormal;
            float speed = difficult * ProphetDirector.DashVolleySpeedMult;
            float maxSpeed = ProphetDirector.VolleyTorrentMaxSpeed * difficult;
            for (int i = 0; i <= layers; i++) {
                if (i == 0) {
                    Fire<SageRuneTorrent>(ctx, npc.Center, aim * speed, maxSpeed, ProphetDirector.VolleyTorrentAi1);
                    continue;
                }
                Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(i * ProphetDirector.DashVolleySpread) * speed, maxSpeed, ProphetDirector.VolleyTorrentAi1);
                Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(-i * ProphetDirector.DashVolleySpread) * speed, maxSpeed, ProphetDirector.VolleyTorrentAi1);
            }
        }
    }
}
