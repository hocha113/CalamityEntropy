using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>
    /// 先知 11 号异形符文冲锋:闪到远处,身周布一圈贴身符文,随后三次直线冲锋;符文贴身转 150 帧后螺旋外扩
    /// 和 1 号冲刺一样不画预警线、不先对齐,读招信号是起冲前星光向嘴前收拢;接触伤害整招都开
    /// 角度上限是 358,一阶段 72 度只排 5 个,照原版保留
    /// </summary>
    [VaultState((int)SageStateIndex.AltRuneCharge, typeof(SageStateContext))]
    public class SageAltRuneChargeState : SageKitState
    {
        private static readonly int[] Beats = { ProphetDirector.AltChargeBeatA, ProphetDirector.AltChargeBeatB, ProphetDirector.AltChargeBeatC };

        public override SageStateIndex StateIndex => SageStateIndex.AltRuneCharge;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.AltRuneCharge);
        /// <summary>最后一冲在倒计时 8 结束</summary>
        protected override int TailFrom(SageStateContext ctx) => ProphetDirector.AltChargeBeatC - (int)ProphetDirector.AltChargeFrames;
        protected override bool Contact => true;

        private bool Charging() {
            foreach (int beat in Beats) {
                int elapsed = Timer - (Duration - beat);
                if (elapsed >= 0 && elapsed < ProphetDirector.AltChargeFrames) {
                    return true;
                }
            }
            return false;
        }

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = Difficult(ctx);
            int phase = ctx.Phase;

            if (OnCd(ProphetDirector.AltBlinkBeat)) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2() * ProphetDirector.AltBlinkRadius / difficult);
            }
            if (OnCd(ProphetDirector.AltRuneBeat)) {
                CrystalCue(npc);
                ctx.CrestPulse = 0.8f;
                if (IsServer) {
                    float r = CEUtils.randomRot();
                    float step = phase == 1 ? ProphetDirector.AltRuneStepP1 : ProphetDirector.AltRuneStepP2;
                    for (float i = 0; i < ProphetDirector.AltRuneAngleLimit; i += step) {
                        Fire<SageRuneAlt>(ctx, npc.Center, Vector2.Zero, npc.whoAmI, r + MathHelper.ToRadians(i),
                            Main.rand.Next(ProphetDirector.OrbRuneVariantMin, ProphetDirector.OrbRuneVariantMax));
                    }
                }
            }

            foreach (int beat in Beats) {
                GatherBefore(ctx, beat);
                if (!OnCd(beat)) {
                    continue;
                }
                //锁向 + 一帧定速,各端都算,权威端的值随包覆盖
                ctx.LockedAngle = (PredictTarget(ctx, ProphetDirector.AltChargeLeadFrames) - npc.Center).ToRotation();
                npc.velocity = ctx.LockedAngle.ToRotationVector2() * difficult
                    * (phase == 1 ? ProphetDirector.AltChargeSpeedP1 : ProphetDirector.AltChargeSpeedP2) * ProphetDirector.AltChargeSpeedBase;
                ctx.CrestPulse = 0.7f;
                SageVfx.Cue("RuneDash", npc.Center, 1.1f, 0.85f, 3);
                MarkNetUpdate(ctx);
            }

            if (Charging()) {
                npc.velocity *= ProphetDirector.AltChargeDrag;
                FaceTo(ctx, ctx.LockedAngle);
                ctx.WingSpread = -0.8f;
                ctx.BodyGlow = 0.3f;
                ctx.Owner.KeepDashTrail();
            }
            else {
                npc.velocity *= ProphetDirector.AltBrakeDrag;
            }
        }
    }
}
