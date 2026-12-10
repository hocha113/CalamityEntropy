using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Projectiles.LuminarisShoots;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>高空横移弹雨:悬停入位后于 220 帧震地散射,随后余弦横移并从两侧射星弹</summary>
    [VaultState((int)LuminarisStateIndex.AboveMovingShooting, typeof(LuminarisStateContext))]
    public class LuminarisAboveMovingShootingState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.AboveMovingShooting;

        private bool slamCued;

        public override void OnEnter(LuminarisStateContext ctx) {
            base.OnEnter(ctx);
            slamCued = false;
        }

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;
            int c = ctx.Countdown;

            npc.rotation = 0;
            npc.velocity *= 0;
            ctx.AfterImageTime = LuminarisDirector.AfterImageFrames;

            if (c <= LuminarisDirector.AboveMovingGateFrame) {
                if (c > LuminarisDirector.AboveMovingStage1Frame) {
                    if (c == LuminarisDirector.AboveMovingGateFrame) {
                        if (IsServer) {
                            ctx.Num3 = Main.rand.NextBool() ? -1 : 1;
                            MarkNetUpdate(ctx);
                        }
                        ctx.Vec1 = npc.Center;
                    }
                    npc.Center = Vector2.Lerp(ctx.Vec1,
                        player.Center + new Vector2(LuminarisDirector.AboveMovingStage1X * Math.Sign(npc.Center.X - player.Center.X), LuminarisDirector.AboveMovingStage1Y),
                        CEUtils.GetRepeatedCosFromZeroToOne(1 - (c - LuminarisDirector.AboveMovingStage1Frame) / LuminarisDirector.AboveMovingStage1Span, 1));
                }
                else if (c > LuminarisDirector.AboveMovingStage2Frame) {
                    if (c == LuminarisDirector.AboveMovingStage1Frame) {
                        ctx.Vec1 = npc.Center;
                    }
                    npc.Center = Vector2.Lerp(ctx.Vec1,
                        player.Center + new Vector2(0, LuminarisDirector.AboveMovingStage2Y),
                        CEUtils.GetRepeatedCosFromZeroToOne(1 - (c - LuminarisDirector.AboveMovingStage2Frame) / LuminarisDirector.AboveMovingStage2Span, 1));
                }
                if (c < LuminarisDirector.AboveMovingStage2Frame) {
                    float f = c < LuminarisDirector.AboveMovingRampFrame ? 1 : 1 - ((c - LuminarisDirector.AboveMovingRampFrame) / LuminarisDirector.AboveMovingRampSpan);
                    npc.Center = new Vector2(
                        player.Center.X + (float)Math.Cos(c * LuminarisDirector.AboveMovingSwayFreq) * LuminarisDirector.AboveMovingSwayAmp * f,
                        npc.Center.Y + ((player.Center.Y - LuminarisDirector.AboveMovingHoverAbove) - npc.Center.Y) * LuminarisDirector.AboveMovingHoverLerp);
                    npc.rotation = (npc.Center - ctx.OldPos).X * LuminarisDirector.AboveMovingTiltFactor;
                    if (c < LuminarisDirector.AboveMovingShootStartFrame) {
                        int interval = (int)(LuminarisDirector.AboveMovingShootIntervalBase / enrange);
                        if (c % interval == 0) {
                            //左右横扫星弹 + 正下方星弹(ai0 方向,ai1 重力,ai2 延迟)
                            Shoot<LuminarisAstralShoot>(ctx, player.Center + new Vector2(-LuminarisDirector.AboveMovingSideOffsetX, LuminarisDirector.AboveMovingSideOffsetY),
                                Vector2.UnitX * LuminarisDirector.AboveMovingSideSpeed * enrange, 1,
                                Vector2.UnitY.ToRotation(), LuminarisDirector.AboveMovingSideGravity * enrange, LuminarisDirector.AboveMovingGravityDelay);
                            Shoot<LuminarisAstralShoot>(ctx, player.Center + new Vector2(LuminarisDirector.AboveMovingSideOffsetX, LuminarisDirector.AboveMovingSideOffsetY),
                                Vector2.UnitX * -LuminarisDirector.AboveMovingSideSpeed * enrange, 1,
                                Vector2.UnitY.ToRotation(), LuminarisDirector.AboveMovingSideGravity * enrange, LuminarisDirector.AboveMovingGravityDelay);
                            Shoot<LuminarisAstralShoot>(ctx, npc.Center,
                                Vector2.UnitY * LuminarisDirector.AboveMovingDownSpeed * enrange, 1,
                                (-Vector2.UnitY).ToRotation(), LuminarisDirector.AboveMovingDownGravity * enrange, LuminarisDirector.AboveMovingGravityDelay);
                            if (!Main.dedServ) {
                                //竖直预告线
                                PRTLoader.NewParticle<PRT_HadLine>(
                                    player.Center + player.velocity + new Vector2((float)Math.Cos((c - interval * 1) * LuminarisDirector.AboveMovingSwayFreq) * LuminarisDirector.AboveMovingSwayAmp, LuminarisDirector.AboveMovingPreviewOffsetY),
                                    Vector2.Zero, Color.LightBlue * LuminarisDirector.AboveMovingPreviewAlpha, 1)
                                    .Configure(1, true, PRTDrawModeEnum.AdditiveBlend, MathHelper.PiOver2);
                            }
                        }
                    }
                }
                if (!slamCued && c <= LuminarisDirector.AboveMovingStage2Frame) {
                    slamCued = true;
                    if (!CountdownCuePassed(c, LuminarisDirector.AboveMovingStage2Frame)) {
                        if (!Main.dedServ) {
                            ScreenShaker.AddShake(new ScreenShaker.ScreenShake(Vector2.Zero,
                                Utils.Remap(Main.LocalPlayer.Distance(npc.Center), LuminarisDirector.AboveMovingSlamShakeFar, LuminarisDirector.AboveMovingSlamShakeNear, 0f, LuminarisDirector.AboveMovingSlamShakeAmp)));
                            CalamityEntropy.FlashEffectStrength = LuminarisDirector.AboveMovingSlamFlash;
                        }
                        CEUtils.PlaySound("ksLand", LuminarisDirector.AboveMovingSlamPitch, npc.Center);
                        if (IsServer) {
                            for (int i = 0; i < LuminarisDirector.AboveMovingSlamShots; i++) {
                                Shoot<LuminarisAstralShoot>(ctx, npc.Center,
                                    new Vector2(LuminarisDirector.AboveMovingSlamSpeedX * (Main.rand.NextBool() ? 1 : -1), LuminarisDirector.AboveMovingSlamSpeedY).RotatedByRandom(LuminarisDirector.AboveMovingSlamScatter) * enrange,
                                    1, Vector2.UnitY.ToRotation(), LuminarisDirector.AboveMovingSlamGravity * enrange, LuminarisDirector.AboveMovingSlamGravityDelay);
                            }
                        }
                    }
                }
            }

            return Tick(ctx, c);
        }
    }
}
