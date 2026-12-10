using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Apsychos.Core
{
    /// <summary>Apsychos 出招轮换(仅服务端调用):远距强制接近不改序号,转阶段置 0,换表越界归零</summary>
    public static class ApsychosRotation
    {
        public static IVaultState<ApsychosStateContext> Create(ApsychosStateIndex state)
            => VaultStateRegistry<ApsychosStateContext>.Create((int)state);

        public static IVaultState<ApsychosStateContext> Pick(ApsychosStateContext ctx) {
            ctx.Num1 = 0f;
            ctx.Num2 = 0f;
            ctx.Num3 = 0f;

            NPC npc = ctx.Npc;
            ApsychosStateIndex next;

            if (npc.HasValidTarget && npc.target.ToPlayer().Distance(npc.Center) > ApsychosDirector.ForceApproachDistance) {
                next = ApsychosStateIndex.MoveToTarget;
            }
            else if (ctx.Phase == 1 && npc.life < npc.lifeMax * ApsychosDirector.Phase2LifeRatio) {
                next = ApsychosStateIndex.PhaseTrans;
                ctx.AttackIndex = 0;
            }
            else {
                ApsychosStateIndex[] table = ApsychosDirector.TableFor(ctx.Phase, npc);
                ctx.AttackIndex++;
                if (ctx.AttackIndex >= table.Length) {
                    ctx.AttackIndex = 0;
                }
                next = table[ctx.AttackIndex];
            }

            return Create(next);
        }
    }
}
