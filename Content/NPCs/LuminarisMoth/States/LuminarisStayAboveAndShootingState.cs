using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using CalamityEntropy.Content.Projectiles.LuminarisShoots;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>悬停环射:贴附玩家侧上方锚点并周期后坐齐射星弹</summary>
    [VaultState((int)LuminarisStateIndex.StayAboveAndShooting, typeof(LuminarisStateContext))]
    public class LuminarisStayAboveAndShootingState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.StayAboveAndShooting;

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;
            int c = ctx.Countdown;

            npc.rotation = 0;
            npc.velocity += (player.Center + new Vector2(LuminarisDirector.StayAboveAnchorX * Math.Sign(npc.Center.X - player.Center.X), LuminarisDirector.StayAboveAnchorY) / enrange - npc.Center).normalize() * LuminarisDirector.StayAboveAccel;
            npc.velocity *= LuminarisDirector.StayAboveDrag;

            if (c > LuminarisDirector.StayAboveShootLowGate / enrange
                && c % (int)(LuminarisDirector.StayAboveShootIntervalBase / enrange) == 0
                && c < LuminarisDirector.StayAboveShootHighGate * enrange
                && c > LuminarisDirector.StayAboveShootFloor) {
                npc.velocity -= (player.Center - npc.Center).normalize() * LuminarisDirector.StayAboveRecoil;
                int mxr = (int)(LuminarisDirector.StayAboveShotsPerEnrange * enrange);
                float a = 0;
                float rj = LuminarisDirector.StayAboveAngleTotal / mxr;
                for (int i = 0; i < mxr; i++) {
                    //a 存度值直接写入按弧度读取的 ai0
                    Shoot<LuminarisAstralShoot>(ctx, npc.Center,
                        (player.Center - npc.Center).normalize() * LuminarisDirector.StayAboveProjSpeed * enrange,
                        LuminarisDirector.StayAboveDamageMult, a,
                        LuminarisDirector.StayAboveProjGravity * enrange, LuminarisDirector.StayAboveProjGravityDelay * enrange);
                    a += rj;
                }
                if (!Main.dedServ) {
                    ScreenShaker.AddShake(new ScreenShaker.ScreenShake(Vector2.Zero,
                        Utils.Remap(Main.LocalPlayer.Distance(npc.Center), LuminarisDirector.StayAboveShakeFar, LuminarisDirector.StayAboveShakeNear, 0f, LuminarisDirector.StayAboveShakeAmp)));
                }
                CEUtils.PlaySound("ksLand", LuminarisDirector.StayAbovePitch, npc.Center, volume: LuminarisDirector.StayAboveVolume);
            }

            return Tick(ctx, c);
        }
    }
}
