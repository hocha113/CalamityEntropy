using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>各阶段固定出招表按序循环(转阶段序号归零,仅服务端调用)</summary>
    public static class VSlimeRotation
    {
        //一阶段:重力大跳,星辰利箭,彗星史莱姆,重力大跳,辉星坠落,空间裂隙,彩虹激光2.0
        private static readonly VSlimeStateIndex[] Phase1 =
        {
            VSlimeStateIndex.GravityJump, VSlimeStateIndex.StarArrows, VSlimeStateIndex.CometThrow, VSlimeStateIndex.GravityJump,
            VSlimeStateIndex.StarRain, VSlimeStateIndex.SpacetimeRift, VSlimeStateIndex.RainbowLaser2,
        };

        //二阶段:辉星爆发,大跳ex,辉星坠落ex,彩虹激光2.0,空间裂隙ex,大跳ex,凝胶冲刺,辉星坠落ex
        private static readonly VSlimeStateIndex[] Phase2 =
        {
            VSlimeStateIndex.StarBurst, VSlimeStateIndex.GravityJump, VSlimeStateIndex.StarRain, VSlimeStateIndex.RainbowLaser2,
            VSlimeStateIndex.SpacetimeRift, VSlimeStateIndex.GravityJump, VSlimeStateIndex.GelDash, VSlimeStateIndex.StarRain,
        };

        //三阶段:终极黑洞,辉星爆发ex,黑洞对撞,末日恐惧,最终闪光
        private static readonly VSlimeStateIndex[] Phase3 =
        {
            VSlimeStateIndex.UltimateHole, VSlimeStateIndex.StarBurst, VSlimeStateIndex.HoleCollision, VSlimeStateIndex.DoomsdayDread,
            VSlimeStateIndex.FinalFlash,
        };

        public static VSlimeStateIndex[] TableFor(int form)
            => form >= VSlimeForm.DeathStar ? Phase3 : form >= VSlimeForm.Singularity ? Phase2 : Phase1;

        public static VSlimeStateBase Create(VSlimeStateIndex state)
            => VaultStateRegistry<VSlimeStateContext>.Create((int)state) as VSlimeStateBase;

        /// <summary>取当前招式并推进序号(随SendExtraAI同步)</summary>
        public static VSlimeStateIndex Pick(VSlimeStateContext ctx) {
            VSlimeStateIndex[] table = TableFor(ctx.Phase);
            int slot = ((ctx.AttackIndex % table.Length) + table.Length) % table.Length;
            ctx.AttackIndex = (slot + 1) % table.Length;
            return table[slot];
        }
    }
}
