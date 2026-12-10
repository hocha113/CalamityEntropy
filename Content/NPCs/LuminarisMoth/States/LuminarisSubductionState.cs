using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>两轮抬升拱形俯冲后转为直接追撞</summary>
    [VaultState((int)LuminarisStateIndex.Subduction, typeof(LuminarisStateContext))]
    public class LuminarisSubductionState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.Subduction;

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;
            int c = ctx.Countdown;

            ctx.AfterImageTime = LuminarisDirector.AfterImageFrames;

            if (c == LuminarisDirector.SubductionFrames) {
                ctx.Vec1 = npc.Center;
                ctx.Vec2 = RisePoint(npc, player, enrange);
            }
            if (c > LuminarisDirector.SubductionRise1EndFrame) {
                ctx.Vec2 = RisePoint(npc, player, enrange);
                npc.Center = Vector2.Lerp(ctx.Vec1, ctx.Vec2,
                    CEUtils.GetRepeatedCosFromZeroToOne(Utils.Remap(c, LuminarisDirector.SubductionFrames, LuminarisDirector.SubductionRise1EndFrame, 0, 1), 1));
            }
            if (c == LuminarisDirector.SubductionRise1EndFrame) {
                ctx.Vec1 = npc.Center;
                ctx.Vec2 = MirrorPoint(npc, player);
            }
            npc.rotation = 0;
            if (c <= LuminarisDirector.SubductionRise1EndFrame && c >= LuminarisDirector.SubductionDive1EndFrame) {
                float p = 1 - (c - (float)LuminarisDirector.SubductionDive1EndFrame) / LuminarisDirector.SubductionDive1Span;
                npc.Center = Vector2.Lerp(ctx.Vec1, ctx.Vec2, CEUtils.GetRepeatedCosFromZeroToOne(p, 1)) + new Vector2(0, ArcOffset(p));
                npc.rotation = (npc.Center - ctx.OldPos).ToRotation() + MathHelper.PiOver2;
            }

            if (c <= LuminarisDirector.SubductionRound2Frame) {
                if (c == LuminarisDirector.SubductionRound2Frame) {
                    ctx.Vec1 = npc.Center;
                    ctx.Vec2 = RisePoint(npc, player, enrange);
                }
                if (c > LuminarisDirector.SubductionRise2EndFrame) {
                    ctx.Vec2 = RisePoint(npc, player, enrange);
                    npc.Center = Vector2.Lerp(ctx.Vec1, ctx.Vec2,
                        CEUtils.GetRepeatedCosFromZeroToOne(Utils.Remap(c, LuminarisDirector.SubductionRound2Frame, LuminarisDirector.SubductionRise2EndFrame, 0, 1), 1));
                }
                if (c == LuminarisDirector.SubductionRise2EndFrame) {
                    ctx.Vec1 = npc.Center;
                    ctx.Vec2 = MirrorPoint(npc, player);
                }
                if (c < LuminarisDirector.SubductionRise2EndFrame && c >= LuminarisDirector.SubductionDive2EndFrame) {
                    float p = 1 - (c - (float)LuminarisDirector.SubductionDive2EndFrame) / LuminarisDirector.SubductionDive2Span;
                    npc.Center = Vector2.Lerp(ctx.Vec1, ctx.Vec2, CEUtils.GetRepeatedCosFromZeroToOne(p, 1)) + new Vector2(0, ArcOffset(p));
                    npc.rotation = (npc.Center - ctx.OldPos).ToRotation() + MathHelper.PiOver2;
                }
            }
            if (c < LuminarisDirector.SubductionDive2EndFrame) {
                npc.velocity += (player.Center - npc.Center).SafeNormalize(Vector2.Zero) * LuminarisDirector.SubductionChaseAccel;
                npc.velocity *= LuminarisDirector.SubductionChaseDrag;
                npc.rotation = npc.velocity.X * LuminarisDirector.SubductionTiltFactor;
            }
            if (c == LuminarisDirector.SubductionBrakeFrame) {
                npc.velocity *= 0;
                npc.rotation = 0;
            }

            return Tick(ctx, c);
        }

        private static Vector2 RisePoint(NPC npc, Player player, float enrange)
            => player.Center + new Vector2(Math.Sign(npc.Center.X - player.Center.X) * LuminarisDirector.SubductionRiseX * enrange, LuminarisDirector.SubductionRiseY);

        private static Vector2 MirrorPoint(NPC npc, Player player) {
            Vector2 target = player.Center - new Vector2(npc.Center.X - player.Center.X, 0);
            target.Y = npc.Center.Y;
            return target;
        }

        private static float ArcOffset(float p)
            => (float)(Math.Cos(MathHelper.TwoPi * p - MathHelper.Pi) * 0.5f + 0.5f) * LuminarisDirector.SubductionArcHeight;
    }
}
