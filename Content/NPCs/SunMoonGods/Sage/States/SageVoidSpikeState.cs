using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>
    /// 先知 10 号虚空触手:闪到玩家附近后慢慢贴近,定期放出一整圈尖刺,一阶段 10 根、二阶段 12 根
    /// 触手长在本体身上,最后一圈缩回之前本招不收
    /// </summary>
    [VaultState((int)SageStateIndex.VoidSpike, typeof(SageStateContext))]
    public class SageVoidSpikeState : SageKitState
    {
        /// <summary>触手从伸出到消失的帧数,与 ProphetVoidSpike 一致</summary>
        private const int SpikeLife = 108;

        public override SageStateIndex StateIndex => SageStateIndex.VoidSpike;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.VoidSpike);

        private static int Period(int phase) => phase == 1 ? ProphetDirector.SpikePeriodP1 : ProphetDirector.SpikePeriodP2;

        protected override int TailFrom(SageStateContext ctx)
            => FirstAbove(ProphetDirector.SpikeActiveAbove, Period(ctx.Phase), 0) - SpikeLife;

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int phase = ctx.Phase;

            if (OnCd(ProphetDirector.SpikeBlinkBeat)) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2() * ProphetDirector.SpikeBlinkRadius);
            }
            if (Cd > ProphetDirector.SpikeActiveAbove && Cd % Period(phase) == 0) {
                ctx.CrestPulse = 0.8f;
                if (IsServer) {
                    float r = CEUtils.randomRot();
                    float step = phase == 1 ? ProphetDirector.SpikeAngleStepP1 : ProphetDirector.SpikeAngleStepP2;
                    for (float i = 0; i < 360; i += step) {
                        Vector2 dir = (r + MathHelper.ToRadians(i)).ToRotationVector2().RotatedByRandom(ProphetDirector.SpikeScatter);
                        Fire<SageVoidSpike>(ctx, npc.Center, dir * ProphetDirector.SpikeSpeed, 0f, npc.whoAmI);
                    }
                }
            }
            npc.velocity = (target.Center - npc.Center) * ProphetDirector.SpikeDriftLerp;
            ctx.Face = SageFaceMode.Velocity;
            ctx.WingSpread = -0.4f;
        }
    }
}
