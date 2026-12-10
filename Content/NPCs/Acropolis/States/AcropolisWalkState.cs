using CalamityEntropy.Content.NPCs.Acropolis.Core;
using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.Acropolis.States
{
    /// <summary>行走态:冷却归零时由服务端选招,高差满足时切追高跳</summary>
    [VaultState((int)AcropolisStateIndex.Walk, typeof(AcropolisStateContext))]
    public class AcropolisWalkState : AcropolisStateBase
    {
        public override AcropolisStateIndex StateIndex => AcropolisStateIndex.Walk;

        public override int TimeoutFrames => int.MaxValue;

        public override IVaultState<AcropolisStateContext> OnUpdate(AcropolisStateContext ctx) {
            if (ctx.TeslaCD <= 0f && IsServer) {
                IVaultState<AcropolisStateContext> next = AcropolisRotation.Pick(ctx);
                if (next != null) {
                    return next;
                }
            }

            if (ctx.Grounded && ctx.HarpoonOnLauncher && !ctx.Airborne
                && ctx.Player.Center.Y + AcropolisDirector.LeapHeightGate * ctx.Npc.scale < ctx.Npc.Center.Y
                && ctx.Owner.JumpCD <= AcropolisDirector.LeapReadyJumpCD) {
                return IsServer ? Create(AcropolisStateIndex.Leap) : null;
            }

            return null;
        }
    }
}
