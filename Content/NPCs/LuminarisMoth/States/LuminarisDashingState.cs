using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>两段锁向直冲:朝向直接驱动速度,依赖同步的 NPC.rotation</summary>
    [VaultState((int)LuminarisStateIndex.Dashing, typeof(LuminarisStateContext))]
    public class LuminarisDashingState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.Dashing;

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;
            int c = ctx.Countdown;

            ctx.AfterImageTime = LuminarisDirector.AfterImageFrames;

            if (c == LuminarisDirector.DashingFrames) {
                ctx.Num1 = npc.rotation;
                ctx.Num2 = (player.Center - npc.Center).ToRotation() + MathHelper.PiOver2;
            }
            if (c <= LuminarisDirector.DashingFrames && c >= LuminarisDirector.DashingLock1EndFrame) {
                npc.rotation = CEUtils.RotateTowardsAngle(ctx.Num1, ctx.Num2,
                    CEUtils.GetRepeatedCosFromZeroToOne(Utils.Remap(c, LuminarisDirector.DashingFrames, LuminarisDirector.DashingLock1EndFrame, 0, 1), 1), false);
            }
            if (c == LuminarisDirector.DashingLock2StartFrame) {
                ctx.Num1 = npc.rotation;
                ctx.Num2 = (player.Center - npc.Center).ToRotation() + MathHelper.PiOver2;
            }
            if (c <= LuminarisDirector.DashingLock2StartFrame && c >= LuminarisDirector.DashingLock2EndFrame) {
                npc.rotation = CEUtils.RotateTowardsAngle(ctx.Num1, ctx.Num2,
                    Utils.Remap(c, LuminarisDirector.DashingLock2StartFrame, LuminarisDirector.DashingLock2EndFrame, 0, 1), false);
            }
            if (c < LuminarisDirector.DashingLock2EndFrame
                || (c > LuminarisDirector.DashingLock2StartFrame && c < LuminarisDirector.DashingLock1EndFrame)) {
                npc.velocity = (npc.rotation - MathHelper.PiOver2).ToRotationVector2() * LuminarisDirector.DashingSpeed;
                npc.rotation = CEUtils.RotateTowardsAngle(npc.rotation,
                    (player.Center - npc.Center).ToRotation() + MathHelper.PiOver2,
                    LuminarisDirector.DashingTrackRate * enrange.ToRadians(), true);
            }

            return Tick(ctx, c);
        }
    }
}
