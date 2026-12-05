using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 连接段,对应原版 case 1:开头权威端选招写入 PendingState,前 10 帧冲向新招的锚点,之后减速
    /// 停顿长度照原版 45 / 20 乘 0.75(ftw 0.5);出手时照原版专家档给一个横向侧闪速度(永恒彩虹、凤凰环、超速长枪除外)
    /// 锚点太远就化光闪过去;场上弹幕太密就多等一会
    /// </summary>
    [VaultState((int)SunStateIndex.Hub, typeof(SunStateContext))]
    public class SunHubState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Hub;
        public override int TimeoutFrames => 60 * 8;

        /// <summary>原版出手侧闪速度</summary>
        private const float SidestepSpeed = 20f;

        /// <summary>按 PendingState 缓存的下一招实例,只用来问锚点,不进状态机</summary>
        private SunStateBase probe;
        private int probeId = -1;

        public override void OnEnter(SunStateContext ctx) {
            base.OnEnter(ctx);
            probe = null;
            probeId = -1;
            //客户端往往晚于带 PendingState 的包,只权威端清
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

            SunStateBase next = Probe(ctx.PendingState);
            Vector2 anchor = next != null
                ? next.AnchorFor(ctx)
                : ctx.Target.Center + SunDirector.DefaultAnchor;

            if (Timer < SunDirector.ConnectorDashFrames) {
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
            //杂波阀:上一招的弹幕还密就再等一会
            if (GodHostileProjectile.CountAlive(GodKind.Sun) > SunDirector.ClutterThreshold && Timer < total + SunDirector.ClutterWaitMax) {
                return null;
            }
            if (ctx.PendingState < 0) {
                PickAndPosition(ctx);
                return null;
            }
            SunStateIndex chosen = (SunStateIndex)ctx.PendingState;
            SunStateBase state = SunRotation.Create(chosen);
            ctx.PendingState = -1;
            if (chosen is not (SunStateIndex.Rainbow or SunStateIndex.PhoenixRing or SunStateIndex.Overdrive or SunStateIndex.Dash)) {
                Vector2 away = (npc.Center - ctx.Target.Center).SafeNormalize(-Vector2.UnitY);
                npc.velocity = away.RotatedBy(MathHelper.PiOver2 * (ctx.Target.Center.X > npc.Center.X ? 1 : -1)) * SidestepSpeed;
            }
            MarkNetUpdate(ctx);
            return state;
        }

        /// <summary>权威端选招,每手翻转侧向,新招锚点太远就闪过去</summary>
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
            if (Vector2.Distance(anchor, ctx.Npc.Center) > SunDirector.ConnectorBlinkDistance) {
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
