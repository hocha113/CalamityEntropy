using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core
{
    /// <summary>按阶段固定轮换表选招(仅服务端调用,经 PendingState 同步,转阶段归零)</summary>
    public static class SunRotation
    {
        private static readonly SunStateIndex[] Phase1 =
        {
            SunStateIndex.Phoenix, SunStateIndex.Dash, SunStateIndex.SunDance, SunStateIndex.Dash, SunStateIndex.Rainbow,
            SunStateIndex.Phoenix, SunStateIndex.Dash, SunStateIndex.Lance, SunStateIndex.Dash, SunStateIndex.Rainbow,
        };

        private static readonly SunStateIndex[] Phase2 =
        {
            SunStateIndex.LanceWall, SunStateIndex.Phoenix, SunStateIndex.Dash, SunStateIndex.LanceChase, SunStateIndex.Rainbow,
            SunStateIndex.Phoenix, SunStateIndex.SunDance, SunStateIndex.LanceDash, SunStateIndex.Lance, SunStateIndex.Dash,
            SunStateIndex.PhoenixRing,
        };

        private static readonly SunStateIndex[] Phase3 =
        {
            SunStateIndex.FlareBurst, SunStateIndex.DawnSword, SunStateIndex.Judgment,
        };

        public static SunStateBase Create(SunStateIndex state)
            => VaultStateRegistry<SunStateContext>.Create((int)state) as SunStateBase;

        /// <summary>选出下一招并推进序号</summary>
        public static SunStateIndex Pick(SunStateContext ctx) {
            SunStateIndex[] table = ctx.Phase >= 3 ? Phase3 : ctx.Phase >= 2 ? Phase2 : Phase1;
            int slot = ((ctx.AttackIndex % table.Length) + table.Length) % table.Length;
            ctx.AttackIndex = (slot + 1) % table.Length;
            return table[slot];
        }
    }
}
