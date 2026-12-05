using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.Core
{
    /// <summary>
    /// 策划定死的顺序 1 2 1 3 1 4:一阶段一张表,二、三阶段共用一张表,没有随机也没有替补
    /// 转阶段时序号归零;只权威端调
    /// </summary>
    public static class SandseaRotation
    {
        private static readonly SandseaStateIndex[] Phase1 =
        {
            SandseaStateIndex.SandLeap, SandseaStateIndex.TwisterPincer, SandseaStateIndex.SandLeap,
            SandseaStateIndex.SharkWall, SandseaStateIndex.SandLeap, SandseaStateIndex.Thunderstorm,
        };

        private static readonly SandseaStateIndex[] Phase2 =
        {
            SandseaStateIndex.TripleDash, SandseaStateIndex.SpiritCurse, SandseaStateIndex.TripleDash,
            SandseaStateIndex.StormOrb, SandseaStateIndex.TripleDash, SandseaStateIndex.Thunderstorm,
        };

        public static SandseaStateBase Create(SandseaStateIndex state)
            => VaultStateRegistry<SandseaStateContext>.Create((int)state) as SandseaStateBase;

        /// <summary>取表里当前一格并推进序号</summary>
        public static SandseaStateIndex Pick(SandseaStateContext ctx) {
            SandseaStateIndex[] table = ctx.Phase >= 2 ? Phase2 : Phase1;
            int slot = ((ctx.AttackIndex % table.Length) + table.Length) % table.Length;
            ctx.AttackIndex = (slot + 1) % table.Length;
            return table[slot];
        }
    }
}
