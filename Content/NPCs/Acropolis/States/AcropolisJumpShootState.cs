using CalamityEntropy.Content.NPCs.Acropolis.Core;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Acropolis.States
{
    /// <summary>跳射:起跳后对正下方连射电球,落地后由宿主清腾空标记再收招</summary>
    [VaultState((int)AcropolisStateIndex.JumpShoot, typeof(AcropolisStateContext))]
    public class AcropolisJumpShootState : AcropolisStateBase
    {
        public override AcropolisStateIndex StateIndex => AcropolisStateIndex.JumpShoot;

        public override void OnEnter(AcropolisStateContext ctx) {
            base.OnEnter(ctx);
            NPC npc = ctx.Npc;
            ctx.TeslaCD = AcropolisDirector.TeslaCDAfterSpecial;
            ctx.Airborne = true;
            ctx.Owner.JumpCD = AcropolisDirector.JumpShootJumpCD;
            ctx.JumpAndShoot = AcropolisDirector.JumpShootFrames;
            ctx.TeslaUpCD = AcropolisDirector.JumpShootTeslaUpInit;
            if (ctx.Target != null) {
                npc.velocity = new Vector2(
                    AcropolisDirector.JumpLaunchSpeedX * Math.Sign(ctx.Target.Center.X - npc.Center.X) / npc.scale,
                    AcropolisDirector.JumpLaunchSpeedY) * npc.scale;
            }
        }

        public override IVaultState<AcropolisStateContext> OnUpdate(AcropolisStateContext ctx) {
            NPC npc = ctx.Npc;
            AcropolisArm cannon = ctx.Cannon;

            int before = ctx.JumpAndShoot;
            ctx.JumpAndShoot = before - 1;
            if (before > 0) {
                Vector2 mount = cannon?.MountOffset ?? new Vector2(AcropolisDirector.CannonMountX, AcropolisDirector.CannonMountY);
                ctx.AimCannon(npc.Center + mount * npc.scale + new Vector2(0f, AcropolisDirector.JumpShootAimDrop),
                    AcropolisDirector.JumpShootAimTimes);
                ctx.TeslaUpCD -= ctx.Enrange;
                if (ctx.TeslaUpCD <= 0f) {
                    ctx.TeslaUpCD = AcropolisDirector.JumpShootInterval;
                    ctx.QueueCannonShot(AcropolisDirector.JumpShootSpread, AcropolisDirector.JumpShootSpeed,
                        AcropolisDirector.JumpShootProjAi0, 0f);
                }
            }

            if (!ctx.Airborne) {
                return BackToWalk(ctx);
            }
            return null;
        }
    }
}
