using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>先知 7 号符文冲击:在玩家外侧 160 的环上绕行,每 40 帧刹车并朝玩家放一把扇形脉冲束,二阶段五层</summary>
    [VaultState((int)SageStateIndex.RuneImpact, typeof(SageStateContext))]
    public class SageRuneImpactState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.RuneImpact;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneImpact);
        /// <summary>最后一把在倒计时 60</summary>
        protected override int TailFrom(SageStateContext ctx)
            => FirstAbove(ProphetDirector.ImpactActiveAbove, ProphetDirector.ImpactPeriod, ProphetDirector.ImpactFireRemainder);

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int phase = ctx.Phase;
            int cd = Cd;

            bool orbit = true;
            if (cd > ProphetDirector.ImpactActiveAbove && cd % ProphetDirector.ImpactPeriod <= ProphetDirector.ImpactFireRemainder) {
                orbit = false;
                ctx.CastGlow = 1f - (cd % ProphetDirector.ImpactPeriod) / (float)ProphetDirector.ImpactFireRemainder;
                if (cd % ProphetDirector.ImpactPeriod == ProphetDirector.ImpactFireRemainder) {
                    ctx.CrestPulse = 0.7f;
                    Vector2 aim = (target.Center - npc.Center).normalize();
                    float spread = phase == 1 ? ProphetDirector.ImpactSpreadP1 : ProphetDirector.ImpactSpreadP2;
                    int layers = phase == 1 ? ProphetDirector.ImpactLayersP1 : ProphetDirector.ImpactLayersP2;
                    for (int i = 0; i <= layers; i++) {
                        if (i == 0) {
                            Fire<SageLightning>(ctx, npc.Center, aim * ProphetDirector.ImpactBoltSpeed);
                            continue;
                        }
                        Fire<SageLightning>(ctx, npc.Center, aim.RotatedBy(i * spread) * ProphetDirector.ImpactBoltSpeed);
                        Fire<SageLightning>(ctx, npc.Center, aim.RotatedBy(-i * spread) * ProphetDirector.ImpactBoltSpeed);
                    }
                }
                npc.velocity *= ProphetDirector.ImpactBrakeDrag;
                FaceTo(ctx, (target.Center - npc.Center).ToRotation());
            }

            if (orbit) {
                npc.velocity = (target.Center + (npc.Center - target.Center).normalize() * ProphetDirector.ImpactOrbitRadius - npc.Center) * ProphetDirector.ImpactOrbitLerp;
                ctx.Face = SageFaceMode.Velocity;
            }
        }
    }
}
