using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 转三阶段:血量锁在三阶段血线,飞到玩家侧上方喷涌白色粒子,第 40 帧大战吼、切阶段、刮起沙尘暴
    /// 同一拍在玩家朝场地中线一侧 40 格的沙面上卷起龙卷风,之后一直朝玩家喷沙鲨,本体的招式与二阶段一致
    /// 全程不可受伤也没有接触伤害
    /// </summary>
    [VaultState((int)SandseaStateIndex.FinaleShift, typeof(SandseaStateContext))]
    public class SandseaFinaleShiftState : SandseaStateBase
    {
        public override SandseaStateIndex StateIndex => SandseaStateIndex.FinaleShift;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        private const float DisplaySpeed = 18f;
        /// <summary>战吼时慢慢前滑的帧数与速度</summary>
        private const int RoarHold = 30;
        private const float RoarGlide = 3f;
        private const float SettleSpeed = 12f;

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            SandseaHostileProjectile.ClearAll();
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int roar = SandseaDirector.FinaleRoarAt;
            ctx.Invulnerable = true;
            ctx.ContactActive = false;
            ctx.GlowBoost = 1f;

            if (Timer < roar) {
                Vector2 display = ctx.Target.Center + new Vector2(ctx.SideDir * SandseaDirector.FinaleDisplayOffset.X, SandseaDirector.FinaleDisplayOffset.Y);
                Steer(ctx, display, DisplaySpeed, 1f, 200f);
                float p = SandseaDirector.Progress(Timer, 0, roar);
                ctx.WhiteBurst = 0.4f + 0.6f * p;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.3f + 0.5f * p);
                ctx.JawOpen = p;
                ctx.Effort = 0.3f;
            }
            else if (Timer < roar + RoarHold) {
                SteerHeading(ctx, Heading(ctx), RoarGlide, 1.2f);
                ctx.WhiteBurst = 0.35f;
                ctx.JawOpen = 1f;
                ctx.Effort = 0.4f;
                ctx.HeadTilt = SandseaDirector.HeadTiltMax * 0.8f;
            }
            else {
                Steer(ctx, base.AnchorFor(ctx), SettleSpeed, 0.6f, SandseaDirector.HubFlyArrive);
            }

            if (At(roar)) {
                if (IsServer) {
                    ctx.Phase = 3;
                    ctx.AttackIndex = 0;
                    float x = TornadoX(ctx);
                    float floor = SandseaTerrain.Surface(x, ctx.Target.Center.Y);
                    Shoot<SandseaMaelstrom>(ctx, new Vector2(x, floor - SandseaDirector.MaelstromHeight / 2f), Vector2.Zero, SandseaDirector.DmgTornado, npc.whoAmI, x, floor);
                    SandseaWeather.Start();
                    MarkNetUpdate(ctx);
                }
                ctx.EyeFlash = 1f;
                ctx.ShakeStrength = 1f;
                SandseaVfx.RoarBlast(ctx.Owner.SnoutWorld(70f));
            }

            if (IsServer && Timer >= SandseaDirector.FinaleDuration) {
                return new SandseaHubState();
            }
            return null;
        }

        /// <summary>龙卷立在玩家朝场地中线的一侧,离边界旋风留出 TornadoWallMargin</summary>
        private static float TornadoX(SandseaStateContext ctx) {
            float toward = Math.Sign(ctx.ArenaCenterX - ctx.Target.Center.X);
            if (toward == 0f) {
                toward = -ctx.SideDir;
            }
            float x = ctx.Target.Center.X + toward * SandseaDirector.TornadoOffset;
            float limit = Math.Max(0f, ctx.ArenaHalfWidth - SandseaDirector.TornadoWallMargin);
            return MathHelper.Clamp(x, ctx.ArenaCenterX - limit, ctx.ArenaCenterX + limit);
        }
    }
}
