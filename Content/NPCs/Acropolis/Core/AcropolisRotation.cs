using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Acropolis.Core
{
    /// <summary>卫城机器出招选招:仅服务端调用,单发留在行走态并推进 ShotCue</summary>
    public static class AcropolisRotation
    {
        public static IVaultState<AcropolisStateContext> Pick(AcropolisStateContext ctx) {
            if (Main.rand.NextBool(AcropolisDirector.BarrageRollDenominator)) {
                return VaultStateRegistry<AcropolisStateContext>.Create((int)AcropolisStateIndex.CannonBarrage);
            }

            if (Main.rand.NextBool(AcropolisDirector.JumpRollDenominator) && !ctx.Airborne && ctx.HarpoonOnLauncher) {
                return VaultStateRegistry<AcropolisStateContext>.Create((int)AcropolisStateIndex.JumpShoot);
            }

            ctx.TeslaCD = AcropolisDirector.TeslaCDAfterShot;
            ctx.ShotCue++;
            ctx.Npc.netUpdate = true;
            return null;
        }
    }
}
