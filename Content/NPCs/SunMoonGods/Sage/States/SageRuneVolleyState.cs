using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>先知 0 号四轮符文弹:侧向绕行,定期闪到玩家前进方向远处,再朝玩家打一把扇形洪流并后坐;二阶段闪现与开火周期故意错开</summary>
    [VaultState((int)SageStateIndex.RuneVolley, typeof(SageStateContext))]
    public class SageRuneVolleyState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.RuneVolley;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneVolley);
        protected override int TailFrom(SageStateContext ctx) => ProphetDirector.VolleyActiveUntil;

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
            if (cd >= ProphetDirector.VolleyActiveUntil && cd % firePeriod == firePhase) {
                CrystalCue(npc);
                ctx.CrestPulse = 0.6f;
                Vector2 aim = (target.Center - npc.Center).normalize();
                float spread = phase == 1 ? ProphetDirector.VolleySpreadP1 : ProphetDirector.VolleySpreadP2;
                int layers = phase == 1 ? ProphetDirector.VolleyLayersP1 : ProphetDirector.VolleyLayersP2;
                float maxSpeed = ProphetDirector.VolleyTorrentMaxSpeed * difficult;
                //判定是 <=,含正中那一发共 layers + 1 层
                for (int i = 0; i <= layers; i++) {
                    if (i == 0) {
                        Fire<SageRuneTorrent>(ctx, npc.Center, aim * difficult, maxSpeed, ProphetDirector.VolleyTorrentAi1);
                        continue;
                    }
                    Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(i * spread) * difficult, maxSpeed, ProphetDirector.VolleyTorrentAi1);
                    Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(-i * spread) * difficult, maxSpeed, ProphetDirector.VolleyTorrentAi1);
                }
                npc.velocity += (npc.Center - target.Center).normalize() * ProphetDirector.VolleyRecoil;
                MarkNetUpdate(ctx);
            }
        }
    }
}
