using CalamityEntropy.Content.NPCs.SpiritFountain.Core;
using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.States
{
    /// <summary>转阶段:二号柱渐显并全场免伤,计时每帧额外 +1(71 帧结束)</summary>
    [VaultState((int)SpiritFountainStateIndex.PhaseTranse1, typeof(SpiritFountainStateContext))]
    public class SpiritFountainPhaseTranse1State : SpiritFountainStateBase
    {
        public override SpiritFountainStateIndex StateIndex => SpiritFountainStateIndex.PhaseTranse1;

        protected override IVaultState<SpiritFountainStateContext> RunBody(SpiritFountainStateContext ctx) {
            SpiritFountain owner = ctx.Owner;

            ctx.DontTakeDmg = true;
            owner.column1.offset *= 0;
            owner.column2.alpha = float.Lerp(owner.column2.alpha, SpiritFountainDirector.TransColumn2Alpha, SpiritFountainDirector.TransColumn2AlphaLerp);
            owner.column2.id = 1;
            //块内的第二次自增:基类在状态体之后还会再加一次,合起来每帧 +2
            Timer++;

            if (Timer > SpiritFountainDirector.TransDuration) {
                ctx.DontTakeDmg = false;
                IVaultState<SpiritFountainStateContext> next = Advance(ctx, StateIndex);
                owner.column2.alpha = SpiritFountainDirector.TransColumn2Alpha;
                return next;
            }
            return null;
        }
    }
}
