using CalamityEntropy.Content.NPCs.Acropolis.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Acropolis.States
{
    /// <summary>高抛炮击:抬炮 60 帧后向玩家上方连射电球</summary>
    [VaultState((int)AcropolisStateIndex.CannonBarrage, typeof(AcropolisStateContext))]
    public class AcropolisCannonBarrageState : AcropolisStateBase
    {
        public override AcropolisStateIndex StateIndex => AcropolisStateIndex.CannonBarrage;

        public override void OnEnter(AcropolisStateContext ctx) {
            base.OnEnter(ctx);
            ctx.TeslaCD = AcropolisDirector.TeslaCDAfterSpecial;
        }

        public override IVaultState<AcropolisStateContext> OnUpdate(AcropolisStateContext ctx) {
            if (Timer >= AcropolisDirector.BarrageFrames) {
                return BackToWalk(ctx);
            }

            ctx.AimCannon(ctx.Player.Center + new Vector2(0f, AcropolisDirector.BarrageAimRise));

            if (Timer >= AcropolisDirector.BarrageFireStartFrame) {
                ctx.TeslaUpCD -= ctx.Enrange;
                if (ctx.TeslaUpCD <= 0f) {
                    ctx.TeslaUpCD = AcropolisDirector.BarrageInterval;
                    ctx.QueueCannonShot(AcropolisDirector.BarrageSpread, AcropolisDirector.BarrageSpeed,
                        AcropolisDirector.BarrageProjAi0, AcropolisDirector.BarrageRecoil);
                }
            }
            return null;
        }
    }
}
