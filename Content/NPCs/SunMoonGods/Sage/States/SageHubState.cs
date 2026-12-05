using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>登场、转阶段与脱战回来之后的一帧连接段:先知没有连接段,这里只按轮换表直接接下一招</summary>
    [VaultState((int)SageStateIndex.Hub, typeof(SageStateContext))]
    public class SageHubState : SageStateBase
    {
        public override SageStateIndex StateIndex => SageStateIndex.Hub;

        protected override IVaultState<SageStateContext> Run(SageStateContext ctx) {
            Direct(ctx);
            ctx.Npc.velocity *= 0.9f;
            return IsServer ? SageRotation.Next(ctx) : null;
        }
    }
}
