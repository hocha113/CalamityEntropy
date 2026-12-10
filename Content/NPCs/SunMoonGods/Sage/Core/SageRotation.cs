using CalamityEntropy.Content.NPCs.Prophet.Core;
using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core
{
    /// <summary>一二阶段八槽循环(4/6/7号槽随机二选一),三阶段四招循环(仅服务端调用)</summary>
    public static class SageRotation
    {
        private static readonly SageStateIndex[] Phase3 =
        {
            SageStateIndex.SpikeOrbit, SageStateIndex.RuneImpact, SageStateIndex.Shadow, SageStateIndex.SuperSoulRay,
        };

        public static SageStateBase Create(SageStateIndex state)
            => VaultStateRegistry<SageStateContext>.Create((int)state) as SageStateBase;

        /// <summary>先知招式号映射为贤者状态号</summary>
        public static SageStateIndex Map(ProphetStateIndex state) => (SageStateIndex)(10 + (int)state);

        /// <summary>推进序号并创建下一招(经 ai[3] 与 SendExtraAI 同步)</summary>
        public static IVaultState<SageStateContext> Next(SageStateContext ctx) {
            ctx.Npc.netUpdate = true;
            if (ctx.Phase >= 3) {
                ctx.AttackIndex = ((ctx.AttackIndex + 1) % Phase3.Length + Phase3.Length) % Phase3.Length;
                return Create(Phase3[ctx.AttackIndex]);
            }
            ctx.AttackIndex++;
            if (ctx.AttackIndex > ProphetDirector.AttackIndexMax) {
                ctx.AttackIndex = 0;
            }
            return Create(Map(ProphetDirector.AttackFor(ctx.AttackIndex)));
        }
    }
}
