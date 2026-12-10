using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 星辰利箭:闪现至玩家22格展开5道顺时针旋转预警线(1度/帧),75帧后沿线连射300帧
    /// 起始角使玩家居中,线角仅依赖同步LockedAngle与Timer各端同算
    /// </summary>
    [VaultState((int)VSlimeStateIndex.StarArrows, typeof(VSlimeStateContext))]
    public class VSlimeStarArrowsState : VSlimeStateBase
    {
        private const int WarnStart = VSlimeDirector.TeleportOut + VSlimeDirector.TeleportIn;
        private const int FireStart = WarnStart + VSlimeDirector.ArrowWarn;
        private const int FireEnd = FireStart + VSlimeDirector.ArrowFire;
        private const int Tail = 24;
        private const int LineAppear = 12;
        private const float MuzzleOffset = 50f; //箭矢沿线出生偏移(px)

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.StarArrows;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            Reseed(ctx);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            if (Timer >= FireEnd + Tail) {
                return EndAttack(ctx);
            }
            Direct(ctx);
            npc.velocity *= 0.85f;
            ctx.RimGlow = 0.5f;
            ctx.SuppressHitSquash = Timer < FireEnd;

            if (At(0)) {
                Teleport(ctx);
            }
            if (At(WarnStart)) {
                Lock(ctx);
            }
            if (Timer >= WarnStart) {
                float appear = VSlimeDirector.Progress(Timer, WarnStart, LineAppear);
                float fade = VSlimeDirector.Progress(Timer, FireEnd, Tail);
                bool warning = Timer < FireStart;
                float flicker = warning && Timer > FireStart - 20 ? 0.75f + 0.25f * MathF.Sin(Timer * 1.6f) : 1f;
                ctx.FanCount = VSlimeDirector.ArrowLines;
                ctx.FanAngle = LineAngle(ctx, 0);
                ctx.FanStrength = appear * (warning ? flicker : 0.35f) * (1f - fade);
                ctx.Squash = warning ? 0.2f * VSlimeDirector.Progress(Timer, WarnStart, VSlimeDirector.ArrowWarn) : 0.08f * MathF.Sin(Timer * 0.9f);
            }
            if (At(FireStart)) {
                ctx.Pulse = 0.6f;
                ctx.Owner.KickSpring(-0.25f);
                VSlimeVfx.Cue("soulshine", npc.Center, 1.5f, 0.6f, 2);
            }
            int shot = Every(FireStart, VSlimeDirector.ArrowInterval, VSlimeDirector.ArrowFire / VSlimeDirector.ArrowInterval);
            if (shot >= 0) {
                Fire(ctx, shot);
            }
            return null;
        }

        /// <summary>第k道线朝向(屏幕y朝下,角增为顺时针)</summary>
        private float LineAngle(VSlimeStateContext ctx, int k)
            => ctx.LockedAngle + (Timer - WarnStart) * VSlimeDirector.ArrowSpin + MathHelper.TwoPi * k / VSlimeDirector.ArrowLines;

        /// <summary>闪现至玩家周围22格(限入限制圈)</summary>
        private static void Teleport(VSlimeStateContext ctx) {
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, 1);
            Vector2 dest = ctx.Target.Center + rng.NextFloat(MathHelper.TwoPi).ToRotationVector2() * VSlimeDirector.ArrowTeleportDistance;
            ctx.Owner.StartBlink(VSlimeDirector.ClampToArena(ctx, dest, 160f));
        }

        /// <summary>起始角偏半格使玩家居中(各端同算,服务端同步校正)</summary>
        private static void Lock(VSlimeStateContext ctx) {
            ctx.LockedAngle = (ctx.Target.Center - ctx.Npc.Center).ToRotation() + MathHelper.Pi / VSlimeDirector.ArrowLines;
            ctx.Owner.KickSpring(0.3f);
            VSlimeVfx.Cue("lasercharge", ctx.Npc.Center, 1.4f, 0.55f, 2);
            if (IsServer) {
                MarkNetUpdate(ctx);
            }
        }

        private void Fire(VSlimeStateContext ctx, int shot) {
            NPC npc = ctx.Npc;
            ctx.Owner.KickSpring(0.06f);
            VSlimeVfx.Sound(SoundID.Item117 with { Volume = 0.3f, Pitch = 0.4f + (shot % 6) * 0.04f, MaxInstances = 6 }, npc.Center);
            if (!IsServer) {
                return;
            }
            for (int k = 0; k < VSlimeDirector.ArrowLines; k++) {
                Vector2 dir = LineAngle(ctx, k).ToRotationVector2();
                Shoot<VSlimeNebulaArrow>(ctx, npc.Center + dir * MuzzleOffset, dir * VSlimeDirector.ArrowSpeed, VSlimeDirector.DmgNebulaArrow);
            }
        }
    }
}
