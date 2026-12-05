using CalamityEntropy.Content.NPCs.Prophet.Core;
using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core
{
    /// <summary>
    /// 照搬先知的八槽轮换:槽序固定,4、6、7 号槽当场掷硬币,允许连续重复同一招
    /// 一二阶段共用这一张表,阶段差异在各招内部;转阶段不归零,序号接着走
    /// 只权威端调,客户端再调一遍序号就会分叉
    /// </summary>
    public static class SageRotation
    {
        public static SageStateBase Create(SageStateIndex state)
            => VaultStateRegistry<SageStateContext>.Create((int)state) as SageStateBase;

        /// <summary>先知的招式号换成贤者的状态号</summary>
        public static SageStateIndex Map(ProphetStateIndex state) => (SageStateIndex)(10 + (int)state);

        /// <summary>推进序号并建下一招,写 ai[3] 的同步由换态自带,序号随 SendExtraAI 过线</summary>
        public static IVaultState<SageStateContext> Next(SageStateContext ctx) {
            ctx.AttackIndex++;
            if (ctx.AttackIndex > ProphetDirector.AttackIndexMax) {
                ctx.AttackIndex = 0;
            }
            ctx.Npc.netUpdate = true;
            return Create(Map(ProphetDirector.AttackFor(ctx.AttackIndex)));
        }
    }
}
