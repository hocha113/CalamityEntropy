using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using CalamityEntropy.Content.Projectiles.LuminarisShoots;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>定点绕转喷涡(初始状态,无接触伤):入位后绕玩家匀速旋转并周期发射漩涡</summary>
    [VaultState((int)LuminarisStateIndex.RoundShooting, typeof(LuminarisStateContext))]
    public class LuminarisRoundShootingState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.RoundShooting;

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;
            int c = ctx.Countdown;

            npc.velocity *= 0;
            npc.rotation = 0;
            ctx.AfterImageTime = LuminarisDirector.AfterImageFrames;

            if (c == LuminarisDirector.RoundShootingFrames) {
                if (IsServer) {
                    ctx.Num3 = Main.rand.NextBool() ? -1 : 1;
                    MarkNetUpdate(ctx);
                }
                ctx.Vec1 = npc.Center;
            }
            if (c > LuminarisDirector.RoundShootingOrbitFrame && c < LuminarisDirector.RoundShootingFrames) {
                npc.Center = Vector2.Lerp(ctx.Vec1,
                    player.Center + new Vector2(LuminarisDirector.RoundShootingApproachX * Math.Sign(npc.Center.X - player.Center.X), LuminarisDirector.RoundShootingApproachY),
                    CEUtils.GetRepeatedCosFromZeroToOne(1 - (c - LuminarisDirector.RoundShootingOrbitFrame) / LuminarisDirector.RoundShootingApproachSpan, 1));
            }
            if (c == LuminarisDirector.RoundShootingOrbitFrame) {
                ctx.Num1 = npc.Center.Distance(player.Center);
                ctx.Num2 = (npc.Center - player.Center).ToRotation();
            }
            if (c < LuminarisDirector.RoundShootingOrbitFrame) {
                //尾迹随玩家速度平移,保持绕转视觉连贯
                for (int i = 0; i < ctx.Trail.Count; i++) {
                    ctx.Trail[i] += player.velocity;
                }
                ctx.Num2 += LuminarisDirector.RoundShootingOrbitSpeed * ctx.Num3 * enrange;
                npc.Center = player.Center + ctx.Num2.ToRotationVector2() * ctx.Num1;
                if (c % (int)(LuminarisDirector.RoundShootingShootIntervalBase / enrange) == 0) {
                    CEUtils.PlaySound("bne_hit2", 1, npc.Center);
                    Shoot<LuminarisVortex>(ctx, npc.Center, (player.Center - npc.Center).normalize() * LuminarisDirector.RoundShootingVortexSpeed);
                }
                npc.rotation = (npc.Center - ctx.OldPos).ToRotation() + MathHelper.PiOver2;
            }

            return Tick(ctx, c);
        }
    }
}
