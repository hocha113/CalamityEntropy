using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 一阶段 2 禁戒旋风合击:在玩家一侧 200 像素处沙下深潜后竖直上浮,露出半个头盯着玩家,
    /// 每 50 帧在玩家左右 30 格处放出一对 25 格高的禁戒旋风,旋风以四倍速朝玩家合拢,相撞时放出一圈 10 发沙弹;共 5 对
    /// 子阶段:0 上浮 1 露头放风 2 下潜;LockedPoint 存露头点(X 是探头的横坐标,Y 是那里的沙面)
    /// </summary>
    [VaultState((int)SandseaStateIndex.TwisterPincer, typeof(SandseaStateContext))]
    public class SandseaTwisterPincerState : SandseaStateBase
    {
        private const int RisePhase = 0;
        private const int PerchPhase = 1;
        private const int SinkPhase = 2;

        /// <summary>露头后朝露头点收拢的速度上限</summary>
        private const float PerchHoldSpeed = 4f;
        /// <summary>下潜的速度</summary>
        private const float SinkSpeed = 9f;

        public override SandseaStateIndex StateIndex => SandseaStateIndex.TwisterPincer;

        public override Vector2 AnchorFor(SandseaStateContext ctx) {
            float x = ctx.Target.Center.X + ctx.SideDir * SandseaDirector.PerchOffset;
            return new Vector2(x, SurfaceAt(ctx, x) + SandseaDirector.PerchDeepDepth);
        }

        private static int LastCastAt => SandseaDirector.TwisterFirstDelay + (SandseaDirector.TwisterReleases - 1) * SandseaDirector.TwisterInterval;

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            if (IsServer) {
                float x = ctx.Target.Center.X + ctx.SideDir * SandseaDirector.PerchOffset;
                ctx.LockedPoint = new Vector2(x, SurfaceAt(ctx, x));
                MarkNetUpdate(ctx);
            }
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            switch (ctx.Combo) {
                case RisePhase:
                    RunRise(ctx);
                    break;
                case PerchPhase:
                    RunPerch(ctx);
                    break;
                default:
                    SteerHeading(ctx, MathHelper.PiOver2, SinkSpeed, 0.8f, SandseaDirector.TightTurnRadius);
                    if (IsServer && PhaseTime(ctx) >= SandseaDirector.PincerSinkFrames) {
                        return EndAttack(ctx);
                    }
                    break;
            }
            return null;
        }

        /// <summary>沙下潜到露头点正下方,最后一段沿竖直线上浮,沙面喷涌预告探头的位置</summary>
        private void RunRise(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            float x = ctx.LockedPoint.X;
            RiseLine(ctx, x, SandseaDirector.PerchApproachMax);
            if (PhaseTime(ctx) > SandseaDirector.PerchOmenFrom) {
                DeclareOmen(ctx, x, SandseaDirector.Progress(PhaseTime(ctx), SandseaDirector.PerchOmenFrom, SandseaDirector.PerchApproachMax - SandseaDirector.PerchOmenFrom));
            }
            bool headOut = npc.Center.Y <= ctx.LockedPoint.Y - SandseaDirector.PerchHeadRise * 0.5f;
            if (IsServer && (headOut || PhaseTime(ctx) >= SandseaDirector.PerchApproachMax + SandseaDirector.PerchRiseGrace)) {
                SetPhase(ctx, PerchPhase);
            }
        }

        /// <summary>露头:头停在沙面上方轻轻起伏,每一拍张口放出一对旋风</summary>
        private void RunPerch(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int t = PhaseTime(ctx);
            float bob = MathF.Sin(t * SandseaDirector.PerchBobRate) * SandseaDirector.PerchBob;
            Vector2 perch = new Vector2(ctx.LockedPoint.X, ctx.LockedPoint.Y - SandseaDirector.PerchHeadRise);
            Vector2 toPerch = perch - npc.Center;
            float dist = toPerch.Length();
            Vector2 settle = dist > 1f ? toPerch / dist * Math.Min(dist * 0.15f, PerchHoldSpeed) : Vector2.Zero;
            npc.velocity = settle + new Vector2(0f, bob);
            ctx.Mode = SandseaMoveMode.Direct;
            ctx.FreeBrake = true;
            ctx.Effort = 0.2f;

            //最近一次放风后的帧数,张口与眼光随它回落
            int sinceCast = t < SandseaDirector.TwisterFirstDelay ? 999 : (t - SandseaDirector.TwisterFirstDelay) % SandseaDirector.TwisterInterval;
            bool casting = t <= LastCastAt + 12;
            ctx.JawOpen = casting ? Math.Max(0.25f, 1f - sinceCast / 18f) : 0.2f;
            ctx.HeadTilt = 0.2f;

            for (int k = 0; k < SandseaDirector.TwisterReleases; k++) {
                if (AtPhase(ctx, SandseaDirector.TwisterFirstDelay + k * SandseaDirector.TwisterInterval)) {
                    CastPair(ctx);
                }
            }
            if (IsServer && t >= LastCastAt + SandseaDirector.PincerLinger) {
                SetPhase(ctx, SinkPhase);
            }
        }

        /// <summary>一对旋风生在玩家左右 TwisterStartOffset 处的地面上,合拢点是玩家此刻的横坐标</summary>
        private static void CastPair(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.EyeFlash = 1f;
            ctx.EyeTint = SandseaVfx.Forbidden;
            SandseaVfx.Sound(SoundID.Zombie7 with { Pitch = -0.3f, Volume = 0.6f, MaxInstances = 2 }, npc.Center);
            SandseaVfx.SandBurst(ctx.Owner.SnoutWorld(50f), 0.5f, new Vector2(0f, -2f));
            if (!IsServer) {
                return;
            }
            float mergeX = ctx.Target.Center.X;
            for (int side = -1; side <= 1; side += 2) {
                float x = mergeX + side * SandseaDirector.TwisterStartOffset;
                float bottom = SandseaTerrain.Surface(x, ctx.Target.Center.Y, true);
                Shoot<SandseaTwister>(ctx, new Vector2(x, bottom - SandseaDirector.TwisterHeight / 2f), Vector2.Zero, SandseaDirector.DmgTwister, side, mergeX, bottom);
            }
        }
    }
}
