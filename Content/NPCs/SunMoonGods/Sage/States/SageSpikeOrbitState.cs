using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>三阶段尖刺回旋(锁玩家位置为圆心35格顺时针盘旋540°,每5帧向圆心射灵魂尖刺,越界软推)</summary>
    [VaultState((int)SageStateIndex.SpikeOrbit, typeof(SageStateContext))]
    public class SageSpikeOrbitState : SageStateBase
    {
        public override SageStateIndex StateIndex => SageStateIndex.SpikeOrbit;

        protected override IVaultState<SageStateContext> Run(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            int orbit = SageDirector.OrbitFrames;
            Direct(ctx);

            if (At(0)) {
                ctx.OrbitCenter = ctx.Target.Center;
                ctx.LockedAngle = (npc.Center - ctx.OrbitCenter).ToRotation();
                if (IsServer) {
                    ctx.Owner.TeleportTo(ctx.OrbitCenter + ctx.LockedAngle.ToRotationVector2() * SageDirector.OrbitRadius);
                    MarkNetUpdate(ctx);
                }
                ctx.CrestPulse = 1f;
                SageVfx.Cue("bell", npc.Center, 1.2f, 0.7f);
            }

            float ring = Timer < orbit ? SageDirector.Progress(Timer, 0, 20) : 1f - SageDirector.Progress(Timer, orbit, SageDirector.OrbitTail);
            ctx.OrbitRing = ring;
            if (Timer < orbit) {
                float theta = ctx.LockedAngle + SageDirector.OrbitSpeed * Timer;
                Vector2 want = ctx.OrbitCenter + theta.ToRotationVector2() * SageDirector.OrbitRadius;
                npc.velocity = want - npc.Center;
                FaceTo(ctx, (ctx.OrbitCenter - npc.Center).ToRotation());
                ctx.WingSpread = 0.4f;
                ctx.CastGlow = 0.6f;
                if (Timer > 0 && Timer % SageDirector.OrbitSpikeInterval == 0) {
                    Vector2 muzzle = Muzzle(ctx);
                    float aim = (ctx.OrbitCenter - muzzle).ToRotation();
                    Shoot<SageSoulSpike>(ctx, muzzle, aim.ToRotationVector2() * 3f, SageDirector.DmgProj, 0f, aim);
                }
            }
            else {
                npc.velocity *= 0.85f;
            }
            PushLocal(ctx, ring);
            return Timer >= orbit + SageDirector.OrbitTail ? EndAttack(ctx) : null;
        }

        /// <summary>越界时对本地玩家施加向内软推</summary>
        private static void PushLocal(SageStateContext ctx, float ring) {
            if (Main.dedServ || ring < 0.5f) {
                return;
            }
            Player player = Main.LocalPlayer;
            if (!player.active || player.dead) {
                return;
            }
            Vector2 offset = player.Center - ctx.OrbitCenter;
            float dist = offset.Length();
            if (dist <= SageDirector.OrbitRadius || dist < 1f) {
                return;
            }
            Vector2 outward = offset / dist;
            float outSpeed = Vector2.Dot(player.velocity, outward);
            if (outSpeed > 0f) {
                player.velocity -= outward * outSpeed * SageDirector.OrbitPushBack;
            }
            player.velocity -= outward * SageDirector.OrbitInwardKick;
        }
    }
}
