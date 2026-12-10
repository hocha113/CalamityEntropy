using CalamityEntropy.Content.NPCs.Cruiser.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Cruiser.States
{
    /// <summary>巡游:100 帧后每帧 1/150 概率收招(仅服务端随机),200 帧强制收招</summary>
    [VaultState((int)CruiserStateIndex.Cruise, typeof(CruiserStateContext))]
    public class CruiserCruiseState : CruiserStateBase
    {
        public override CruiserStateIndex StateIndex => CruiserStateIndex.Cruise;

        public override IVaultState<CruiserStateContext> OnUpdate(CruiserStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            Vector2 dir = (player.Center - npc.Center).normalize();

            npc.velocity = npc.velocity.normalize()
                * (npc.velocity.Length() + (CruiserDirector.CruiseSpeedTarget - npc.velocity.Length()) * CruiserDirector.CruiseSpeedLerp);
            npc.velocity += dir * CruiserDirector.CruiseThrust;
            npc.velocity = Vector2.Lerp(npc.velocity, dir * npc.velocity.Length(), CruiserDirector.CruiseAimLerp);
            npc.velocity *= CruiserDirector.CruiseDrag;

            ctx.ChangeCounter++;
            if (ctx.ChangeCounter > CruiserDirector.CruiseRollStart) {
                //仅服务端随机,客户端等同步切态
                bool rolled = IsServer && Main.rand.NextBool(CruiserDirector.CruiseRollChance);
                if (rolled || ctx.ChangeCounter > CruiserDirector.CruiseHardEnd) {
                    return NextAttack(ctx);
                }
            }
            return null;
        }
    }
}
