using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>三连冲刺(推力×1.2,起冲前12帧星光收拢作起手提示并散射洪流,第三次重击沿途撒侧弹)</summary>
    [VaultState((int)SageStateIndex.Dash, typeof(SageStateContext))]
    public class SageDashState : SageKitState
    {
        private static readonly int[] Beats = { ProphetDirector.DashBeatA, ProphetDirector.DashBeatB, ProphetDirector.DashBeatC };

        public override SageStateIndex StateIndex => SageStateIndex.Dash;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.Dash);
        protected override int TailFrom(SageStateContext ctx) => ProphetDirector.DashExitBeat;
        protected override bool Contact => true;

        /// <summary>返回当前推进窗已推进帧数,不在窗内返回 -1</summary>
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
                float maxOvershoot = heavy ? SageDirector.DashMaxOvershootHeavy : SageDirector.DashMaxOvershootNormal;
                float along = Vector2.Dot(npc.Center - target.Center, dir);
                if (along > maxOvershoot && Vector2.Dot(npc.velocity, dir) > 0f) {
                    npc.velocity *= SageDirector.DashOvershootBrake;
                }
                else {
                    npc.velocity += dir * difficult * (heavy ? ProphetDirector.DashThrustHeavyMult : ProphetDirector.DashThrust)
                        * (phase == 1 ? 1f : ProphetDirector.DashThrustPhase2Mult) * SageDirector.DashSpeedMult;
                    npc.velocity *= ProphetDirector.DashDrag;
                    float cap = (heavy ? SageDirector.DashMaxSpeedHeavy : SageDirector.DashMaxSpeedNormal)
                        * (phase == 1 ? 1f : SageDirector.DashMaxSpeedPhase2Mult) * Math.Min(difficult, 1.35f);
                    float speedSq = npc.velocity.LengthSquared();
                    if (speedSq > cap * cap) {
                        npc.velocity *= cap / MathF.Sqrt(speedSq);
                    }
                }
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

        /// <summary>锁向反冲并齐射扇形符文洪流</summary>
        private static void Lock(SageStateContext ctx, bool heavy, float difficult, int phase) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            //各端同算,由服务端同步覆盖
            ctx.LockedAngle = (PredictTarget(ctx, ProphetDirector.DashLeadFrames) - npc.Center).ToRotation();
            MarkNetUpdate(ctx);
            npc.velocity += ctx.LockedAngle.ToRotationVector2() * -(heavy ? ProphetDirector.DashBackstepHeavy : ProphetDirector.DashBackstepNormal);
            ctx.CrestPulse = heavy ? 1f : 0.6f;
            ctx.Owner.KeepDashTrail();
            SageVfx.Cue("RuneDash", npc.Center, heavy ? 0.85f : 1f, 0.9f, 3);
            CrystalCue(npc);
            Vector2 aim = (target.Center - npc.Center).normalize();
            int layers = heavy && phase >= 2 ? ProphetDirector.DashVolleyLayersHeavy : ProphetDirector.DashVolleyLayersNormal;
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
