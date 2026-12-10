using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>异形符文冲锋(布8个45°等距绕身符文后三次直线冲锋,起冲前星光收拢作起手提示)</summary>
    [VaultState((int)SageStateIndex.AltRuneCharge, typeof(SageStateContext))]
    public class SageAltRuneChargeState : SageKitState
    {
        private static readonly int[] Beats = { ProphetDirector.AltChargeBeatA, ProphetDirector.AltChargeBeatB, ProphetDirector.AltChargeBeatC };

        public override SageStateIndex StateIndex => SageStateIndex.AltRuneCharge;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.AltRuneCharge);
        protected override int TailFrom(SageStateContext ctx) => ProphetDirector.AltChargeBeatC - (int)ProphetDirector.AltChargeFrames; //末冲在倒计时8结束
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
                    int count = SageDirector.AltRuneCount;
                    for (int i = 0; i < count; i++) {
                        Fire<SageRuneAlt>(ctx, npc.Center, Vector2.Zero, npc.whoAmI, r + MathHelper.TwoPi * i / count,
                            Main.rand.Next(ProphetDirector.OrbRuneVariantMin, ProphetDirector.OrbRuneVariantMax));
                    }
                }
            }

            foreach (int beat in Beats) {
                GatherBefore(ctx, beat);
                if (!OnCd(beat)) {
                    continue;
                }
                //锁向定速各端同算,由服务端同步覆盖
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
