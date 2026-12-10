using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.Core
{
    /// <summary>灵泉状态链序:固定线性链,血量跌破 66% 插入转阶段后进入十字斩循环</summary>
    public static class SpiritFountainRotation
    {
        public static IVaultState<SpiritFountainStateContext> Create(SpiritFountainStateIndex state)
            => VaultStateRegistry<SpiritFountainStateContext>.Create((int)state);

        //仅服务端调用
        public static IVaultState<SpiritFountainStateContext> Pick(SpiritFountainStateContext ctx, SpiritFountainStateIndex from)
            => Create(Next(from));

        public static SpiritFountainStateIndex Next(SpiritFountainStateIndex from) => from switch {
            SpiritFountainStateIndex.SpawnAnimation => SpiritFountainStateIndex.Moving,
            SpiritFountainStateIndex.Moving => SpiritFountainStateIndex.Boomerang,
            SpiritFountainStateIndex.Boomerang => SpiritFountainStateIndex.Lasers,
            SpiritFountainStateIndex.Lasers => SpiritFountainStateIndex.RingFountains,
            SpiritFountainStateIndex.RingFountains => SpiritFountainStateIndex.Moving,
            SpiritFountainStateIndex.PhaseTranse1 => SpiritFountainStateIndex.SpiritSlicing,
            SpiritFountainStateIndex.SpiritSlicing => SpiritFountainStateIndex.SpiritSlicing,
            _ => SpiritFountainStateIndex.Moving,
        };

        //切向链序靠后的状态同帧续跑,切向靠前的延至下一帧
        public static int ChainOrder(SpiritFountainStateIndex index) => index switch {
            SpiritFountainStateIndex.SpawnAnimation => 0,
            SpiritFountainStateIndex.Moving => 2,
            SpiritFountainStateIndex.Boomerang => 3,
            SpiritFountainStateIndex.Lasers => 4,
            SpiritFountainStateIndex.RingFountains => 5,
            SpiritFountainStateIndex.PhaseTranse1 => 6,
            SpiritFountainStateIndex.SpiritSlicing => 7,
            _ => 0,
        };

        public static int ChainOrder(IVaultState<SpiritFountainStateContext> state)
            => state is SpiritFountainStateBase typed ? ChainOrder(typed.StateIndex) : int.MaxValue;

        public const int PhaseTriggerOrder = 1;
    }
}
