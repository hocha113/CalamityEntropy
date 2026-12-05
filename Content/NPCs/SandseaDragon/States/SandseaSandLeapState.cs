using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 一阶段 1 沙海大跳:沙下疾游到玩家前进方向前方 60 格外,收速抬头、沙面喷涌(策划删了预警线,这是唯一的预告),
    /// 朝玩家高弧跃起,在空中走完抛物线后头朝下钻回沙里,入沙时朝玩家方向 120 度扇面散射 6 发毒牙;入沙后沙下掉头再跳一次,共两跳
    /// 子阶段:0 疾游 1 一跳前摇 2 一跳腾空 3 沙下掉头 4 二跳前摇 5 二跳腾空 6 收尾
    /// SideDir 存玩家的前进方向,LockedVelocity 存出手那一拍的弹道初速
    /// </summary>
    [VaultState((int)SandseaStateIndex.SandLeap, typeof(SandseaStateContext))]
    public class SandseaSandLeapState : SandseaStateBase
    {
        private const int RushPhase = 0;
        private const int Windup1 = 1;
        private const int Air1 = 2;
        private const int TurnPhase = 3;
        private const int Windup2 = 4;
        private const int Air2 = 5;
        private const int ExitPhase = 6;

        /// <summary>下落速度超过它就张口咬下</summary>
        private const float BiteFallSpeed = 6f;
        /// <summary>前摇时喷涌点沿弹道方向前移的帧数,喷涌落在头将破出的那片沙面</summary>
        private const float OmenLeadFrames = 6f;

        public override SandseaStateIndex StateIndex => SandseaStateIndex.SandLeap;

        /// <summary>本跳已经离开过沙子,入沙的溅射只放一次,都是纯本地闩锁</summary>
        private bool leftSand;
        private bool splashed;

        public override Vector2 AnchorFor(SandseaStateContext ctx) => LaunchPoint(ctx, AheadOfTarget(ctx));

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            leftSand = false;
            splashed = false;
            if (IsServer) {
                ctx.SideDir = AheadOfTarget(ctx);
                MarkNetUpdate(ctx);
            }
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            switch (ctx.Combo) {
                case RushPhase:
                    RunRush(ctx);
                    break;
                case Windup1:
                case Windup2:
                    RunWindup(ctx, ctx.Combo == Windup2);
                    break;
                case Air1:
                case Air2:
                    RunAir(ctx, ctx.Combo == Air2);
                    break;
                case TurnPhase:
                    RunTurn(ctx);
                    break;
                default:
                    Swim(ctx, base.AnchorFor(ctx), SandseaDirector.SwimSpeed);
                    if (IsServer && PhaseTime(ctx) >= SandseaDirector.LeapExitFrames) {
                        return EndAttack(ctx);
                    }
                    break;
            }
            return null;
        }

        private static Vector2 LaunchPoint(SandseaStateContext ctx, int ahead) {
            float x = ctx.Target.Center.X + ahead * SandseaDirector.LeapLaunchDist;
            return new Vector2(x, SurfaceAt(ctx, x) + SandseaDirector.LeapRushDepth);
        }

        /// <summary>沙下疾游到起跳点,身体绷直</summary>
        private void RunRush(SandseaStateContext ctx) {
            Vector2 launch = LaunchPoint(ctx, ctx.SideDir);
            Swim(ctx, launch, SandseaDirector.LeapRushSpeed, 1.2f);
            ctx.Effort = 0.6f;
            if (IsServer && (Vector2.Distance(ctx.Npc.Center, launch) < SandseaDirector.LeapRushReach || PhaseTime(ctx) >= SandseaDirector.LeapRushMax)) {
                SetPhase(ctx, Windup1);
            }
        }

        /// <summary>前摇:收速、头转向弹道方向,头上那片沙面越喷越急;出手那一拍权威端定弹道</summary>
        private void RunWindup(SandseaStateContext ctx, bool second) {
            NPC npc = ctx.Npc;
            int length = second ? SandseaDirector.Leap2Windup : SandseaDirector.LeapWindup;
            float t = SandseaDirector.Progress(PhaseTime(ctx), 0, length);
            Vector2 launch = LeapFor(ctx, second);
            SteerHeading(ctx, launch.ToRotation(), SandseaDirector.LeapWindupSpeed, 0.9f, SandseaDirector.BuriedTurnRadius);
            DeclareOmen(ctx, npc.Center.X + launch.X * OmenLeadFrames, 0.35f + 0.65f * t);
            ctx.JawOpen = 0.5f * t;
            ctx.Curl = 0.3f * t;
            ctx.HeadTilt = 0.25f * t;
            ctx.Effort = 0.4f;
            if (CueEnter(ctx)) {
                SandseaVfx.Sound(SoundID.Zombie7 with { Pitch = -0.7f, Volume = 0.7f, MaxInstances = 2 }, npc.Center);
            }
            if (IsServer && PhaseTime(ctx) >= length) {
                ctx.LockedVelocity = launch;
                npc.velocity = launch;
                SetPhase(ctx, second ? Air2 : Air1);
            }
        }

        /// <summary>腾空:只受重力的抛物线,破沙离地后再碰到沙子就是入沙;出手后一直没离开沙子算作废</summary>
        private void RunAir(SandseaStateContext ctx, bool second) {
            NPC npc = ctx.Npc;
            if (FirstSight(ctx)) {
                npc.velocity = ctx.LockedVelocity;
                leftSand = false;
                splashed = false;
                SandseaVfx.BreachSound(npc.Center, 1f);
                SandseaVfx.Sound(SoundID.DD2_WyvernDiveDown with { Volume = 0.8f, Pitch = -0.5f, MaxInstances = 2 }, npc.Center);
            }
            bool inSand = InSand(ctx);
            if (!inSand) {
                leftSand = true;
            }
            Ballistic(ctx, SandseaDirector.LeapGravity);
            ctx.Effort = 0.45f;
            //上升段背朝上拱,下落段头往下压
            ctx.Curl = MathHelper.Clamp(-npc.velocity.Y / 30f, -0.3f, 0.3f);
            ctx.JawOpen = npc.velocity.Y > BiteFallSpeed ? 0.9f : 0.35f;

            bool plunged = leftSand && inSand && npc.velocity.Y > 0f;
            if (plunged && !splashed) {
                splashed = true;
                SandseaVfx.Slam(new Vector2(npc.Center.X, SurfaceAt(ctx, npc.Center.X)), 0.7f);
            }
            if (!IsServer) {
                return;
            }
            if (!leftSand && PhaseTime(ctx) >= SandseaDirector.LeapAbortFrames) {
                SetPhase(ctx, ExitPhase);
                return;
            }
            if (plunged) {
                SpawnFangs(ctx);
                SetPhase(ctx, second ? ExitPhase : TurnPhase);
            }
        }

        /// <summary>入沙后不停,沙下疾游到本体这一侧 60 格外的起跳点,到点或超时就起二跳的前摇</summary>
        private void RunTurn(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int side = npc.Center.X >= ctx.Target.Center.X ? 1 : -1;
            Vector2 launch = LaunchPoint(ctx, side);
            Swim(ctx, launch, SandseaDirector.Leap2TurnSpeed, 1.2f);
            ctx.Effort = 0.6f;
            if (IsServer && (Vector2.Distance(npc.Center, launch) < SandseaDirector.LeapRushReach || PhaseTime(ctx) >= SandseaDirector.Leap2TurnFrames)) {
                SetPhase(ctx, Windup2);
            }
        }

        /// <summary>
        /// 弹道:弧顶高出玩家 LeapApexAbovePlayer,按沙面钳在 LeapApexMin 到 LeapApexMax,下落段穿过瞄点
        /// 一跳瞄玩家的提前点,二跳瞄玩家当前位置
        /// </summary>
        private static Vector2 LeapFor(SandseaStateContext ctx, bool second) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            Vector2 aim = target.Center;
            if (!second) {
                Vector2 lead = target.velocity * SandseaDirector.LeapLeadFrames;
                if (lead.Length() > SandseaDirector.LeapLeadMax) {
                    lead = lead.SafeNormalize(Vector2.Zero) * SandseaDirector.LeapLeadMax;
                }
                aim += lead;
            }
            float surface = SurfaceAt(ctx, npc.Center.X);
            float apexAbove = MathHelper.Clamp(surface - (target.Center.Y - SandseaDirector.LeapApexAbovePlayer), SandseaDirector.LeapApexMin, SandseaDirector.LeapApexMax);
            float apex = Math.Max(0f, npc.Center.Y - surface) + apexAbove;
            int fallback = target.Center.X >= npc.Center.X ? 1 : -1;
            return LeapVelocity(npc.Center, aim, apex, SandseaDirector.LeapGravity, SandseaDirector.LeapVxMin, SandseaDirector.LeapVxMax, fallback);
        }

        /// <summary>入沙点上方朝玩家方向散射一扇毒牙,扇面中线钳在水平线以上 FangAimMinLift</summary>
        private static void SpawnFangs(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            Vector2 origin = new Vector2(npc.Center.X, SurfaceAt(ctx, npc.Center.X) - SandseaDirector.FangSpawnLift);
            Vector2 toTarget = ctx.Target.Center - origin;
            int sx = Math.Abs(toTarget.X) > 1f ? Math.Sign(toTarget.X) : -ctx.SideDir;
            float elevation = MathF.Atan2(-toTarget.Y, Math.Abs(toTarget.X));
            elevation = Math.Max(elevation, SandseaDirector.FangAimMinLift);
            float center = sx > 0 ? -elevation : MathHelper.Pi + elevation;
            for (int i = 0; i < SandseaDirector.FangCount; i++) {
                float k = SandseaDirector.FangCount == 1 ? 0.5f : i / (float)(SandseaDirector.FangCount - 1);
                float angle = center + (k - 0.5f) * SandseaDirector.FangSpread;
                Shoot<SandseaVenomNeedle>(ctx, origin, angle.ToRotationVector2() * SandseaDirector.FangStartSpeed, SandseaDirector.DmgFang, SandseaVenomNeedle.ModeFan);
            }
        }
    }
}
