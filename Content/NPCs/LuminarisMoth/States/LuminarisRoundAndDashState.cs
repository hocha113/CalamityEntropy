using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>绕场直冲:拉开至 700px 绕扫 6~10 rad,50 帧锁定穿场中心后直线冲穿</summary>
    [VaultState((int)LuminarisStateIndex.RoundAndDash, typeof(LuminarisStateContext))]
    public class LuminarisRoundAndDashState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.RoundAndDash;

        private bool launchCued;

        public override void OnEnter(LuminarisStateContext ctx) {
            base.OnEnter(ctx);
            launchCued = false;
        }

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            int c = ctx.Countdown;

            if (c > LuminarisDirector.RoundAndDashBodyGate) {
                npc.velocity *= 0;
                npc.rotation = 0;
                ctx.AfterImageTime = LuminarisDirector.AfterImageFrames;

                if (c == LuminarisDirector.RoundAndDashFrames) {
                    ctx.Vec1 = npc.Center;
                    ctx.Vec2 = player.Center + (npc.Center - player.Center).SafeNormalize(Vector2.Zero) * LuminarisDirector.RoundAndDashRadius;
                }
                if (c > LuminarisDirector.RoundAndDashSwingFrame && c <= LuminarisDirector.RoundAndDashFrames) {
                    npc.Center = Vector2.Lerp(ctx.Vec1, ctx.Vec2,
                        CEUtils.GetRepeatedCosFromZeroToOne(1 - (c - LuminarisDirector.RoundAndDashSwingFrame) / LuminarisDirector.RoundAndDashSwingSpan, 1));
                }
                else {
                    if (c == LuminarisDirector.RoundAndDashSwingFrame) {
                        ctx.Num1 = LuminarisDirector.RoundAndDashRadius;
                        ctx.Num2 = (npc.Center - player.Center).ToRotation();
                        if (IsServer) {
                            ctx.Num3 = ctx.Num2 + Main.rand.NextFloat(LuminarisDirector.RoundAndDashSweepMin, LuminarisDirector.RoundAndDashSweepMax) * (Main.rand.NextBool() ? 1 : -1);
                            MarkNetUpdate(ctx);
                        }
                    }
                    if (c < LuminarisDirector.RoundAndDashTrailStartFrame && c > LuminarisDirector.RoundAndDashTrailEndFrame) {
                        ctx.MegaTrail = LuminarisDirector.RoundAndDashTrailStrength;
                    }
                    if (!launchCued && c <= LuminarisDirector.RoundAndDashLaunchFrame) {
                        launchCued = true;
                        if (!CountdownCuePassed(c, LuminarisDirector.RoundAndDashLaunchFrame)) {
                            if (!Main.dedServ) {
                                CalamityEntropy.FlashEffectStrength = LuminarisDirector.RoundAndDashLaunchFlash;
                            }
                            CEUtils.PlaySound("flamethrower end", 1, npc.Center);
                            ctx.Vec2 = player.Center;
                            ctx.Trail.Clear();
                            ctx.Trail.Add(npc.Center);
                        }
                    }
                    if (c > LuminarisDirector.RoundAndDashLaunchFrame) {
                        float p = Utils.Remap(c, LuminarisDirector.RoundAndDashSwingFrame, LuminarisDirector.RoundAndDashLaunchFrame, 0, 1);
                        float r = float.Lerp(ctx.Num2, ctx.Num3, CEUtils.GetRepeatedCosFromZeroToOne(p, 1));
                        npc.Center = player.Center + r.ToRotationVector2() * ctx.Num1;
                    }
                    if (c < LuminarisDirector.RoundAndDashLaunchFrame) {
                        //半径从 +700 穿至 -700 直线横穿中心
                        float r = ctx.Num3;
                        float p = Utils.Remap(c, LuminarisDirector.RoundAndDashCrossSpanFrame, 0, 0, 1);
                        ctx.Num1 = float.Lerp(LuminarisDirector.RoundAndDashRadius, -LuminarisDirector.RoundAndDashRadius, CEUtils.GetRepeatedCosFromZeroToOne(p, 1));
                        npc.Center = ctx.Vec2 + r.ToRotationVector2() * ctx.Num1;
                    }
                    npc.rotation = (npc.Center - ctx.OldPos).ToRotation() + MathHelper.PiOver2;
                }
            }

            return Tick(ctx, c);
        }
    }
}
