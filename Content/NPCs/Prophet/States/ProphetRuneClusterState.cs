using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.Projectiles.Prophet;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Prophet.States
{
    /// <summary>符文晶簇(119-110区间同时回收与循环)</summary>
    [VaultState((int)ProphetStateIndex.RuneCluster, typeof(ProphetStateContext))]
    public class ProphetRuneClusterState : ProphetStateBase
    {
        public override ProphetStateIndex StateIndex => ProphetStateIndex.RuneCluster;

        protected override void RunAttack(ProphetStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = ctx.Difficult;
            int phase = ctx.Phase;
            int cd = ctx.Countdown;

            npc.velocity *= ProphetDirector.ClusterDrag;
            if (cd < ProphetDirector.ClusterHomeBelow) {
                npc.velocity += (npc.Center - (target.Center + (npc.Center - target.Center).normalize()
                    .RotatedBy(ProphetDirector.ClusterHomeAngle) * ProphetDirector.ClusterHomeRadius)).normalize()
                    * ProphetDirector.ClusterHomeAccel;
            }
            npc.rotation = npc.velocity.ToRotation();

            if (cd >= ProphetDirector.ClusterActiveAbove && cd % ProphetDirector.ClusterPeriod == ProphetDirector.ClusterBlinkPhase) {
                if (IsServer) {
                    Teleport(ctx, target.Center + target.velocity.SafeNormalize(CEUtils.randomRot().ToRotationVector2())
                        * ProphetDirector.ClusterBlinkRadius / difficult);
                }
                //初速各端同算,客户端收包后纠正落点
                npc.velocity = (target.Center - npc.Center).normalize() * ProphetDirector.ClusterLaunchSpeed;
            }

            if (cd >= ProphetDirector.ClusterActiveAbove && cd % ProphetDirector.ClusterPeriod == ProphetDirector.ClusterFirePhase) {
                //晶簇伤害=damage/6-5
                int damage = ProjDamage(ctx) + ProphetDirector.CrystalDamageOffset;
                Vector2 aim = npc.rotation.ToRotationVector2();
                int shots = phase == 1 ? ProphetDirector.ClusterShotsP1 : ProphetDirector.ClusterShotsP2;
                for (int i = 0; i < shots; i++) {
                    if (i == 0) {
                        Shoot<RuneCrystalTop>(ctx, npc.Center, aim * ProphetDirector.ClusterSpeed, damage, 4);
                    }
                    else {
                        Shoot<RuneCrystalTop>(ctx, npc.Center,
                            aim.RotatedBy(ProphetDirector.ClusterSpread * i) * ProphetDirector.ClusterSpeed, damage, 4);
                        Shoot<RuneCrystalTop>(ctx, npc.Center,
                            aim.RotatedBy(-ProphetDirector.ClusterSpread * i) * ProphetDirector.ClusterSpeed, damage, 4);
                    }
                }
            }
        }
    }
}
