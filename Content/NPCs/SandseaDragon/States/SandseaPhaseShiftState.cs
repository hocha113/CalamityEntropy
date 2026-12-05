using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 转二阶段:清掉自己的弹幕,游到玩家侧上方的展示位,第 60 帧大战吼、背鳍亮起、眼放蓝光并切阶段
    /// 二阶段起沙龙常态不再钻地,吼完直接留在空中游向空中锚点;全程不可受伤也没有接触伤害,轮换序号归零
    /// </summary>
    [VaultState((int)SandseaStateIndex.PhaseShift, typeof(SandseaStateContext))]
    public class SandseaPhaseShiftState : SandseaStateBase
    {
        public override SandseaStateIndex StateIndex => SandseaStateIndex.PhaseShift;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        /// <summary>展示位在玩家一侧的横向距离</summary>
        private const float DisplaySide = 420f;
        private const float DisplaySpeed = 15f;
        /// <summary>战吼时慢慢前滑的帧数与速度</summary>
        private const int RoarHold = 30;
        private const float RoarGlide = 3f;
        /// <summary>吼完游向空中锚点的速度</summary>
        private const float SettleSpeed = 12f;

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            SandseaHostileProjectile.ClearAll();
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int burst = SandseaDirector.ShiftBurstFrame;
            ctx.Invulnerable = true;
            ctx.ContactActive = false;

            if (Timer < burst) {
                float x = ctx.Target.Center.X + ctx.SideDir * DisplaySide;
                Vector2 display = new Vector2(x, SurfaceAt(ctx, x) - SandseaDirector.ShiftDisplayHeight);
                Steer(ctx, display, DisplaySpeed, 0.8f, 200f);
                float charge = SandseaDirector.Progress(Timer, 0, burst);
                ctx.GlowBoost = 0.5f * charge;
                ctx.JawOpen = 0.4f * charge;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.4f * charge);
            }
            else if (Timer < burst + RoarHold) {
                SteerHeading(ctx, Heading(ctx), RoarGlide, 1.2f);
                ctx.JawOpen = 1f;
                ctx.GlowBoost = 1f;
                ctx.Effort = 0.4f;
                ctx.HeadTilt = SandseaDirector.HeadTiltMax * 0.8f;
            }
            else {
                Steer(ctx, base.AnchorFor(ctx), SettleSpeed, 0.6f, SandseaDirector.HubFlyArrive);
                ctx.GlowBoost = 1f - SandseaDirector.Progress(Timer, burst + RoarHold, 30) * 0.25f;
            }

            if (At(burst)) {
                if (IsServer) {
                    ctx.Phase = Math.Max(ctx.Phase, 2);
                    ctx.AttackIndex = 0;
                    SandseaHostileProjectile.ClearAll();
                    MarkNetUpdate(ctx);
                }
                ctx.EyeFlash = 1f;
                ctx.ShakeStrength = 1f;
                SandseaVfx.RoarBlast(ctx.Owner.SnoutWorld(70f));
                for (int k = 0; k <= SandseaDirector.SegmentCount; k++) {
                    SandseaVfx.FinSparks(ctx.Owner.Joints[k], 8, 9f);
                }
            }

            if (IsServer && Timer >= SandseaDirector.ShiftDuration) {
                return new SandseaHubState();
            }
            return null;
        }
    }
}
