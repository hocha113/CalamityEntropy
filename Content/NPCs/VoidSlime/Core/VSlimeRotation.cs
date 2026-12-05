using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>
    /// 每个阶段一张固定表按序循环,顺序照设计稿,没有随机也没有替补;转阶段时序号归零
    /// 只权威端调
    /// </summary>
    public static class VSlimeRotation
    {
        //设计稿的 1,5,6,1,2,3,4:1 重力大跳,5 星辰利箭,6 彗星史莱姆,2 辉星坠落,3 彩虹激光,4 星辰射线
        private static readonly VSlimeStateIndex[] Phase1 =
        {
            VSlimeStateIndex.GravityJump, VSlimeStateIndex.StarArrows, VSlimeStateIndex.CometThrow, VSlimeStateIndex.GravityJump,
            VSlimeStateIndex.StarRain, VSlimeStateIndex.RainbowLaser, VSlimeStateIndex.StarRays,
        };

        //设计稿的 7,1,4,5,3,1,2,4,6:7 辉星爆发,1 大跳 ex,4 辉星坠落 ex,5 星辰射线 ex,3 彩虹激光 ex,2 三体运动,6 星辰利箭 ex
        private static readonly VSlimeStateIndex[] Phase2 =
        {
            VSlimeStateIndex.StarBurst, VSlimeStateIndex.GravityJump, VSlimeStateIndex.StarRain, VSlimeStateIndex.StarRays,
            VSlimeStateIndex.RainbowLaser, VSlimeStateIndex.GravityJump, VSlimeStateIndex.ThreeBody, VSlimeStateIndex.StarRain,
            VSlimeStateIndex.StarArrows,
        };

        //设计稿的 1,4,3,2,5:1 终极黑洞,4 彩虹激光 2.0,3 黑洞对撞,2 辉星爆发 ex,5 最终闪光
        private static readonly VSlimeStateIndex[] Phase3 =
        {
            VSlimeStateIndex.UltimateHole, VSlimeStateIndex.RainbowLaser2, VSlimeStateIndex.HoleCollision, VSlimeStateIndex.StarBurst,
            VSlimeStateIndex.FinalFlash,
        };

        public static VSlimeStateIndex[] TableFor(int form)
            => form >= VSlimeForm.DeathStar ? Phase3 : form >= VSlimeForm.Singularity ? Phase2 : Phase1;

        public static VSlimeStateBase Create(VSlimeStateIndex state)
            => VaultStateRegistry<VSlimeStateContext>.Create((int)state) as VSlimeStateBase;

        /// <summary>取表里当前一格并推进序号,序号随 SendExtraAI 过线</summary>
        public static VSlimeStateIndex Pick(VSlimeStateContext ctx) {
            VSlimeStateIndex[] table = TableFor(ctx.Phase);
            int slot = ((ctx.AttackIndex % table.Length) + table.Length) % table.Length;
            ctx.AttackIndex = (slot + 1) % table.Length;
            return table[slot];
        }
    }
}
