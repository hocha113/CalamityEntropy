using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.Projectiles.Prophet;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Prophet.States
{
    /// <summary>异形符文冲锋(角度上限358°,一阶段72°排5个,二阶段60°排6个)</summary>
    [VaultState((int)ProphetStateIndex.AltRuneCharge, typeof(ProphetStateContext))]
    public class ProphetAltRuneChargeState : ProphetStateBase
    {
        public override ProphetStateIndex StateIndex => ProphetStateIndex.AltRuneCharge;

        protected override void RunAttack(ProphetStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = ctx.Difficult;
            int phase = ctx.Phase;
            int cd = ctx.Countdown;

            if (cd == ProphetDirector.AltBlinkBeat && IsServer) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2()
                    * ProphetDirector.AltBlinkRadius / difficult);
            }

            if (cd == ProphetDirector.AltRuneBeat && IsServer) {
                //仅服务端生成并同步符文弹幕
                float r = CEUtils.randomRot();
                int damage = ProjDamage(ctx);
                float step = phase == 1 ? ProphetDirector.AltRuneStepP1 : ProphetDirector.AltRuneStepP2;
                for (float i = 0; i < ProphetDirector.AltRuneAngleLimit; i += step) {
                    Shoot<ProphetRuneAlt>(ctx, npc.Center, Vector2.Zero, damage, 2, npc.whoAmI,
                        r + MathHelper.ToRadians(i),
                        Main.rand.Next(ProphetDirector.OrbRuneVariantMin, ProphetDirector.OrbRuneVariantMax));
                }
            }

            if (cd == ProphetDirector.AltChargeBeatA || cd == ProphetDirector.AltChargeBeatB || cd == ProphetDirector.AltChargeBeatC) {
                //锁向定速各端同算,变更后立即同步
                npc.rotation = (PredictTarget(ctx, ProphetDirector.AltChargeLeadFrames) - npc.Center).ToRotation();
                npc.ai[1] = ProphetDirector.AltChargeFrames;
                npc.velocity = npc.rotation.ToRotationVector2() * difficult
                    * (phase == 1 ? ProphetDirector.AltChargeSpeedP1 : ProphetDirector.AltChargeSpeedP2)
                    * ProphetDirector.AltChargeSpeedBase;
                MarkNetUpdate(ctx);
            }

            if (npc.ai[1] > 0) {
                npc.ai[1]--;
                npc.velocity *= ProphetDirector.AltChargeDrag;
            }
            else {
                npc.velocity *= ProphetDirector.AltBrakeDrag;
            }
        }
    }
}
