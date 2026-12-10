using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>短暂滑行整备:仅摆正朝向,保留当前速度</summary>
    [VaultState((int)LuminarisStateIndex.Waiting1Sec, typeof(LuminarisStateContext))]
    public class LuminarisWaiting1SecState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.Waiting1Sec;

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            int c = ctx.Countdown;
            ctx.Npc.rotation = 0;
            return Tick(ctx, c);
        }
    }
}
