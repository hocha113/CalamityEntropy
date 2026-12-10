using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using CalamityEntropy.Content.Projectiles.LuminarisShoots;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>绕圈三角弹:入位后快转一圈交替发射红蓝三角弹,随后绕定锚点慢转</summary>
    [VaultState((int)LuminarisStateIndex.ShootTriangle, typeof(LuminarisStateContext))]
    public class LuminarisShootTriangleState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.ShootTriangle;

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;
            int c = ctx.Countdown;

            npc.velocity *= 0;
            ctx.Vec2 = npc.Center;
            ctx.AfterImageTime = LuminarisDirector.AfterImageFrames;

            if (c == LuminarisDirector.ShootTriangleFrames) {
                if (IsServer) {
                    ctx.Num3 = Main.rand.NextBool() ? -1 : 1;
                    MarkNetUpdate(ctx);
                }
                ctx.Vec1 = npc.Center;
            }
            if (c > LuminarisDirector.ShootTriangleOrbitFrame) {
                npc.Center = Vector2.Lerp(ctx.Vec1,
                    player.Center + new Vector2(LuminarisDirector.ShootTriangleApproachX * Math.Sign(npc.Center.X - player.Center.X), LuminarisDirector.ShootTriangleApproachY),
                    CEUtils.GetRepeatedCosFromZeroToOne(1 - (c - LuminarisDirector.ShootTriangleOrbitFrame) / LuminarisDirector.ShootTriangleApproachSpan, 1));
                npc.rotation = (npc.Center - ctx.Vec2).ToRotation() + MathHelper.PiOver2;
            }
            if (c == LuminarisDirector.ShootTriangleOrbitFrame) {
                ctx.Num1 = npc.Center.Distance(player.Center);
                ctx.Num2 = (npc.Center - player.Center).ToRotation();
            }
            if (c < LuminarisDirector.ShootTriangleOrbitFrame) {
                if (c >= LuminarisDirector.ShootTriangleFastEndFrame) {
                    ctx.Num2 += MathHelper.ToRadians(LuminarisDirector.ShootTriangleFastStep);
                    npc.Center = player.Center + ctx.Num2.ToRotationVector2() * ctx.Num1;
                    if (IsServer) {
                        if (c % 2 == 0) {
                            Shoot<LuminarisTriangleShootBlue>(ctx, npc.Center, TriangleShotVelocity(npc, player, enrange));
                        }
                        else {
                            Shoot<LuminarisTriangleShootRed>(ctx, npc.Center, TriangleShotVelocity(npc, player, enrange));
                        }
                    }
                    npc.rotation = (npc.Center - ctx.Vec2).ToRotation() + MathHelper.PiOver2;
                    ctx.Vec1 = player.Center;
                }
                else {
                    npc.velocity *= LuminarisDirector.ShootTriangleSlowDrag;
                    ctx.Num2 += MathHelper.ToRadians(LuminarisDirector.ShootTriangleSlowStep);
                    npc.Center = ctx.Vec1 + ctx.Num2.ToRotationVector2() * ctx.Num1;
                    npc.rotation = (npc.Center - ctx.Vec2).ToRotation() + MathHelper.PiOver2;
                }
            }

            return Tick(ctx, c);
        }

        private static Vector2 TriangleShotVelocity(NPC npc, Player player, float enrange)
            => (player.Center - npc.Center).normalize().RotatedBy(MathHelper.ToRadians(LuminarisDirector.ShootTriangleSpread) * (Main.rand.NextBool() ? 1 : -1))
                * LuminarisDirector.ShootTriangleProjSpeed
                * Main.rand.NextFloat(LuminarisDirector.ShootTriangleSpeedJitterMin, LuminarisDirector.ShootTriangleSpeedJitterMax) * enrange;
    }
}
