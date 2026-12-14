using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer.States
{
    /// <summary>
    /// 导弹连射(替换原收缩环门):悬在玩家侧上方,前摇预警后以每秒6发的速度持续3秒倾泻追踪导弹(共18发)
    /// 左右翼挂架交替外张射出,飞出8格后再转头短窗追踪,避免贴脸直塞并保持清晰弹道可读性
    /// </summary>
    [VaultState((int)VDStateIndex.ClosingGates, typeof(VDStateContext))]
    public class VDClosingGatesState : VDStateBase
    {
        public override string StateName => "ClosingGates";
        public override VDStateIndex StateIndex => VDStateIndex.ClosingGates;
        public override Vector2 AnchorFor(VDStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * VDDirector.BarrageHoverOffset.X, VDDirector.BarrageHoverOffset.Y);

        private enum Beat { Windup, Fire, Tail }
        private Beat beat;
        private int lastShotIndex;

        public override void OnEnter(VDStateContext ctx) {
            base.OnEnter(ctx);
            beat = Beat.Windup;
            lastShotIndex = -1;
        }

        public override IVDState OnUpdate(VDStateContext ctx) {
            Timer++;
            Vector2 hover = new Vector2(ctx.SideDir * VDDirector.BarrageHoverOffset.X, VDDirector.BarrageHoverOffset.Y);
            DeclareHoldRelative(ctx, hover, 0.08f, 0.25f, 30f);

            switch (beat) {
                case Beat.Windup: {
                    float p = MathHelper.Clamp(Timer / (float)VDDirector.BarrageWindup, 0f, 1f);
                    ctx.CoreGlow = Math.Max(ctx.CoreGlow, p);
                    ctx.WingPulse = Math.Max(ctx.WingPulse, p);
                    ctx.RimCharge = p;
                    if (Timer == 1) {
                        VDVfx.Sound("VoidAnticipation", 1.15f, ctx.Owner.CorePos, 3, 0.9f);
                    }
                    if (Timer % 3 == 0) {
                        ConvergeSparks(ctx, VDVfx.VoidPink, 100f, 220f, 0.1f);
                    }
                    if (Timer >= VDDirector.BarrageWindup - 16) {
                        ctx.AimLineDir = (ctx.Target.Center - ctx.Owner.CorePos).SafeNormalize(Vector2.UnitY);
                        ctx.AimLineStrength = MathHelper.Clamp((Timer - (VDDirector.BarrageWindup - 16)) / 16f, 0f, 0.85f);
                        ctx.AimLineColor = VDVfx.VoidPink;
                    }
                    if (Timer >= VDDirector.BarrageWindup) {
                        SwitchBeat(Beat.Fire);
                        MarkNetUpdate(ctx);
                    }
                    break;
                }
                case Beat.Fire: {
                    ctx.CoreGlow = Math.Max(ctx.CoreGlow, 0.85f);
                    ctx.RimCharge = 0.75f;
                    int wantedShot = Math.Min((Timer - 1) / VDDirector.BarrageInterval, VDDirector.BarrageCount - 1);
                    if (Timer >= 1 && wantedShot > lastShotIndex) {
                        lastShotIndex = wantedShot;
                        FireMissile(ctx, wantedShot);
                    }
                    if (Timer >= VDDirector.BarrageDuration) {
                        SwitchBeat(Beat.Tail);
                        MarkNetUpdate(ctx);
                    }
                    break;
                }
                default: {
                    if (Timer >= VDDirector.BarrageTail) {
                        return EndAttack(ctx);
                    }
                    break;
                }
            }
            return null;
        }

        /// <summary>左右翼挂架交替发弹:微幅外张初速,由导弹飞出8格后统一转头追击</summary>
        private static void FireMissile(VDStateContext ctx, int shotIndex) {
            Vector2 core = ctx.Owner.CorePos;
            Vector2 toTarget = (ctx.Target.Center - core).SafeNormalize(Vector2.UnitY);
            float side = (shotIndex % 2 == 0) ? 1f : -1f;
            Vector2 perp = toTarget.RotatedBy(MathHelper.PiOver2) * side;
            Vector2 launchDir = toTarget.RotatedBy(side * VDDirector.BarrageFlareRad);
            Vector2 spawnPos = core + perp * VDDirector.BarragePodOffset;

            ctx.Npc.velocity -= toTarget * 1.1f;
            ctx.WingPulse = 1f;
            ctx.CoreGlow = 1f;
            ctx.RimFlash = Math.Max(ctx.RimFlash, 0.5f);

            if (!Main.dedServ) {
                float pitch = shotIndex % 2 == 0 ? 1.05f : 1.18f;
                VDVfx.Sound("CruiserSpit2", pitch, spawnPos, 6, 0.55f);
                for (int i = 0; i < 4; i++) {
                    Vector2 v = launchDir.RotatedBy(Main.rand.NextFloat(-0.45f, 0.45f)) * Main.rand.NextFloat(3f, 8f);
                    VDVfx.Spark(spawnPos, v, VDVfx.VoidPink, Main.rand.NextFloat(0.45f, 0.8f), 1f, 16, gravity: true);
                }
            }

            Shoot<VDHomingMissile>(ctx, spawnPos, launchDir * VDDirector.BarrageMissileSpeed, VDDirector.DmgMissile, ctx.Npc.target);
        }

        private void SwitchBeat(Beat next) {
            beat = next;
            ResetTimer();
        }
    }
}
