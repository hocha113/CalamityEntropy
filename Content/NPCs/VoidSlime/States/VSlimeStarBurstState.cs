using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 辉星爆发:二阶段缩进星门静止不动,三阶段的死兆星原地发光;10 秒里一圈一圈向四周放 20 发彩虹辉星
    /// 前 5 秒每 30 帧一圈,后 5 秒每 20 帧一圈(三阶段每 15 帧);辉星出手后慢慢加速
    /// 公平阀:相邻两圈错开半个间隔,站位上永远有缝;离门 25 格处相邻两颗星之间约 125 像素,扣掉星体还剩约 100;最密时圈与圈的径向间距约 100 像素
    /// </summary>
    [VaultState((int)VSlimeStateIndex.StarBurst, typeof(VSlimeStateContext))]
    public class VSlimeStarBurstState : VSlimeStateBase
    {
        private const int CloseFrames = 20;
        private const float SpawnRing = 60f;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.StarBurst;
        public override int TimeoutFrames => 60 * 14;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, VSlimeDirector.PortalHeight * 1.3f);

        private static int Morph(int form) => form >= VSlimeForm.DeathStar ? 24 : VSlimeDirector.PortalMorph;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int form = ctx.Phase;
            bool deathStar = form >= VSlimeForm.DeathStar;
            int start = Morph(form);
            int late = VSlimeDirector.BurstIntervalLate(form);
            int earlyRings = VSlimeDirector.BurstHalf / VSlimeDirector.BurstIntervalEarly;
            int lateRings = VSlimeDirector.BurstHalf / late;
            int end = start + VSlimeDirector.BurstDuration + 40;

            Direct(ctx);
            npc.velocity *= 0.85f;
            if (deathStar) {
                ctx.BodyGlow = 0.25f + 0.15f * MathF.Sin(Timer * 0.2f);
                ctx.Swell = 0.08f * VSlimeDirector.Progress(Timer, 0, start);
            }
            else {
                VSlimeStarRainState.PortalForm(ctx, Timer, start, end, CloseFrames);
            }

            int ring = Every(start, VSlimeDirector.BurstIntervalEarly, earlyRings);
            if (ring < 0) {
                int k = Every(start + VSlimeDirector.BurstHalf, late, lateRings);
                ring = k >= 0 ? earlyRings + k : -1;
            }
            if (ring >= 0) {
                FireRing(ctx, ring);
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        private static void FireRing(VSlimeStateContext ctx, int ring) {
            NPC npc = ctx.Npc;
            ctx.Pulse = Math.Max(ctx.Pulse, 0.35f);
            ctx.Owner.KickSpring(0.06f);
            VSlimeVfx.Cue("soulshine", npc.Center, 1.2f + (ring % 5) * 0.08f, 0.4f, 4);
            if (!IsServer) {
                return;
            }
            int n = VSlimeDirector.BurstCount;
            float offset = ring * MathHelper.Pi / n + ring * 0.05f;
            for (int i = 0; i < n; i++) {
                Vector2 dir = (offset + MathHelper.TwoPi * i / n).ToRotationVector2();
                Shoot<VSlimeStar>(ctx, npc.Center + dir * SpawnRing, dir * VSlimeDirector.BurstSpeed, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst,
                    VSlimeDirector.BurstAccel, VSlimeDirector.BurstMaxSpeed);
            }
        }
    }
}
