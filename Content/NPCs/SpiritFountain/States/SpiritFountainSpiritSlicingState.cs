using CalamityEntropy.Content.NPCs.SpiritFountain.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.States
{
    /// <summary>十字斩终局循环:服务端定双柱起始方向并同步,周期末尾原地归零计时</summary>
    [VaultState((int)SpiritFountainStateIndex.SpiritSlicing, typeof(SpiritFountainStateContext))]
    public class SpiritFountainSpiritSlicingState : SpiritFountainStateBase
    {
        public override int TimeoutFrames => int.MaxValue;

        public override SpiritFountainStateIndex StateIndex => SpiritFountainStateIndex.SpiritSlicing;

        protected override IVaultState<SpiritFountainStateContext> RunBody(SpiritFountainStateContext ctx) {
            NPC npc = ctx.Npc;
            SpiritFountain owner = ctx.Owner;

            npc.dontTakeDamage = false;
            ctx.EyeAlphaTarget = 1;
            int t = SpiritFountainDirector.SlicingPeriod;

            if (Timer >= SpiritFountainDirector.SlicingInitFrame) {
                owner.column1.rotation = -MathHelper.PiOver2;
                owner.column2.rotation = 0;
            }
            if (Timer == SpiritFountainDirector.SlicingInitFrame && IsServer) {
                owner.column1.Num = SpiritFountainDirector.SlicingReach * (Main.rand.NextBool() ? 1 : -1);
                owner.column2.Num = SpiritFountainDirector.SlicingReach * (Main.rand.NextBool() ? 1 : -1);
                MarkNetUpdate(ctx);
            }
            owner.column1.offset.X = float.Lerp(owner.column1.offset.X, owner.column1.Num, SpiritFountainDirector.SlicingOffsetLerp);
            owner.column2.offset.Y = float.Lerp(owner.column2.offset.Y, owner.column2.Num, SpiritFountainDirector.SlicingOffsetLerp);
            if (Timer % t == SpiritFountainDirector.SlicingFlipPhase) {
                owner.column1.Num *= -1;
                owner.column2.Num *= -1;
                MarkNetUpdate(ctx);
            }

            if (Timer > SpiritFountainDirector.SlicingLoopAfter && Timer % t < SpiritFountainDirector.SlicingLoopWindow) {
                Timer = 0;
                MarkNetUpdate(ctx);
            }
            return null;
        }
    }
}
