using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>先知 4 号速射符文洪流:闪现后静等,先 6 帧一发的慢段,再 2 帧一发的快段;150 到 120 的空窗照原版保留</summary>
    [VaultState((int)SageStateIndex.RapidTorrent, typeof(SageStateContext))]
    public class SageRapidTorrentState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.RapidTorrent;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RapidTorrent);
        /// <summary>快段最后一发在倒计时 82</summary>
        protected override int TailFrom(SageStateContext ctx) => FirstAbove(ProphetDirector.RapidWindowLow, ProphetDirector.RapidFastPeriod, 0);

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = Difficult(ctx);
            int phase = ctx.Phase;
            int cd = Cd;
            FaceTo(ctx, (target.Center - npc.Center).ToRotation());

            if (OnCd(ProphetDirector.RapidBlinkBeat)) {
                Teleport(ctx, target.Center + target.velocity.SafeNormalize(CEUtils.randomRot().ToRotationVector2())
                    * ProphetDirector.RapidBlinkRadius / difficult);
                npc.velocity = (target.Center - npc.Center).normalize() * ProphetDirector.RapidLaunchSpeed;
            }
            if (cd <= ProphetDirector.RapidWindowLow) {
                return;
            }
            float maxSpeed = ProphetDirector.RapidMaxSpeed * difficult;
            if (cd < ProphetDirector.RapidFastBelow) {
                ctx.CastGlow = 1f;
                if (cd % ProphetDirector.RapidFastSoundPeriod == 0) {
                    CEUtils.PlaySound("crystalsound" + Main.rand.Next(1, 3), Main.rand.NextFloat(0.7f, 1.3f), npc.Center);
                }
                if (IsServer && cd % ProphetDirector.RapidFastPeriod == 0) {
                    float scatter = phase == 1 ? ProphetDirector.RapidFastScatterP1 : ProphetDirector.RapidFastScatterP2;
                    Fire<SageRuneTorrent>(ctx, npc.Center, (target.Center - npc.Center).normalize().RotatedByRandom(scatter) * difficult * ProphetDirector.RapidFastSpeed, maxSpeed);
                }
            }
            else if (cd < ProphetDirector.RapidSlowBelow) {
                ctx.CastGlow = 0.6f;
                if (cd % ProphetDirector.RapidSlowPeriod == 0) {
                    CEUtils.PlaySound("crystalsound" + Main.rand.Next(1, 3), Main.rand.NextFloat(0.7f, 1.3f), npc.Center);
                    if (IsServer) {
                        float scatter = phase == 1 ? ProphetDirector.RapidSlowScatterP1 : ProphetDirector.RapidSlowScatterP2;
                        Fire<SageRuneTorrent>(ctx, npc.Center, (target.Center - npc.Center).normalize().RotatedByRandom(scatter) * difficult * ProphetDirector.RapidSlowSpeed, maxSpeed);
                    }
                }
            }
        }
    }
}
