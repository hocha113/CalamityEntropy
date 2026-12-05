using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 二阶段 1 三连冲:跃到玩家侧上方,大战吼,随后瞄准玩家连冲三次,每次冲 60 格
    /// 不画预警线:每冲前收速、弓身、张口、眼光一闪,第 12 帧锁定航向后只沿锁定方向修正,动作本身就是预告
    /// 末冲带 4 只沙鲨随行(上下各 2),沿途留下 12 发锁定玩家的毒牙
    /// 子阶段:0 升空 1 战吼,第 i 冲占 2+3i 前摇、3+3i 冲刺、4+3i 收速掉头,最后是收尾;LockedAngle 存本冲的航向
    /// </summary>
    [VaultState((int)SandseaStateIndex.TripleDash, typeof(SandseaStateContext))]
    public class SandseaTripleDashState : SandseaStateBase
    {
        private const int RisePhase = 0;
        private const int RoarPhase = 1;
        private const int FirstDashPhase = 2;
        private static int ExitPhase => FirstDashPhase + 3 * SandseaDirector.DashCount;

        /// <summary>离起手点这么近就开吼</summary>
        private const float RiseReach = 120f;
        /// <summary>战吼时一边慢游一边把头转向玩家</summary>
        private const float RoarTurnSpeed = 5f;
        /// <summary>前摇开头的速度,随后收到 DashWindupSpeed;太慢转不动头</summary>
        private const float WindupEntrySpeed = 9f;
        /// <summary>锁向时航向偏离头部朝向的上限,出冲那一拍头不甩</summary>
        private const float DashAimClamp = 0.6f;
        /// <summary>收速段的减速度</summary>
        private const float BrakeAccel = 1.6f;

        public override SandseaStateIndex StateIndex => SandseaStateIndex.TripleDash;

        public override Vector2 AnchorFor(SandseaStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SandseaDirector.DashRiseOffset.X, SandseaDirector.DashRiseOffset.Y);

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int combo = ctx.Combo;
            if (combo == RisePhase) {
                Vector2 anchor = AnchorFor(ctx);
                Steer(ctx, anchor, SandseaDirector.DashRiseSpeed, 0.8f, 160f);
                if (IsServer && (Vector2.Distance(npc.Center, anchor) < RiseReach || PhaseTime(ctx) >= SandseaDirector.DashRiseMax)) {
                    SetPhase(ctx, RoarPhase);
                }
                return null;
            }
            if (combo == RoarPhase) {
                RunRoar(ctx);
                return null;
            }
            if (combo < ExitPhase) {
                int index = (combo - FirstDashPhase) / 3;
                switch ((combo - FirstDashPhase) % 3) {
                    case 0:
                        RunWindup(ctx, index);
                        break;
                    case 1:
                        RunFly(ctx, index);
                        break;
                    default:
                        RunTurn(ctx, index);
                        break;
                }
                return null;
            }
            Steer(ctx, base.AnchorFor(ctx), SandseaDirector.HubFlySpeed, 0.6f, SandseaDirector.HubFlyArrive);
            if (IsServer && PhaseTime(ctx) >= SandseaDirector.DashExitFrames) {
                return EndAttack(ctx);
            }
            return null;
        }

        private static float ToTarget(SandseaStateContext ctx) => (ctx.Target.Center - ctx.Npc.Center).ToRotation();

        private void RunRoar(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            SteerHeading(ctx, ToTarget(ctx), RoarTurnSpeed, 1.2f);
            ctx.JawOpen = 1f;
            ctx.Effort = 0.4f;
            ctx.GlowBoost = 0.6f;
            ctx.HeadTilt = SandseaDirector.HeadTiltMax * 0.7f * (1f - SandseaDirector.Progress(PhaseTime(ctx), SandseaDirector.DashRoarHold - 8, 8));
            if (CueEnter(ctx)) {
                ctx.EyeFlash = 1f;
                ctx.EyeTint = SandseaVfx.FinGlow;
                SandseaVfx.RoarBlast(ctx.Owner.SnoutWorld(70f));
            }
            if (IsServer && PhaseTime(ctx) >= SandseaDirector.DashRoarHold) {
                SetPhase(ctx, FirstDashPhase);
            }
        }

        /// <summary>前摇:收速、弓身、张口,头转向玩家;锁向那一拍之后只朝锁定航向修正</summary>
        private void RunWindup(SandseaStateContext ctx, int index) {
            NPC npc = ctx.Npc;
            int t = PhaseTime(ctx);
            float k = SandseaDirector.Progress(t, 0, SandseaDirector.DashWindup);
            bool locked = t >= SandseaDirector.DashLockAt;
            float aim = locked ? ctx.LockedAngle : ToTarget(ctx);
            SteerHeading(ctx, aim, MathHelper.Lerp(WindupEntrySpeed, SandseaDirector.DashWindupSpeed, k), 1.2f);
            ctx.Curl = 0.5f * k;
            ctx.JawOpen = 0.6f * k;
            ctx.Effort = 0.35f;
            ctx.GlowBoost = 0.3f + 0.5f * k;
            ctx.HeadTilt = -0.15f * k;

            if (AtPhase(ctx, SandseaDirector.DashLockAt)) {
                ctx.EyeFlash = 1f;
                ctx.EyeTint = SandseaVfx.FinGlow;
                SandseaVfx.Sound(SoundID.Zombie7 with { Pitch = -0.2f, Volume = 0.8f, MaxInstances = 2 }, npc.Center);
                if (IsServer) {
                    float heading = Heading(ctx);
                    float diff = MathHelper.WrapAngle(ToTarget(ctx) - heading);
                    ctx.LockedAngle = heading + MathHelper.Clamp(diff, -DashAimClamp, DashAimClamp);
                    if (index == SandseaDirector.DashCount - 1) {
                        SpawnEscorts(ctx);
                    }
                    MarkNetUpdate(ctx);
                }
            }
            if (locked && index == SandseaDirector.DashCount - 1) {
                ctx.EscortHold = true;
            }
            if (IsServer && t >= SandseaDirector.DashWindup) {
                SetPhase(ctx, ctx.Combo + 1);
            }
        }

        private void RunFly(SandseaStateContext ctx, int index) {
            NPC npc = ctx.Npc;
            int t = PhaseTime(ctx);
            float speed = SandseaDirector.DashSpeed * MathHelper.Clamp((t + 1f) / SandseaDirector.DashRamp, 0f, 1f);
            npc.velocity = ctx.LockedAngle.ToRotationVector2() * speed;
            ctx.Mode = SandseaMoveMode.Direct;
            ctx.Effort = 0.25f;
            ctx.JawOpen = 0.9f;
            ctx.GlowBoost = 0.8f;
            bool last = index == SandseaDirector.DashCount - 1;
            ctx.EscortHold = last;

            if (CueEnter(ctx)) {
                ctx.ShakeStrength = 0.5f;
                SandseaVfx.Sound(SoundID.DD2_WyvernDiveDown with { Volume = 1f, Pitch = -0.3f, MaxInstances = 2 }, npc.Center);
                SandseaVfx.Shake(npc.Center, 5f, 2000f);
            }
            if (last && IsServer) {
                for (int k = 0; k < SandseaDirector.NeedleCount; k++) {
                    int at = (int)((k + 0.5f) * SandseaDirector.DashFly / SandseaDirector.NeedleCount);
                    if (AtPhase(ctx, at)) {
                        SpawnNeedle(ctx, k);
                    }
                }
            }
            if (IsServer && t >= SandseaDirector.DashFly) {
                SetPhase(ctx, ctx.Combo + 1);
            }
        }

        /// <summary>收速 DashBrake 帧,之后朝玩家掉头,至少转 DashTurnMin 帧、至多 DashTurnMax 帧,航向对上玩家就进下一冲</summary>
        private void RunTurn(SandseaStateContext ctx, int index) {
            int t = PhaseTime(ctx);
            bool last = index == SandseaDirector.DashCount - 1;
            if (t < SandseaDirector.DashBrake) {
                SteerHeading(ctx, Heading(ctx), SandseaDirector.DashBrakeSpeed, BrakeAccel);
                ctx.Effort = 0.5f;
                if (IsServer && last && t >= SandseaDirector.DashBrake - 1) {
                    SetPhase(ctx, ExitPhase);
                }
                return;
            }
            SteerHeading(ctx, ToTarget(ctx), SandseaDirector.DashBrakeSpeed, 0.6f);
            if (!IsServer) {
                return;
            }
            int turning = t - SandseaDirector.DashBrake;
            bool aligned = Math.Abs(MathHelper.WrapAngle(ToTarget(ctx) - Heading(ctx))) < SandseaDirector.DashTurnAlign;
            if ((turning >= SandseaDirector.DashTurnMin && aligned) || turning >= SandseaDirector.DashTurnMax) {
                SetPhase(ctx, ctx.Combo + 1);
            }
        }

        /// <summary>双数针瞄玩家此刻的位置,单数针瞄提前点,站着不动和直线跑都会被其中一种打到</summary>
        private static void SpawnNeedle(SandseaStateContext ctx, int k) {
            Player target = ctx.Target;
            Vector2 pos = ctx.Owner.Joints[1];
            Vector2 aim = target.Center;
            if (k % 2 == 1) {
                aim += target.velocity * SandseaDirector.NeedleLeadFrames;
            }
            Vector2 dir = (aim - pos).SafeNormalize(Vector2.UnitY);
            Shoot<SandseaVenomNeedle>(ctx, pos, dir * SandseaDirector.NeedleStartSpeed, SandseaDirector.DmgFang, SandseaVenomNeedle.ModeTrail);
        }

        /// <summary>上下各一列沙鲨,ai[2] 是带符号的队形位,种类各自随机</summary>
        private static void SpawnEscorts(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            for (int k = 1; k <= SandseaDirector.EscortPerSide; k++) {
                for (int s = -1; s <= 1; s += 2) {
                    Shoot<SandseaEscortShark>(ctx, npc.Center, Vector2.Zero, SandseaDirector.DmgShark, Main.rand.Next(4), npc.whoAmI, s * k);
                }
            }
        }
    }
}
