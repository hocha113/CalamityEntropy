using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>四排符文弹(每轮对扇形各方向隔5帧连珠4发,二阶段闪现与开火错开)</summary>
    [VaultState((int)SageStateIndex.RuneVolley, typeof(SageStateContext))]
    public class SageRuneVolleyState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.RuneVolley;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneVolley);
        protected override int TailFrom(SageStateContext ctx)
            => ProphetDirector.VolleyActiveUntil - (SageDirector.VolleyStreamShots - 1) * SageDirector.VolleyStreamGap; //含末轮连珠15帧

        private Vector2 streamAim; //仅服务端锁定连珠方向

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = Difficult(ctx);
            int phase = ctx.Phase;
            int cd = Cd;

            npc.velocity *= ProphetDirector.VolleyDrag;
            npc.velocity += (npc.Center - target.Center).normalize().RotatedBy(MathHelper.PiOver2)
                * (npc.Center.X < target.Center.X ? ProphetDirector.VolleyOrbitAccel : -ProphetDirector.VolleyOrbitAccel);
            FaceTo(ctx, (target.Center - npc.Center).ToRotation());
            ctx.WingSpread = 0.3f;

            int blinkPeriod = phase == 1 ? ProphetDirector.VolleyBlinkPeriodP1 : ProphetDirector.VolleyBlinkPeriodP2;
            if (cd >= ProphetDirector.VolleyActiveUntil && cd % blinkPeriod == 0) {
                Teleport(ctx, target.Center + target.velocity.SafeNormalize(CEUtils.randomRot().ToRotationVector2())
                    * ProphetDirector.VolleyBlinkRadius / difficult);
            }

            int firePeriod = phase == 1 ? ProphetDirector.VolleyFirePeriodP1 : ProphetDirector.VolleyFirePeriodP2;
            int firePhase = phase == 1 ? ProphetDirector.VolleyFirePhaseP1 : ProphetDirector.VolleyFirePhaseP2;
            for (int shot = 0; shot < SageDirector.VolleyStreamShots; shot++) {
                int beat = cd + shot * SageDirector.VolleyStreamGap;
                if (beat < ProphetDirector.VolleyActiveUntil || beat % firePeriod != firePhase) {
                    continue;
                }
                if (shot == 0) {
                    CrystalCue(npc);
                    ctx.CrestPulse = 0.6f;
                    streamAim = (target.Center - npc.Center).normalize();
                    npc.velocity += (npc.Center - target.Center).normalize() * ProphetDirector.VolleyRecoil;
                    MarkNetUpdate(ctx);
                }
                FireRow(ctx, streamAim, difficult, phase);
            }
        }

        /// <summary>发射一排扇形洪流(含中弹共 layers+1 方向)</summary>
        private static void FireRow(SageStateContext ctx, Vector2 aim, float difficult, int phase) {
            if (!IsServer) {
                return;
            }
            Vector2 from = ctx.Npc.Center;
            float spread = phase == 1 ? ProphetDirector.VolleySpreadP1 : ProphetDirector.VolleySpreadP2;
            int layers = phase == 1 ? ProphetDirector.VolleyLayersP1 : ProphetDirector.VolleyLayersP2;
            float maxSpeed = ProphetDirector.VolleyTorrentMaxSpeed * difficult;
            for (int i = 0; i <= layers; i++) {
                if (i == 0) {
                    Fire<SageRuneTorrent>(ctx, from, aim * difficult, maxSpeed, ProphetDirector.VolleyTorrentAi1);
                    continue;
                }
                Fire<SageRuneTorrent>(ctx, from, aim.RotatedBy(i * spread) * difficult, maxSpeed, ProphetDirector.VolleyTorrentAi1);
                Fire<SageRuneTorrent>(ctx, from, aim.RotatedBy(-i * spread) * difficult, maxSpeed, ProphetDirector.VolleyTorrentAi1);
            }
        }
    }
}
