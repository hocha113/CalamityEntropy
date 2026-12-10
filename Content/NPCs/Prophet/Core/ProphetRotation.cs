using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.Prophet.Core
{
    /// <summary>八槽固定轮换(4/6/7号槽随机二选一,仅服务端调用)</summary>
    public static class ProphetRotation
    {
        /// <summary>从注册表创建状态实例</summary>
        public static IVaultState<ProphetStateContext> Create(ProphetStateIndex state)
            => VaultStateRegistry<ProphetStateContext>.Create((int)state);

        /// <summary>推进槽位并创建下一招(由 ai[3] 变更触发同步)</summary>
        public static IVaultState<ProphetStateContext> Pick(ProphetStateContext ctx) {
            ctx.AttackIndex++;
            if (ctx.AttackIndex > ProphetDirector.AttackIndexMax) {
                ctx.AttackIndex = 0;
            }
            ProphetStateIndex next = ProphetDirector.AttackFor(ctx.AttackIndex);
            ctx.Countdown = ProphetDirector.DurationFor(next);
            return Create(next);
        }
    }
}
