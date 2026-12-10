using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.NihilityTwin.Core
{
    /// <summary>虚无双子随机选招(仅服务端调用,经 ai[3] 同步;小细胞超上限时重掷)</summary>
    public static class NihilityRotation
    {
        public static IVaultState<NihilityStateContext> Create(NihilityStateIndex state)
            => VaultStateRegistry<NihilityStateContext>.Create((int)state);

        //回整备仅清 Num1,保留其余上下文残值
        public static IVaultState<NihilityStateContext> Regroup(NihilityStateContext ctx) {
            ctx.Num1 = 0;
            return Create(NihilityStateIndex.Regroup);
        }

        public static IVaultState<NihilityStateContext> Pick(NihilityStateContext ctx) {
            ctx.Num1 = 0;
            int roll = Main.rand.Next(NihilityDirector.AttackRollFaces);
            if (ctx.Phase == 2 && roll == NihilityDirector.SplitRoll
                && NihilityDirector.CountSmallCells(ModContent.NPCType<ChaoticCellSmall>()) > NihilityDirector.SpawnCellCap) {
                return Pick(ctx);
            }
            return Create(NihilityDirector.StateFor(ctx.Phase, roll));
        }
    }
}
