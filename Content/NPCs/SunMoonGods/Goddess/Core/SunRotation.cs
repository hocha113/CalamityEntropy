using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core
{
    /// <summary>
    /// 一二阶段照原版光之女皇 case 1 的选招表按序循环(七彩矢的槽位换成凤凰),转阶段序号归零
    /// 三阶段完全随机但不连放同一招,每随机出满 10 手插一次超速长枪;转三阶段时把计数拨满,起手就是超速长枪
    /// 只权威端调,结果经 PendingState 与状态号过线
    /// </summary>
    public static class SunRotation
    {
        /// <summary>原版一阶段 2,8,6,8,5,2,8,4,8,5</summary>
        private static readonly SunStateIndex[] Phase1 =
        {
            SunStateIndex.Phoenix, SunStateIndex.Dash, SunStateIndex.SunDance, SunStateIndex.Dash, SunStateIndex.Rainbow,
            SunStateIndex.Phoenix, SunStateIndex.Dash, SunStateIndex.Lance, SunStateIndex.Dash, SunStateIndex.Rainbow,
        };

        /// <summary>原版专家档二阶段 7,2,8,11,5,2,6,4,8,12</summary>
        private static readonly SunStateIndex[] Phase2 =
        {
            SunStateIndex.LanceWall, SunStateIndex.Phoenix, SunStateIndex.Dash, SunStateIndex.LanceChase, SunStateIndex.Rainbow,
            SunStateIndex.Phoenix, SunStateIndex.SunDance, SunStateIndex.Lance, SunStateIndex.Dash, SunStateIndex.PhoenixRing,
        };

        /// <summary>三阶段的随机池:一二阶段出现过的全部招</summary>
        private static readonly SunStateIndex[] Phase3Pool =
        {
            SunStateIndex.Phoenix, SunStateIndex.PhoenixRing, SunStateIndex.Dash, SunStateIndex.SunDance,
            SunStateIndex.Lance, SunStateIndex.LanceChase, SunStateIndex.Rainbow, SunStateIndex.LanceWall,
        };

        public static SunStateBase Create(SunStateIndex state)
            => VaultStateRegistry<SunStateContext>.Create((int)state) as SunStateBase;

        /// <summary>选出下一招并推进记账</summary>
        public static SunStateIndex Pick(SunStateContext ctx) {
            SunStateIndex pick;
            if (ctx.Phase >= 3) {
                if (ctx.CastsSinceOverdrive >= SunDirector.OverdriveEvery) {
                    ctx.CastsSinceOverdrive = 0;
                    pick = SunStateIndex.Overdrive;
                }
                else {
                    pick = RollExcludingLast(ctx.LastPicked);
                    ctx.CastsSinceOverdrive++;
                }
            }
            else {
                SunStateIndex[] table = ctx.Phase >= 2 ? Phase2 : Phase1;
                int slot = ((ctx.AttackIndex % table.Length) + table.Length) % table.Length;
                ctx.AttackIndex = (slot + 1) % table.Length;
                pick = table[slot];
            }
            ctx.LastPicked = (int)pick;
            return pick;
        }

        /// <summary>池里除上一手以外的招等概率抽一个</summary>
        private static SunStateIndex RollExcludingLast(int last) {
            int excluded = 0;
            foreach (SunStateIndex s in Phase3Pool) {
                if ((int)s == last) {
                    excluded++;
                }
            }
            int roll = Main.rand.Next(Phase3Pool.Length - excluded);
            foreach (SunStateIndex s in Phase3Pool) {
                if ((int)s == last) {
                    continue;
                }
                if (roll-- == 0) {
                    return s;
                }
            }
            return Phase3Pool[0];
        }
    }
}
