using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer.States
{
    /// <summary>
    /// P3延迟核弹双圈(替换原裂隙斩):悬至侧上方蓄力投掷一颗2.5秒引信核弹,引爆后炸出外16/内15两圈紫菱虚空弹
    /// 公平阀:投掷前30帧聚能预告 + 核弹落地倒计时收缩环 + 内外圈速差错角分层
    /// </summary>
    [VaultState((int)VDStateIndex.RiftCut, typeof(VDStateContext))]
    public class VDRiftCutState : VDStateBase
    {
        public override string StateName => "RiftCut";
        public override VDStateIndex StateIndex => VDStateIndex.RiftCut;
        public override Vector2 AnchorFor(VDStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * VDDirector.RiftHoverOffset.X, VDDirector.RiftHoverOffset.Y);

        private enum Beat { Position, Windup, Wait }
        private Beat beat;
        private bool nukeThrown;

        public override void OnEnter(VDStateContext ctx) {
            base.OnEnter(ctx);
            beat = Beat.Position;
            nukeThrown = false;
        }

        public override IVDState OnUpdate(VDStateContext ctx) {
            Timer++;
            NPC npc = ctx.Npc;
            Vector2 hover = new Vector2(ctx.SideDir * VDDirector.RiftHoverOffset.X, VDDirector.RiftHoverOffset.Y);

            switch (beat) {
                case Beat.Position:
                    DeclareHoverTo(ctx, ctx.Target.Center + hover, 22f, 0.12f, 120f);
                    if (Timer >= 20 || (Timer > 6 && npc.Distance(ctx.Target.Center + hover) < 90f)) {
                        SwitchBeat(Beat.Windup);
                        MarkNetUpdate(ctx);
                    }
                    break;
                case Beat.Windup: {
                    DeclareHoldRelative(ctx, hover, 0.1f, 0.3f, 30f);
                    float p = MathHelper.Clamp(Timer / (float)VDDirector.NukeBurstWindup, 0f, 1f);
                    ctx.CoreGlow = Math.Max(ctx.CoreGlow, 0.35f + 0.65f * p);
                    ctx.WingPulse = Math.Max(ctx.WingPulse, p);
                    ctx.RimCharge = p;
                    ctx.RimColorTarget = VDVfx.VoidPink;
                    ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.25f * p);
                    if (Timer == 1) {
                        VDVfx.Sound("VoidAnticipation", 0.85f, ctx.Owner.CorePos, 3, 1f);
                    }
                    if (Timer % 2 == 0) {
                        ConvergeSparks(ctx, VDVfx.VoidPurple, 110f, 240f, 0.1f);
                    }
                    if (Timer >= VDDirector.NukeBurstWindup) {
                        ThrowNuke(ctx);
                        SwitchBeat(Beat.Wait);
                        MarkNetUpdate(ctx);
                    }
                    break;
                }
                default: {
                    DeclareHoldRelative(ctx, hover, 0.08f, 0.25f, 28f);
                    if (Timer >= VDDirector.NukeBurstFuse + VDDirector.NukeBurstTail) {
                        return EndAttack(ctx);
                    }
                    break;
                }
            }
            return null;
        }

        /// <summary>向玩家预判点抛出延迟核弹:初速按距离反推阻尼行程,使其悬停于玩家附近倒数引爆</summary>
        private void ThrowNuke(VDStateContext ctx) {
            if (nukeThrown) {
                return;
            }
            nukeThrown = true;
            Vector2 core = ctx.Owner.CorePos;
            Vector2 aimTarget = PredictTarget(ctx, 12f);
            Vector2 delta = aimTarget - core;
            Vector2 dir = delta.SafeNormalize(Vector2.UnitY);
            float throwSpeed = MathHelper.Clamp(delta.Length() * (1f - VDDirector.NukeBurstDrag), VDDirector.NukeBurstThrowMin, VDDirector.NukeBurstThrowMax);

            MuzzleCue(ctx, dir, 6f, "VoidAttack", 0.78f, 1.05f);
            VDVfx.Shake(ctx.Npc.Center, 5f, 2200f);
            Shoot<VDVoidNuke>(ctx, core, dir * throwSpeed, VDDirector.DmgNuke, ctx.Npc.target, VDDirector.NukeBurstRadius, VDVoidNuke.ModeRingBurst);
        }

        private void SwitchBeat(Beat next) {
            beat = next;
            ResetTimer();
        }
    }
}
