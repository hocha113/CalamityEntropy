using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Cruiser.Core
{
    /// <summary>巡游者出招轮换;6/19 号为哨兵槽,二阶段选招同步写入护甲与减伤</summary>
    public static class CruiserRotation
    {
        public static IVaultState<CruiserStateContext> Create(CruiserStateIndex state)
            => VaultStateRegistry<CruiserStateContext>.Create((int)state);

        /// <summary>仅服务端调用,from 为切换前的状态号(供哨兵槽判定)</summary>
        public static IVaultState<CruiserStateContext> Pick(CruiserStateContext ctx, CruiserStateIndex from) {
            //选招前先清零计数,netUpdate 由写状态号时触发
            ctx.ChangeCounter = 0;

            NPC npc = ctx.Npc;
            if (ctx.Phase == 1) {
                ctx.AttackIndex++;
                if (ctx.AttackIndex > CruiserDirector.Phase1.Length - 1) {
                    ctx.AttackIndex = 0;
                }
                CruiserStateIndex slot = CruiserDirector.Phase1[ctx.AttackIndex];
                if (slot == CruiserStateIndex.PhaseTransing) {
                    //隐式行为一:哨兵槽
                    if (from == CruiserStateIndex.StayAwayAndShootVoidStar) {
                        ctx.AttackIndex--;
                        slot = CruiserStateIndex.TryToClosePlayer;
                    }
                    else {
                        slot = Main.rand.NextBool() ? CruiserStateIndex.EnergyBall : CruiserStateIndex.VoidResidue;
                    }
                }
                return Create(slot);
            }

            //二阶段每次选招都重新写上护甲和减伤
            npc.defense = CruiserDirector.DefensePhase2;
            ctx.Owner.DamageReduction = CruiserDirector.DRPhase2;
            ctx.AttackIndex++;
            if (ctx.AttackIndex >= CruiserDirector.Phase2.Length) {
                ctx.AttackIndex = 0;
            }
            return Create(CruiserDirector.Phase2[ctx.AttackIndex]);
        }
    }
}
