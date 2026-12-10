using CalamityEntropy.Content.NPCs.Apsychos.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Apsychos.States
{
    /// <summary>转阶段:前 80 帧暂停 HighLight 衰减并拉满白化,随后切入阶段 2</summary>
    [VaultState((int)ApsychosStateIndex.PhaseTrans, typeof(ApsychosStateContext))]
    public class ApsychosPhaseTransState : ApsychosStateBase
    {
        public override ApsychosStateIndex StateIndex => ApsychosStateIndex.PhaseTrans;

        public override IVaultState<ApsychosStateContext> OnUpdate(ApsychosStateContext ctx) {
            NPC npc = ctx.Npc;
            npc.velocity *= ApsychosDirector.TransDrag;
            ctx.DecayHighLight = false;

            if (Timer < ApsychosDirector.TransRampFrames) {
                ctx.HighLight += 1f / ApsychosDirector.TransRampFrames;
                ctx.P2Lerp += 1f / ApsychosDirector.TransRampFrames;
            }
            else {
                ctx.HighLight *= ApsychosDirector.HighLightDecay;
                ctx.P2Lerp = 1f;
            }
            if (Timer > ApsychosDirector.TransRampFrames) {
                if (ctx.Phase != 2) {
                    ctx.Phase = 2;
                    MarkNetUpdate(ctx);
                }
            }
            if (Timer > ApsychosDirector.TransDuration) {
                return NextAttack(ctx);
            }
            return null;
        }
    }
}
