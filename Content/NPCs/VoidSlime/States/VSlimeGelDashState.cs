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
    /// 凝胶冲刺:36x36格安全框外布井字裂隙网,化作小黑洞绕转并3次穿心冲撞
    /// 转完前20帧锁死路线并亮预警(AnchorPos/LockedPoint/LockedPoint2/LockedAngle同步)
    /// </summary>
    [VaultState((int)VSlimeStateIndex.GelDash, typeof(VSlimeStateContext))]
    public class VSlimeGelDashState : VSlimeStateBase
    {
        private const int Lead = VSlimeDirector.DashNetWarn;
        private const int RoundsEnd = Lead + VSlimeDirector.DashRounds * VSlimeDirector.DashCycle;
        private const int End = RoundsEnd + VSlimeDirector.DashMorph;
        private const int LockAt = VSlimeDirector.DashOrbitFrames - VSlimeDirector.DashLockBefore;
        private const int DashAt = VSlimeDirector.DashOrbitFrames;
        private const int NetOpen = RoundsEnd - Lead + 10; //裂隙开启帧数
        private const int LineAppear = 8;
        private const float RadiusSettle = 12f;
        private const float RestSpeed = 20f; //贴回轨道限速(px/帧)

        private float startRadius = VSlimeDirector.DashOrbit; //起手距玩家半径(各端同算)

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.GelDash;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) {
            Vector2 away = (ctx.Npc.Center - ctx.Target.Center).SafeNormalize(-Vector2.UnitY);
            return VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + away * VSlimeDirector.DashOrbit);
        }

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            Reseed(ctx);
        }

        private static float Sweep(VSlimeStateContext ctx, int round) {
            UnifiedRandom rng = Rng(ctx, 30 + round);
            float sweep = rng.NextFloat(VSlimeDirector.DashSweepMin, VSlimeDirector.DashSweepMax);
            return rng.NextBool() ? sweep : -sweep;
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            Direct(ctx);
            if (At(0)) {
                SpawnNet(ctx);
            }
            Morph(ctx);

            if (Timer < Lead) {
                Hover(ctx, AnchorFor(ctx), RestSpeed, 0.12f, 120f);
                return null;
            }
            if (Timer >= RoundsEnd) {
                npc.velocity *= 0.85f;
                return Timer >= End ? EndAttack(ctx) : null;
            }
            int round = (Timer - Lead) / VSlimeDirector.DashCycle;
            int from = Lead + round * VSlimeDirector.DashCycle;
            int local = Timer - from;
            if (At(from)) {
                BeginRound(ctx);
            }
            if (At(from + LockAt)) {
                Lock(ctx, round);
            }
            if (At(from + DashAt)) {
                DashStart(ctx);
            }

            if (local < DashAt) {
                float p = VSlimeDirector.Smooth(local / (float)VSlimeDirector.DashOrbitFrames);
                float angle = ctx.LockedAngle + Sweep(ctx, round) * p;
                Vector2 pivot = local < LockAt ? ctx.Target.Center : ctx.AnchorPos;
                //12帧内平滑贴回轨道半径
                float radius = MathHelper.Lerp(startRadius, VSlimeDirector.DashOrbit, VSlimeDirector.Smooth(local / RadiusSettle));
                npc.velocity = pivot + angle.ToRotationVector2() * radius - npc.Center;
                if (local >= LockAt) {
                    ctx.DashLine = VSlimeDirector.Progress(local, LockAt, LineAppear);
                }
            }
            else if (local < DashAt + VSlimeDirector.DashFrames) {
                float p = VSlimeDirector.Progress(local, DashAt, VSlimeDirector.DashFrames);
                npc.velocity = Vector2.Lerp(ctx.LockedPoint, ctx.LockedPoint2, p) - npc.Center;
                ctx.DashLine = 1f - p;
                ctx.TrailBoost = 1f;
            }
            else {
                Hover(ctx, AnchorFor(ctx), RestSpeed, 0.12f, 120f);
            }
            return null;
        }

        /// <summary>前30帧化小黑洞、末30帧收回(成形后按对撞黑洞档位计接触伤)</summary>
        private void Morph(VSlimeStateContext ctx) {
            float grow = VSlimeDirector.EaseOut(VSlimeDirector.Progress(Timer, 0, VSlimeDirector.DashMorph));
            float shrink = VSlimeDirector.EaseIn(VSlimeDirector.Progress(Timer, RoundsEnd, VSlimeDirector.DashMorph));
            bool hole = Timer >= VSlimeDirector.DashMorph / 2 && Timer < RoundsEnd + VSlimeDirector.DashMorph / 2;
            float size = grow * (1f - shrink);
            ctx.Shape = hole ? VSlimeShape.MiniHole : VSlimeShape.Slime;
            ctx.FormRadius = VSlimeDirector.DashHoleRadius * Math.Max(0.2f, size);
            ctx.RimGlow = 0.5f;
            ctx.SuppressHitSquash = true;
            if (!hole) {
                ctx.Squash = -0.4f * (Timer < RoundsEnd ? grow : 1f - shrink);
                ctx.Swell = -0.3f * (Timer < RoundsEnd ? grow : 1f - shrink);
                ctx.NoContact = true;
                return;
            }
            if (size > 0.6f) {
                ctx.HazardRadius = ctx.FormRadius * 0.85f;
                ctx.ContactBase = VSlimeDirector.DmgCollideHole;
                ctx.HitboxTarget = new Vector2(VSlimeDirector.DashHoleRadius * 2f);
            }
            else {
                ctx.NoContact = true;
            }
            if (At(VSlimeDirector.DashMorph / 2) || At(RoundsEnd + VSlimeDirector.DashMorph / 2)) {
                ctx.Pulse = 0.8f;
                VSlimeVfx.VoidBurst(ctx.Npc.Center, 2f);
                VSlimeVfx.Cue("BlackholeSpawn", ctx.Npc.Center, 1.2f, 0.6f, 2);
            }
        }

        /// <summary>安全框外左右各3道竖裂隙、上下各3道横裂隙</summary>
        private static void SpawnNet(VSlimeStateContext ctx) {
            VSlimeVfx.Cue("soulshine", ctx.Npc.Center, 0.8f, 0.6f, 2);
            if (!IsServer) {
                return;
            }
            Vector2 center = ctx.Target.Center;
            for (int side = -1; side <= 1; side += 2) {
                for (int k = 0; k < VSlimeDirector.DashNetPerSide; k++) {
                    float offset = side * (VSlimeDirector.DashBoxHalf + k * VSlimeDirector.DashNetSpacing);
                    Shoot<VSlimeSpacetimeRift>(ctx, center + new Vector2(offset, 0f), Vector2.Zero, VSlimeDirector.DmgRift, MathHelper.PiOver2, VSlimeDirector.DashNetWarn, NetOpen);
                    Shoot<VSlimeSpacetimeRift>(ctx, center + new Vector2(0f, offset), Vector2.Zero, VSlimeDirector.DmgRift, 0f, VSlimeDirector.DashNetWarn, NetOpen);
                }
            }
        }

        /// <summary>记录当前相对玩家方位(各端同算,服务端同步校正)</summary>
        private void BeginRound(VSlimeStateContext ctx) {
            Vector2 away = ctx.Npc.Center - ctx.Target.Center;
            startRadius = away.Length();
            ctx.LockedAngle = away.ToRotation();
            if (IsServer) {
                MarkNetUpdate(ctx);
            }
        }

        /// <summary>锁定枢轴与穿心冲刺起止点</summary>
        private static void Lock(VSlimeStateContext ctx, int round) {
            Vector2 pivot = ctx.Target.Center;
            Vector2 dir = (ctx.LockedAngle + Sweep(ctx, round)).ToRotationVector2();
            ctx.AnchorPos = pivot;
            ctx.LockedPoint = pivot + dir * VSlimeDirector.DashOrbit;
            ctx.LockedPoint2 = pivot - dir * VSlimeDirector.DashOrbit;
            VSlimeVfx.Cue("lasercharge", ctx.LockedPoint, 1.5f, 0.5f, 2);
            if (IsServer) {
                MarkNetUpdate(ctx);
            }
        }

        /// <summary>冲刺起点散出6发彩色辉星</summary>
        private static void DashStart(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 0.7f;
            ctx.Owner.KickSpring(-0.3f);
            VSlimeVfx.Shake(npc.Center, 6f);
            VSlimeVfx.Cue("blackholeEnd", npc.Center, 1.4f, 0.6f, 3);
            VSlimeVfx.Sound(SoundID.Item74 with { Volume = 0.6f, Pitch = 0.2f, MaxInstances = 3 }, npc.Center);
            if (!IsServer) {
                return;
            }
            float baseAngle = (ctx.LockedPoint2 - ctx.LockedPoint).ToRotation() + MathHelper.Pi / VSlimeDirector.DashStars;
            for (int i = 0; i < VSlimeDirector.DashStars; i++) {
                Vector2 dir = (baseAngle + MathHelper.TwoPi * i / VSlimeDirector.DashStars).ToRotationVector2();
                Shoot<VSlimeStar>(ctx, ctx.LockedPoint, dir * VSlimeDirector.DashStarSpeed, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst,
                    VSlimeDirector.DashStarAccel, VSlimeDirector.DashStarMaxSpeed);
            }
        }
    }
}
