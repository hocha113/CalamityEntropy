using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>先知 3 号双层符文洪流:闪到玩家前进方向,一次铺满外层扇面,再用半整数层号补一层更慢的内插层</summary>
    [VaultState((int)SageStateIndex.RuneTorrentFan, typeof(SageStateContext))]
    public class SageRuneTorrentFanState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.RuneTorrentFan;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneTorrentFan);
        protected override int TailFrom(SageStateContext ctx) => ProphetDirector.TorrentFanFireBeat;

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = Difficult(ctx);
            int phase = ctx.Phase;
            FaceTo(ctx, (target.Center - npc.Center).ToRotation());
            ctx.CastGlow = SageDirector.Progress(Timer, Duration - ProphetDirector.TorrentFanBlinkBeat, ProphetDirector.TorrentFanBlinkBeat - ProphetDirector.TorrentFanFireBeat);

            if (OnCd(ProphetDirector.TorrentFanBlinkBeat)) {
                CrystalCue(npc);
                Teleport(ctx, target.Center + target.velocity.SafeNormalize(CEUtils.randomRot().ToRotationVector2())
                    * ProphetDirector.TorrentFanBlinkRadius / difficult);
            }
            if (!OnCd(ProphetDirector.TorrentFanFireBeat)) {
                return;
            }
            ctx.CrestPulse = 1f;
            ctx.WingSpread = 1f;
            Vector2 aim = (target.Center - npc.Center).normalize();
            float spread = phase == 1 ? ProphetDirector.TorrentFanSpreadP1 : ProphetDirector.TorrentFanSpreadP2;
            int layers = phase == 1 ? ProphetDirector.TorrentFanLayersP1 : ProphetDirector.TorrentFanLayersP2;
            float halfLayers = phase == 1 ? ProphetDirector.TorrentFanHalfLayersP1 : ProphetDirector.TorrentFanHalfLayersP2;
            float outer = difficult * ProphetDirector.TorrentFanSpeedOuter;
            float inner = difficult * ProphetDirector.TorrentFanSpeedInner;
            float sideMax = ProphetDirector.TorrentFanMaxSpeedSide * difficult;

            //外层:正中那一发 ai0 是 6,两侧是 5
            for (int i = 0; i <= layers; i++) {
                if (i == 0) {
                    Fire<SageRuneTorrent>(ctx, npc.Center, aim * outer, ProphetDirector.TorrentFanMaxSpeedCenter * difficult, ProphetDirector.TorrentFanAi1);
                    continue;
                }
                Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(i * spread) * outer, sideMax, ProphetDirector.TorrentFanAi1);
                Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(-i * spread) * outer, sideMax, ProphetDirector.TorrentFanAi1);
            }
            //内插层填在外层的缝里,飞得更慢
            for (float i = 0.5f; i <= halfLayers; i++) {
                Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(i * spread) * inner, sideMax, ProphetDirector.TorrentFanAi1);
                Fire<SageRuneTorrent>(ctx, npc.Center, aim.RotatedBy(-i * spread) * inner, sideMax, ProphetDirector.TorrentFanAi1);
            }
        }
    }
}
