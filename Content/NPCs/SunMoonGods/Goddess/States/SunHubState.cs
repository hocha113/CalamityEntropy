using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>选招连接段(服务端开头写入 PendingState,超距闪现,三阶段原地停顿1秒)</summary>
    [VaultState((int)SunStateIndex.Hub, typeof(SunStateContext))]
    public class SunHubState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Hub;
        public override int TimeoutFrames => 60 * 8;

        private const float SidestepSpeed = 20f; //出手侧闪速度

        private SunStateBase probe; //缓存下一招以查询锚点
        private int probeId = -1;

        public override void OnEnter(SunStateContext ctx) {
            base.OnEnter(ctx);
            probe = null;
            probeId = -1;
            //仅服务端清理避免覆盖早到的同步包
            if (IsServer) {
                ctx.PendingState = -1;
            }
        }

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int total = Math.Max(SunDirector.ConnectorFrames(ctx.Phase), SunDirector.ConnectorDashFrames + 4);

            if (At(0) && IsServer) {
                PickAndPosition(ctx);
            }

            bool still = ctx.Phase >= 3;
            SunStateBase next = Probe(ctx.PendingState);
            Vector2 anchor = next != null
                ? next.AnchorFor(ctx)
                : ctx.Target.Center + SunDirector.DefaultAnchor;

            if (still) {
                Direct(ctx);
                npc.velocity *= 0.8f;
            }
            else if (Timer < SunDirector.ConnectorDashFrames) {
                Hover(ctx, anchor, SunDirector.ConnectorFlySpeed + 8f, 0.22f, 200f);
            }
            else {
                Direct(ctx);
                npc.velocity *= 0.92f;
            }
            float p = SunDirector.Progress(Timer, 0, total);
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.4f + 0.5f * p);
            ctx.WingPose = -0.5f * p;

            if (!IsServer || Timer < total || ctx.BlinkTimer > 0) {
                return null;
            }
            //弹幕过密时延后切招
            if (!still && GodHostileProjectile.CountAlive(GodKind.Sun) > SunDirector.ClutterThreshold && Timer < total + SunDirector.ClutterWaitMax) {
                return null;
            }
            if (ctx.PendingState < 0) {
                PickAndPosition(ctx);
                return null;
            }
            SunStateIndex chosen = (SunStateIndex)ctx.PendingState;
            SunStateBase state = SunRotation.Create(chosen);
            ctx.PendingState = -1;
            if (!still && chosen is not (SunStateIndex.Rainbow or SunStateIndex.PhoenixRing or SunStateIndex.Dash or SunStateIndex.LanceDash)) {
                Vector2 away = (npc.Center - ctx.Target.Center).SafeNormalize(-Vector2.UnitY);
                npc.velocity = away.RotatedBy(MathHelper.PiOver2 * (ctx.Target.Center.X > npc.Center.X ? 1 : -1)) * SidestepSpeed;
            }
            MarkNetUpdate(ctx);
            return state;
        }

        /// <summary>服务端选招并翻转侧向,超距时触发闪现</summary>
        private void PickAndPosition(SunStateContext ctx) {
            SunStateIndex pick = SunRotation.Pick(ctx);
            ctx.SideDir = -ctx.SideDir;
            ctx.PendingState = (int)pick;
            SunStateBase next = Probe(ctx.PendingState);
            if (next == null) {
                ctx.PendingState = -1;
                return;
            }
            next.OnPicked(ctx);
            Vector2 anchor = next.AnchorFor(ctx);
            if (ctx.Phase < 3 && Vector2.Distance(anchor, ctx.Npc.Center) > SunDirector.ConnectorBlinkDistance) {
                ctx.Owner.StartBlink(anchor);
            }
            ctx.Npc.netUpdate = true;
        }

        private SunStateBase Probe(int pendingState) {
            if (pendingState < 0) {
                probe = null;
                probeId = -1;
                return null;
            }
            if (probe == null || probeId != pendingState) {
                probe = SunRotation.Create((SunStateIndex)pendingState);
                probeId = pendingState;
            }
            return probe;
        }
    }
}
