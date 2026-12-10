using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>闪现符文弹(75帧内在25-40格环带连闪16/20次并吐慢速符文洪流,仅服务端随机落点)</summary>
    [VaultState((int)SageStateIndex.RuneDagger, typeof(SageStateContext))]
    public class SageBlinkTorrentState : SageStateBase
    {
        public override SageStateIndex StateIndex => SageStateIndex.RuneDagger;

        private static int Count(int phase) => phase >= 2 ? SageDirector.BlinkCountP2 : SageDirector.BlinkCountP1;

        protected override IVaultState<SageStateContext> Run(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            Direct(ctx);
            npc.velocity *= 0.8f;
            FaceTo(ctx, (target.Center - npc.Center).ToRotation());
            bool active = Timer < SageDirector.BlinkFrames;
            ctx.CastGlow = active ? 0.8f : 0f;
            ctx.WingSpread = active ? 0.8f : 0f;

            int count = Count(ctx.Phase);
            for (int k = 0; k < count; k++) {
                if (At((int)MathF.Round(k * SageDirector.BlinkFrames / (float)count))) {
                    Blink(ctx, k);
                }
            }
            return Timer >= SageDirector.BlinkFrames + SageDirector.BlinkTail ? EndAttack(ctx) : null;
        }

        private static void Blink(SageStateContext ctx, int k) {
            ctx.CrestPulse = 0.5f;
            SageVfx.Cue("crystalsound" + (k % 3 + 1), ctx.Npc.Center, 1.2f, 0.6f, 4);
            if (!IsServer) {
                return;
            }
            Player target = ctx.Target;
            float radius = Main.rand.NextFloat(SageDirector.BlinkRadiusMin, SageDirector.BlinkRadiusMax);
            Vector2 pos = target.Center + Main.rand.NextVector2Unit() * radius;
            ctx.Owner.TeleportTo(pos);
            Vector2 aim = (target.Center - pos).SafeNormalize(Vector2.UnitY);
            Shoot<SageRuneTorrent>(ctx, pos, aim * SageDirector.BlinkTorrentSpeed, SageDirector.DmgProj, SageDirector.BlinkTorrentMaxSpeed, 1f);
        }
    }
}
