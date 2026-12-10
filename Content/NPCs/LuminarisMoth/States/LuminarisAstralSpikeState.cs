using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using CalamityEntropy.Content.Projectiles.LuminarisShoots;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>星刺滑行:向随机方向滑行 800px 并每 2 帧交替撒红蓝刺,倒计时至 40 后静止</summary>
    [VaultState((int)LuminarisStateIndex.AstralSpike, typeof(LuminarisStateContext))]
    public class LuminarisAstralSpikeState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.AstralSpike;

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            int c = ctx.Countdown;

            npc.velocity *= 0;
            npc.rotation = 0;

            if (c == LuminarisDirector.AstralSpikeFrames) {
                ctx.Vec1 = npc.Center;
                if (IsServer) {
                    //服务端随机滑行落点并同步 Vec2
                    ctx.Vec2 = npc.Center + CEUtils.randomRot().ToRotationVector2() * LuminarisDirector.AstralSpikeTravelDistance;
                    MarkNetUpdate(ctx);
                }
            }
            if (c > LuminarisDirector.AstralSpikeMoveEndFrame) {
                float p = Utils.Remap(c, LuminarisDirector.AstralSpikeFrames, LuminarisDirector.AstralSpikeMoveEndFrame, 0, 1);
                npc.Center = Vector2.Lerp(ctx.Vec1, ctx.Vec2, CEUtils.GetRepeatedCosFromZeroToOne(p, 1));
                if (c % LuminarisDirector.AstralSpikeShootInterval == 0) {
                    if (c % LuminarisDirector.AstralSpikeBlueInterval == 0) {
                        Shoot<LuminarisSpikeBlue>(ctx, npc.Center, (player.Center - npc.Center).normalize() * LuminarisDirector.AstralSpikeProjSpeed);
                    }
                    else {
                        Shoot<LuminarisSpikeRed>(ctx, npc.Center, (player.Center - npc.Center).normalize() * LuminarisDirector.AstralSpikeProjSpeed);
                    }
                }
            }

            return Tick(ctx, c);
        }
    }
}
