using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 辉星爆发:二阶段(奇点)化作带接触伤害的黑洞、三阶段原地发光,10秒内循环释放20发错位加速彩虹辉星
    /// 相邻两圈错半格留出穿行缝(离中心25格处约100px净距);黑洞变形前摇过半后才开接触判定
    /// </summary>
    [VaultState((int)VSlimeStateIndex.StarBurst, typeof(VSlimeStateContext))]
    public class VSlimeStarBurstState : VSlimeStateBase
    {
        private const int CloseFrames = VSlimeDirector.BurstMorph;
        private const float SpawnRing = 60f;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.StarBurst;
        public override int TimeoutFrames => 60 * 14;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, VSlimeDirector.PortalHeight * 1.3f);

        private static int Morph(int form) => form >= VSlimeForm.DeathStar ? 24 : VSlimeDirector.BurstMorph;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int form = ctx.Phase;
            bool deathStar = form >= VSlimeForm.DeathStar;
            int start = Morph(form);
            int late = VSlimeDirector.BurstIntervalLate(form);
            int earlyRings = VSlimeDirector.BurstHalf / VSlimeDirector.BurstIntervalEarly;
            int lateRings = VSlimeDirector.BurstHalf / late;
            int end = start + VSlimeDirector.BurstDuration + CloseFrames + 10;

            Direct(ctx);
            npc.velocity *= 0.85f;
            if (deathStar) {
                ctx.BodyGlow = 0.25f + 0.15f * MathF.Sin(Timer * 0.2f);
                ctx.Swell = 0.08f * VSlimeDirector.Progress(Timer, 0, start);
                ctx.SuppressHitSquash = Timer < start + VSlimeDirector.BurstDuration;
            }
            else {
                UpdateBlackHoleForm(ctx, start, end);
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

        /// <summary>二阶段化作带接触伤害的微型黑洞(前30帧缩胀变形,末30帧收回)</summary>
        private void UpdateBlackHoleForm(VSlimeStateContext ctx, int start, int end) {
            int closeFrom = end - CloseFrames;
            float grow = VSlimeDirector.EaseOut(VSlimeDirector.Progress(Timer, 0, start));
            float shrink = VSlimeDirector.EaseIn(VSlimeDirector.Progress(Timer, closeFrom, CloseFrames));
            bool hole = Timer >= start / 2 && Timer < closeFrom + CloseFrames / 2;
            float size = grow * (1f - shrink);
            ctx.Shape = hole ? VSlimeShape.MiniHole : VSlimeShape.Slime;
            ctx.FormRadius = VSlimeDirector.BurstHoleRadius * Math.Max(0.2f, size);
            ctx.RimGlow = 0.65f;
            ctx.SuppressHitSquash = true;

            if (!hole) {
                float squeeze = Timer < closeFrom ? grow : 1f - shrink;
                ctx.Squash = -0.4f * squeeze;
                ctx.Swell = -0.3f * squeeze;
                ctx.NoContact = true;
                return;
            }
            if (size > 0.6f) {
                ctx.HazardRadius = ctx.FormRadius * 0.85f;
                ctx.ContactBase = VSlimeDirector.DmgCollideHole;
                ctx.HitboxTarget = new Vector2(VSlimeDirector.BurstHoleRadius * 2f);
            }
            else {
                ctx.NoContact = true;
            }
            if (!Main.dedServ && Timer % 4 == 0) {
                VSlimeVfx.Converge(ctx.Npc.Center, ctx.FormRadius * 1.1f, ctx.FormRadius * 1.9f, DustID.GemAmethyst);
            }
            if (At(start / 2)) {
                ctx.Pulse = 0.85f;
                VSlimeVfx.VoidBurst(ctx.Npc.Center, 2.2f);
                VSlimeVfx.Cue("BlackholeSpawn", ctx.Npc.Center, 1.1f, 0.7f, 2);
            }
            if (At(closeFrom + CloseFrames / 2)) {
                ctx.Pulse = 0.7f;
                VSlimeVfx.VoidBurst(ctx.Npc.Center, 1.8f);
                VSlimeVfx.Cue("blackholeEnd", ctx.Npc.Center, 1.1f, 0.65f, 2);
            }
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
