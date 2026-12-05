using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 二阶段 2 沙漠幽魂诅咒:紫色轮廓,在玩家侧上方小范围盘旋,圆心凝聚紫色带电能量球,盘旋期间减伤升到 30%
    /// 能量球成形后每 10 帧朝玩家附近射出一发沙漠幽魂诅咒(双数发瞄提前点,单数发落在玩家 150 像素内的随机点),持续 4 秒;
    /// 随后能量球膨胀爆炸,向四周放出 10 发持续飞行的诅咒,并把沙龙炸得眼冒金星 2.5 秒,无法移动
    /// 子阶段:0 入轨 1 盘旋凝球 2 眩晕 3 甩头恢复;LockedPoint 存盘旋圆心(能量球所在处,整招固定),SideDir 存盘旋方向
    /// </summary>
    [VaultState((int)SandseaStateIndex.SpiritCurse, typeof(SandseaStateContext))]
    public class SandseaSpiritCurseState : SandseaStateBase
    {
        private const int JoinPhase = 0;
        private const int SpinPhase = 1;
        private const int StunPhase = 2;
        private const int RecoverPhase = 3;

        /// <summary>轮廓随入轨淡入的帧数</summary>
        private const int OutlineFadeIn = 20;
        /// <summary>甩头恢复时游向玩家的速度</summary>
        private const float RecoverSpeed = 8f;
        /// <summary>眩晕时全身的细颤</summary>
        private const float StunTremble = 0.12f;

        public override SandseaStateIndex StateIndex => SandseaStateIndex.SpiritCurse;

        private static Vector2 CenterFor(SandseaStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SandseaDirector.CurseCenterOffset.X, SandseaDirector.CurseCenterOffset.Y);

        public override Vector2 AnchorFor(SandseaStateContext ctx)
            => CenterFor(ctx) + new Vector2(ctx.SideDir * SandseaDirector.CurseCircleRadius, 0f);

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            if (IsServer) {
                ctx.LockedPoint = CenterFor(ctx);
                MarkNetUpdate(ctx);
            }
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            switch (ctx.Combo) {
                case JoinPhase: {
                    Spin(ctx, SandseaDirector.Progress(PhaseTime(ctx), 0, OutlineFadeIn));
                    float off = Math.Abs(Vector2.Distance(npc.Center, ctx.LockedPoint) - SandseaDirector.CurseCircleRadius);
                    if (IsServer && (off < SandseaDirector.CurseJoinTolerance || PhaseTime(ctx) >= SandseaDirector.CurseJoinMax)) {
                        Shoot<SandseaCurseCore>(ctx, ctx.LockedPoint, Vector2.Zero, SandseaDirector.DmgCurseCore, npc.whoAmI);
                        SetPhase(ctx, SpinPhase);
                    }
                    break;
                }
                case SpinPhase:
                    RunSpin(ctx);
                    break;
                case StunPhase:
                    RunStun(ctx);
                    break;
                default: {
                    //甩头:头从垂着猛地抬起,摇掉金星,游向玩家
                    float k = SandseaDirector.Progress(PhaseTime(ctx), 0, SandseaDirector.CurseRecoverFrames);
                    SteerHeading(ctx, (ctx.Target.Center - npc.Center).ToRotation(), RecoverSpeed, 0.6f);
                    ctx.HeadTilt = MathHelper.Lerp(SandseaDirector.StunDroop, 0.3f, MathF.Sin(k * MathHelper.Pi * 0.5f)) * (1f - k * 0.6f);
                    ctx.JawOpen = 0.6f * (1f - k);
                    if (CueEnter(ctx)) {
                        ctx.ShakeStrength = 0.6f;
                        SandseaVfx.Roar(npc.Center, false);
                    }
                    if (IsServer && PhaseTime(ctx) >= SandseaDirector.CurseRecoverFrames) {
                        return EndAttack(ctx);
                    }
                    break;
                }
            }
            return null;
        }

        /// <summary>绕能量球盘旋,紫色轮廓,减伤 30%</summary>
        private static void Spin(SandseaStateContext ctx, float outline) {
            Orbit(ctx, ctx.LockedPoint, SandseaDirector.CurseCircleRadius, SandseaDirector.CurseCircleSpeed, ctx.SideDir);
            ctx.DamageReductionDeclared = SandseaDirector.CurseSpinDamageReduction;
            DeclareOutline(ctx, SandseaVfx.Curse, outline);
            ctx.Effort = 0.55f;
            ctx.Curl = 0.35f;
            ctx.GlowBoost = 0.4f;
        }

        private void RunSpin(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int age = PhaseTime(ctx);
            float swell = SandseaDirector.Progress(age, SandseaDirector.CoreGrow + SandseaDirector.CoreFireFrames, SandseaDirector.CoreSwell);
            Spin(ctx, 1f);
            ctx.JawOpen = 0.3f + 0.5f * swell;
            ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.35f * swell);

            int shots = SandseaDirector.CoreFireFrames / SandseaDirector.CoreFireInterval;
            for (int k = 0; k < shots; k++) {
                if (AtPhase(ctx, SandseaDirector.CoreGrow + k * SandseaDirector.CoreFireInterval) && IsServer) {
                    SpawnCurse(ctx, k);
                }
            }

            if (AtPhase(ctx, SandseaDirector.CoreExplodeAge)) {
                if (IsServer) {
                    SpawnBurst(ctx);
                    npc.velocity = (npc.Center - ctx.LockedPoint).SafeNormalize(-Vector2.UnitY) * SandseaDirector.StunKnock;
                    SetPhase(ctx, StunPhase);
                }
            }
        }

        /// <summary>眼冒金星:被炸开后速度逐帧衰减、缓慢下沉,头垂着发颤,没有接触伤害</summary>
        private void RunStun(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            if (FirstSight(ctx) && !IsServer) {
                npc.velocity = (npc.Center - ctx.LockedPoint).SafeNormalize(-Vector2.UnitY) * SandseaDirector.StunKnock;
            }
            if (CueEnter(ctx)) {
                SandseaVfx.Cue("Dizzy", npc.Center, 1f, 1f, 2);
                ctx.ShakeStrength = 1f;
            }
            npc.velocity *= SandseaDirector.StunDrag;
            npc.velocity.Y = Math.Min(npc.velocity.Y + SandseaDirector.StunSink, Math.Max(npc.velocity.Y, SandseaDirector.StunMaxSink));
            ctx.Mode = SandseaMoveMode.Direct;
            ctx.FreeBrake = true;
            ctx.Stunned = true;
            ctx.ContactActive = false;
            ctx.HeadTilt = SandseaDirector.StunDroop;
            ctx.Effort = 0.15f;
            ctx.Curl = -0.2f;
            ctx.JawOpen = 0.5f;
            ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, StunTremble);
            if (IsServer && PhaseTime(ctx) >= SandseaDirector.StunFrames) {
                SetPhase(ctx, RecoverPhase);
            }
        }

        /// <summary>双数发瞄玩家的提前点,单数发落在玩家附近的随机点,都从球面射出</summary>
        private static void SpawnCurse(SandseaStateContext ctx, int k) {
            Player target = ctx.Target;
            Vector2 aim = k % 2 == 0
                ? target.Center + target.velocity * SandseaDirector.CurseLeadFrames
                : target.Center + Main.rand.NextVector2Circular(SandseaDirector.CurseNearRadius, SandseaDirector.CurseNearRadius);
            Vector2 dir = (aim - ctx.LockedPoint).SafeNormalize(Vector2.UnitY);
            Vector2 from = ctx.LockedPoint + dir * SandseaDirector.CoreRadius;
            Shoot<SandseaSpiritCurse>(ctx, from, dir * SandseaDirector.CurseSpeed, SandseaDirector.DmgCurseBlast, aim.X, aim.Y, SandseaSpiritCurse.ModeAimed);
        }

        /// <summary>能量球胀爆时向四周均匀放出的诅咒,不定点,飞到寿命尽头才炸</summary>
        private static void SpawnBurst(SandseaStateContext ctx) {
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            float swollen = SandseaDirector.CoreRadius * SandseaDirector.CoreSwellScale;
            for (int i = 0; i < SandseaDirector.BurstCurses; i++) {
                Vector2 dir = (start + MathHelper.TwoPi * i / SandseaDirector.BurstCurses).ToRotationVector2();
                Shoot<SandseaSpiritCurse>(ctx, ctx.LockedPoint + dir * swollen, dir * SandseaDirector.BurstCurseSpeed, SandseaDirector.DmgCurseBlast, 0f, 0f, SandseaSpiritCurse.ModeFree);
            }
        }
    }
}
