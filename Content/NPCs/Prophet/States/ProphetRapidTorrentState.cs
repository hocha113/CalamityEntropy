using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.Projectiles.Prophet;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Prophet.States
{
    /// <summary>速射符文洪流(150-120空窗,119-100慢射,99-81快射)</summary>
    [VaultState((int)ProphetStateIndex.RapidTorrent, typeof(ProphetStateContext))]
    public class ProphetRapidTorrentState : ProphetStateBase
    {
        public override ProphetStateIndex StateIndex => ProphetStateIndex.RapidTorrent;

        protected override void RunAttack(ProphetStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = ctx.Difficult;
            int phase = ctx.Phase;
            int cd = ctx.Countdown;

            npc.rotation = (target.Center - npc.Center).ToRotation();

            if (cd == ProphetDirector.RapidBlinkBeat) {
                if (IsServer) {
                    Teleport(ctx, target.Center + target.velocity.SafeNormalize(CEUtils.randomRot().ToRotationVector2())
                        * ProphetDirector.RapidBlinkRadius / difficult);
                }
                //初速各端同算
                npc.velocity = (target.Center - npc.Center).normalize() * ProphetDirector.RapidLaunchSpeed;
            }

            if (cd <= ProphetDirector.RapidWindowLow) {
                return;
            }

            int damage = ProjDamage(ctx);
            if (cd < ProphetDirector.RapidFastBelow) {
                if (cd % ProphetDirector.RapidFastSoundPeriod == 0) {
                    CEUtils.PlaySound("crystalsound" + Main.rand.Next(1, 3), Main.rand.NextFloat(0.7f, 1.3f), npc.Center);
                }
                if (IsServer && cd % ProphetDirector.RapidFastPeriod == 0) {
                    float scatter = phase == 1 ? ProphetDirector.RapidFastScatterP1 : ProphetDirector.RapidFastScatterP2;
                    Shoot<RuneTorrent>(ctx, npc.Center,
                        (target.Center - npc.Center).normalize().RotatedByRandom(scatter) * difficult * ProphetDirector.RapidFastSpeed,
                        damage, 4, ProphetDirector.RapidMaxSpeed * difficult);
                }
            }
            else if (cd < ProphetDirector.RapidSlowBelow) {
                if (cd % ProphetDirector.RapidSlowPeriod == 0) {
                    CEUtils.PlaySound("crystalsound" + Main.rand.Next(1, 3), Main.rand.NextFloat(0.7f, 1.3f), npc.Center);
                    if (IsServer) {
                        float scatter = phase == 1 ? ProphetDirector.RapidSlowScatterP1 : ProphetDirector.RapidSlowScatterP2;
                        Shoot<RuneTorrent>(ctx, npc.Center,
                            (target.Center - npc.Center).normalize().RotatedByRandom(scatter) * difficult * ProphetDirector.RapidSlowSpeed,
                            damage, 4, ProphetDirector.RapidMaxSpeed * difficult);
                    }
                }
            }
        }
    }
}
