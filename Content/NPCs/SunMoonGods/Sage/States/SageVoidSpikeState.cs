using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>
    /// 先知 10 号虚空触手:闪到玩家附近后慢慢贴近,定期放出一整圈尖刺;贤者一阶段 11 根放 4 次、二阶段 13 根放 6 次
    /// 放环的倒计时下限改读 SageDirector,周期与先知相同;整招期间本体免伤 30%(宿主按状态号判)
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
        private static int ActiveAbove(int phase) => phase == 1 ? SageDirector.SpikeActiveAboveP1 : SageDirector.SpikeActiveAboveP2;

        protected override int TailFrom(SageStateContext ctx)
            => FirstAbove(ActiveAbove(ctx.Phase), Period(ctx.Phase), 0) - SpikeLife;

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int phase = ctx.Phase;

            if (OnCd(ProphetDirector.SpikeBlinkBeat)) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2() * ProphetDirector.SpikeBlinkRadius);
            }
            if (Cd > ActiveAbove(phase) && Cd % Period(phase) == 0) {
                ctx.CrestPulse = 0.8f;
                if (IsServer) {
                    float r = CEUtils.randomRot();
                    int count = phase == 1 ? SageDirector.SpikeCountP1 : SageDirector.SpikeCountP2;
                    for (int i = 0; i < count; i++) {
                        Vector2 dir = (r + MathHelper.TwoPi * i / count).ToRotationVector2().RotatedByRandom(ProphetDirector.SpikeScatter);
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
