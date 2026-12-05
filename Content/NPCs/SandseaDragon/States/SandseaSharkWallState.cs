using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 一阶段 3 沙鲨墙:破沙升空,像巡游者一样绕玩家盘旋(半径 35 格),随后召来三波沙鲨墙
    /// 每波两排,各长 110 格、直线飞来,排中有一个缺口;两排的缺口经过同一个安全点,先后相隔 0.4 秒,来袭方向依次为左上右上、左下右下、正上正下
    /// 子阶段:0 入轨 1 盘旋放墙 2 下潜;LockedPoint 存盘旋圆心(逐帧收向玩家),LockedPoint2 存本波的安全点,SideDir 存盘旋方向
    /// </summary>
    [VaultState((int)SandseaStateIndex.SharkWall, typeof(SandseaStateContext))]
    public class SandseaSharkWallState : SandseaStateBase
    {
        private const int JoinPhase = 0;
        private const int OrbitPhase = 1;
        private const int ExitPhase = 2;
        /// <summary>入沙后至少这么多帧才算下潜完成,刚扎进去的那一帧尾巴还在外面</summary>
        private const int ExitInSandMin = 12;
        /// <summary>安全点所需的空隙,比玩家判定盒宽一圈</summary>
        private static readonly Vector2 SafeBox = new Vector2(40f, 56f);

        /// <summary>每排的来袭方向(排从这一侧飞来),第 w 波用第 2w 与 2w+1 项</summary>
        private static readonly Vector2[] RowFrom =
        {
            new(-1f, -1f), new(1f, -1f),
            new(-1f, 1f), new(1f, 1f),
            new(0f, -1f), new(0f, 1f),
        };

        public override SandseaStateIndex StateIndex => SandseaStateIndex.SharkWall;

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            if (IsServer) {
                ctx.LockedPoint = ctx.Target.Center;
                ctx.SideDir = Main.rand.NextBool() ? 1 : -1;
                MarkNetUpdate(ctx);
            }
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            FollowCenter(ctx);
            switch (ctx.Combo) {
                case JoinPhase: {
                    Orbit(ctx, ctx.LockedPoint, SandseaDirector.WallOrbitRadius, SandseaDirector.WallOrbitSpeed, ctx.SideDir);
                    float off = Math.Abs(Vector2.Distance(npc.Center, ctx.LockedPoint) - SandseaDirector.WallOrbitRadius);
                    bool joined = off < SandseaDirector.WallJoinTolerance && !InSand(ctx);
                    if (IsServer && (joined || PhaseTime(ctx) >= SandseaDirector.WallJoinMax)) {
                        SetPhase(ctx, OrbitPhase);
                    }
                    break;
                }
                case OrbitPhase:
                    Orbit(ctx, ctx.LockedPoint, SandseaDirector.WallOrbitRadius, SandseaDirector.WallOrbitSpeed, ctx.SideDir);
                    ctx.Effort = 0.7f;
                    RunWaves(ctx);
                    if (IsServer && PhaseTime(ctx) >= SandseaDirector.WallRowsDoneAt) {
                        SetPhase(ctx, ExitPhase);
                    }
                    break;
                default:
                    DiveIntoSand(ctx);
                    if (IsServer && (PhaseTime(ctx) >= SandseaDirector.WallExitFrames || (PhaseTime(ctx) > ExitInSandMin && InSand(ctx)))) {
                        return EndAttack(ctx);
                    }
                    break;
            }
            return null;
        }

        /// <summary>盘旋圆心按比例收向玩家,单帧步长封顶,玩家冲刺时圆不会瞬移</summary>
        private static void FollowCenter(SandseaStateContext ctx) {
            Vector2 step = (ctx.Target.Center - ctx.LockedPoint) * SandseaDirector.WallCenterLerp;
            if (step.Length() > SandseaDirector.WallCenterMaxStep) {
                step = step.SafeNormalize(Vector2.Zero) * SandseaDirector.WallCenterMaxStep;
            }
            ctx.LockedPoint += step;
        }

        private void RunWaves(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            for (int w = 0; w < SandseaDirector.WallWaves; w++) {
                int first = SandseaDirector.WallFirstDelay + w * SandseaDirector.WallWaveInterval;
                if (AtPhase(ctx, first)) {
                    ctx.EyeFlash = 1f;
                    ctx.EyeTint = SandseaVfx.FinGlow;
                    SandseaVfx.Roar(npc.Center, false);
                    SandseaVfx.Sound(SoundID.Zombie7 with { Pitch = 0.1f, Volume = 0.5f, MaxInstances = 3 }, ctx.Target.Center);
                    if (IsServer) {
                        ctx.LockedPoint2 = RollSafePoint(ctx);
                        SpawnRow(ctx, RowFrom[w * 2]);
                    }
                }
                if (AtPhase(ctx, first + SandseaDirector.WallRowDelay)) {
                    SandseaVfx.Sound(SoundID.Zombie7 with { Pitch = 0.25f, Volume = 0.45f, MaxInstances = 3 }, ctx.Target.Center);
                    if (IsServer) {
                        SpawnRow(ctx, RowFrom[w * 2 + 1]);
                    }
                }
                //每波放出后张口片刻
                int since = PhaseTime(ctx) - first;
                if (since >= 0 && since < SandseaDirector.WallRowDelay + 12) {
                    ctx.JawOpen = Math.Max(ctx.JawOpen, 0.8f);
                }
            }
        }

        /// <summary>两排共同经过的安全点,在玩家附近可达的范围里,落在物块里就换</summary>
        private static Vector2 RollSafePoint(SandseaStateContext ctx) {
            Vector2 center = ctx.Target.Center;
            Vector2 pick = center;
            for (int i = 0; i < SandseaDirector.WallSafeTries; i++) {
                pick = center + new Vector2(Main.rand.NextFloat(-SandseaDirector.WallSafeReachX, SandseaDirector.WallSafeReachX),
                    Main.rand.NextFloat(-SandseaDirector.WallSafeUp, SandseaDirector.WallSafeDown));
                if (!Collision.SolidCollision(pick - SafeBox / 2f, (int)SafeBox.X, (int)SafeBox.Y)) {
                    return pick;
                }
            }
            return center;
        }

        /// <summary>一排生在玩家此刻位置的来袭一侧 WallSpawnDist 外,排的缺口对准安全点</summary>
        private static void SpawnRow(SandseaStateContext ctx, Vector2 from) {
            Vector2 dir = -from.SafeNormalize(Vector2.UnitY);
            Vector2 center = ctx.Target.Center - dir * SandseaDirector.WallSpawnDist;
            Vector2 across = new Vector2(-dir.Y, dir.X);
            float gap = Vector2.Dot(ctx.LockedPoint2 - center, across);
            Shoot<SandseaSharkWall>(ctx, center, dir * SandseaDirector.WallSpeed, SandseaDirector.DmgShark, gap, Main.rand.Next(1 << 20));
        }
    }
}
