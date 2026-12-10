using CalamityEntropy.Content.NPCs.NihilityTwin.Core;
using CalamityEntropy.Content.Projectiles;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.NihilityTwin.States
{
    /// <summary>一阶段突进环射:计时过 360 且处于追击窗时收招</summary>
    [VaultState((int)NihilityStateIndex.P1Rush, typeof(NihilityStateContext))]
    public class NihilityP1RushState : NihilityStateBase
    {
        public override NihilityStateIndex StateIndex => NihilityStateIndex.P1Rush;

        public override IVaultState<NihilityStateContext> OnUpdate(NihilityStateContext ctx) {
            NPC npc = ctx.Npc;
            NPC cell = ctx.Cell;
            Vector2 targetPos = ctx.Target.Center;

            //判定使用递减前的 ChaseTimer
            float chase = ctx.ChaseTimer;
            ctx.ChaseTimer = chase - 1f;
            if (chase > 0f) {
                if (CEUtils.getDistance(targetPos, npc.Center) > NihilityDirector.RushLeashDistance) {
                    ctx.ChaseTimer = NihilityDirector.RushChaseFrames;
                }
                npc.velocity += (targetPos - npc.Center).SafeNormalize(Vector2.Zero) * NihilityDirector.RushChaseThrust;
                npc.velocity *= NihilityDirector.RushChaseDrag;
            }
            else {
                if (IsServer) {
                    if (ctx.FrameCounter % NihilityDirector.RushRingInterval == 0) {
                        float rot = cell.rotation;
                        for (int i = 0; i < 360; i += NihilityDirector.RushRingStepDeg) {
                            Shoot<CellBullet>(cell.GetSource_FromThis(), cell.Center,
                                (rot + MathHelper.ToRadians(i)).ToRotationVector2() * NihilityDirector.RushRingSpeed,
                                BulletDamage(ctx), NihilityDirector.BulletKnockback);
                        }
                    }
                    if (ctx.FrameCounter % NihilityDirector.RushSpikeInterval == 0) {
                        Shoot<CellSpike>(npc.GetSource_FromThis(), npc.Center,
                            (npc.rotation + MathHelper.PiOver2).ToRotationVector2() * NihilityDirector.RushSpikeSpeed,
                            BulletDamage(ctx), NihilityDirector.SpikeKnockback);
                        Shoot<CellSpike>(npc.GetSource_FromThis(), npc.Center,
                            (npc.rotation - MathHelper.PiOver2).ToRotationVector2() * NihilityDirector.RushSpikeSpeed,
                            BulletDamage(ctx), NihilityDirector.SpikeKnockback);
                    }
                }
                npc.velocity += (targetPos - npc.Center).SafeNormalize(Vector2.Zero) * NihilityDirector.RushFireThrust;
                if (npc.velocity.Length() < NihilityDirector.RushSpeedCap) {
                    npc.velocity *= NihilityDirector.RushAccel;
                }
                if (CEUtils.getDistance(targetPos, npc.Center) > NihilityDirector.RushLeashDistance) {
                    ctx.ChaseTimer = NihilityDirector.RushChaseFrames;
                    CEUtils.PlaySound("beast_ghostdash" + Main.rand.Next(1, 5), 1);
                }
            }

            npc.rotation = npc.velocity.ToRotation();
            TrailBurst(ctx);
            if (cell != null) {
                cell.velocity += (npc.Center - cell.Center) * NihilityDirector.RushCellPull;
            }

            ctx.Num1++;
            if (ctx.Num1 > NihilityDirector.RushDuration && ctx.ChaseTimer > 0f) {
                ctx.ChaseTimer = 0f;
                return EndAttack(ctx);
            }
            return null;
        }
    }
}
