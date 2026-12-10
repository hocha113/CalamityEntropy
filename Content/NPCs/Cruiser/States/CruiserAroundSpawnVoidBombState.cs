using CalamityEntropy.Content.NPCs.Cruiser.Core;
using CalamityEntropy.Content.Projectiles.Cruiser;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Cruiser.States
{
    /// <summary>转向只有 0.022,前 180 帧每 7 帧布雷,之后绕到 340</summary>
    [VaultState((int)CruiserStateIndex.AroundSpawnVoidBomb, typeof(CruiserStateContext))]
    public class CruiserAroundSpawnVoidBombState : CruiserStateBase
    {
        public override CruiserStateIndex StateIndex => CruiserStateIndex.AroundSpawnVoidBomb;

        public override IVaultState<CruiserStateContext> OnUpdate(CruiserStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;

            npc.velocity = npc.velocity.normalize()
                * (npc.velocity.Length() + (CruiserDirector.BombSpeedTarget - npc.velocity.Length()) * CruiserDirector.BombSpeedLerp);
            npc.velocity = CEUtils.RotateTowardsAngle(npc.velocity.ToRotation(),
                (player.Center - npc.Center).ToRotation(), CruiserDirector.BombTurnRate, false).ToRotationVector2()
                * npc.velocity.Length();

            ctx.ChangeCounter++;
            //仅服务端每帧 +1 触发,不受客户端同步跳帧影响
            if (ctx.ChangeCounter < CruiserDirector.BombWindow
                && ctx.ChangeCounter % CruiserDirector.BombInterval == 0
                && IsServer) {
                Shoot(ctx, ModContent.ProjectileType<VoidBomb>(), npc.Center,
                    CEUtils.randomPointInCircle(CruiserDirector.BombScatter)
                        + (player.Center - npc.Center).normalize() * CruiserDirector.BombLead);
                MarkNetUpdate(ctx);
            }
            if (ctx.ChangeCounter > CruiserDirector.BombDuration) {
                return NextAttack(ctx);
            }
            return null;
        }
    }
}
