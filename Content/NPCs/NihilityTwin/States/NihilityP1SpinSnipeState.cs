using CalamityEntropy.Content.NPCs.NihilityTwin.Core;
using CalamityEntropy.Content.Projectiles;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.NihilityTwin.States
{
    /// <summary>一阶段自旋狙击:本体原地自旋,细胞挂于后方连射</summary>
    [VaultState((int)NihilityStateIndex.P1SpinSnipe, typeof(NihilityStateContext))]
    public class NihilityP1SpinSnipeState : NihilityStateBase
    {
        public override NihilityStateIndex StateIndex => NihilityStateIndex.P1SpinSnipe;

        public override IVaultState<NihilityStateContext> OnUpdate(NihilityStateContext ctx) {
            NPC npc = ctx.Npc;
            NPC cell = ctx.Cell;
            Vector2 targetPos = ctx.Target.Center;

            ctx.KeepRotSpeed = true;

            cell.rotation = npc.rotation;
            npc.velocity *= NihilityDirector.SpinDrag;
            npc.velocity = (targetPos - npc.Center) * NihilityDirector.SpinFollow;
            npc.rotation += ctx.RotSpeed;
            ctx.RotSpeed += NihilityDirector.SpinRotAccel;
            ctx.RotSpeed *= NihilityDirector.SpinRotDamp;
            cell.velocity *= NihilityDirector.SpinCellDrag;
            cell.velocity += (npc.Center + npc.rotation.ToRotationVector2() * NihilityDirector.SpinCellOffset - cell.Center) * NihilityDirector.SpinCellLerp;

            if (ctx.Num1 > NihilityDirector.SpinWindup && IsServer
                && CEUtils.getDistance(cell.Center, npc.Center) < NihilityDirector.SpinFireRange) {
                Shoot<CellBullet>(cell.GetSource_FromThis(), cell.Center,
                    npc.rotation.ToRotationVector2() * NihilityDirector.SpinBulletSpeed,
                    BulletDamage(ctx), NihilityDirector.BulletKnockback);
            }

            ctx.Num1++;
            IVaultState<NihilityStateContext> next = null;
            if (ctx.Num1 > NihilityDirector.SpinDuration) {
                next = EndAttack(ctx);
            }
            return next;
        }
    }
}
