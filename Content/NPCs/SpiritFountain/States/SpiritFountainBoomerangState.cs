using CalamityEntropy.Content.NPCs.SpiritFountain.Core;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.States
{
    /// <summary>回旋状态:前 80 帧归零 Num1,随后递进驱动魂环依次脱柱</summary>
    [VaultState((int)SpiritFountainStateIndex.Boomerang, typeof(SpiritFountainStateContext))]
    public class SpiritFountainBoomerangState : SpiritFountainStateBase
    {
        public override SpiritFountainStateIndex StateIndex => SpiritFountainStateIndex.Boomerang;

        protected override IVaultState<SpiritFountainStateContext> RunBody(SpiritFountainStateContext ctx) {
            SpiritFountain owner = ctx.Owner;
            bool phase3 = ctx.Phase == SpiritFountainDirector.BoomerangPhase3;

            owner.column1.offset.X = float.Lerp(owner.column1.offset.X,
                (float)Math.Cos(Main.GameUpdateCount * SpiritFountainDirector.BoomerangIdleFreq) * SpiritFountainDirector.BoomerangIdleAmp,
                SpiritFountainDirector.BoomerangOffsetLerp);
            owner.column1.rotation = -MathHelper.PiOver2;

            if (Timer > SpiritFountainDirector.BoomerangChargeStartFrame) {
                ctx.Num1 += phase3 ? SpiritFountainDirector.BoomerangStepP3 : SpiritFountainDirector.BoomerangStep;
            }
            else {
                ctx.Num1 = 0;
            }

            if (ctx.Num1 > (phase3 ? SpiritFountainDirector.BoomerangLimitP3 : SpiritFountainDirector.BoomerangLimit)) {
                ctx.Num1 = 0;
                return Advance(ctx, StateIndex);
            }
            return null;
        }
    }
}
