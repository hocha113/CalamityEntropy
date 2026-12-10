using CalamityEntropy.Content.NPCs.Acropolis.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Acropolis.States
{
    /// <summary>追高跳:起跳帧保留地面推进,滞空不开火,落地收招</summary>
    [VaultState((int)AcropolisStateIndex.Leap, typeof(AcropolisStateContext))]
    public class AcropolisLeapState : AcropolisStateBase
    {
        public override AcropolisStateIndex StateIndex => AcropolisStateIndex.Leap;

        public override void OnEnter(AcropolisStateContext ctx) {
            base.OnEnter(ctx);
            NPC npc = ctx.Npc;
            ctx.Airborne = true;
            ctx.KeepGroundedThisFrame = true;
            ctx.Owner.JumpCD = AcropolisDirector.LeapJumpCD;
            if (ctx.Target != null) {
                npc.velocity = new Vector2(
                    AcropolisDirector.LeapSpeedXFactor * (ctx.Target.Center.X - npc.Center.X) / npc.scale,
                    float.Max((ctx.Target.Center.Y - npc.Center.Y) / npc.scale * AcropolisDirector.LeapSpeedYFactor, AcropolisDirector.LeapSpeedYMax))
                    * npc.scale;
            }
        }

        public override IVaultState<AcropolisStateContext> OnUpdate(AcropolisStateContext ctx) {
            if (!ctx.Airborne) {
                return BackToWalk(ctx);
            }
            return null;
        }
    }
}
