using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.Projectiles.Prophet;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Prophet.States
{
    /// <summary>符文冲击(倒计时>50时每40帧余数20放闪电,否则持续绕行)</summary>
    [VaultState((int)ProphetStateIndex.RuneImpact, typeof(ProphetStateContext))]
    public class ProphetRuneImpactState : ProphetStateBase
    {
        public override ProphetStateIndex StateIndex => ProphetStateIndex.RuneImpact;

        protected override void RunAttack(ProphetStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int phase = ctx.Phase;
            int cd = ctx.Countdown;

            bool orbit = true;
            if (cd > ProphetDirector.ImpactActiveAbove) {
                if (cd % ProphetDirector.ImpactPeriod <= ProphetDirector.ImpactFireRemainder) {
                    orbit = false;
                    if (cd % ProphetDirector.ImpactPeriod == ProphetDirector.ImpactFireRemainder) {
                        int damage = ProjDamage(ctx);
                        Vector2 aim = (target.Center - npc.Center).normalize();
                        float spread = phase == 1 ? ProphetDirector.ImpactSpreadP1 : ProphetDirector.ImpactSpreadP2;
                        int layers = phase == 1 ? ProphetDirector.ImpactLayersP1 : ProphetDirector.ImpactLayersP2;
                        //含中弹共layers+1层
                        for (int i = 0; i <= layers; i++) {
                            if (i == 0) {
                                Shoot<ProphetLightning>(ctx, npc.Center, aim * ProphetDirector.ImpactBoltSpeed, damage, 4);
                            }
                            else {
                                Shoot<ProphetLightning>(ctx, npc.Center,
                                    aim.RotatedBy(i * spread) * ProphetDirector.ImpactBoltSpeed, damage, 4);
                                Shoot<ProphetLightning>(ctx, npc.Center,
                                    aim.RotatedBy(i * -spread) * ProphetDirector.ImpactBoltSpeed, damage, 4);
                            }
                        }
                    }
                    npc.velocity *= ProphetDirector.ImpactBrakeDrag;
                }
            }

            if (orbit) {
                npc.velocity = (target.Center + (npc.Center - target.Center).normalize() * ProphetDirector.ImpactOrbitRadius
                    - npc.Center) * ProphetDirector.ImpactOrbitLerp;
                npc.rotation = CEUtils.RotateTowardsAngle(npc.rotation, npc.velocity.ToRotation(),
                    ProphetDirector.ImpactOrbitRotate, false);
            }
        }
    }
}
