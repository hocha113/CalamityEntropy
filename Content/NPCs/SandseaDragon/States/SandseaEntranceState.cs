using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 登场:沙面震动、两侧边界旋风升起,从玩家一侧 35 格处破沙,高跃过玩家头顶,弧顶高出沙面 40 格
    /// 到弧顶前 4 帧起滞空 34 帧:几乎悬停、仰头张口长吼,三道空气冲击环扫开,随后落回另一侧的沙里
    /// 全程不可受伤也没有接触伤害
    /// </summary>
    [VaultState((int)SandseaStateIndex.Entrance, typeof(SandseaStateContext))]
    public class SandseaEntranceState : SandseaStateBase
    {
        public override SandseaStateIndex StateIndex => SandseaStateIndex.Entrance;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        /// <summary>破沙前沙下预备位的深度</summary>
        private const float PoiseDepth = 170f;
        /// <summary>破沙前的预备游速,慢慢浮到破沙点下方</summary>
        private const float PoiseSpeed = 6f;
        /// <summary>沙下的第一声低吼在第 24 帧</summary>
        private const int GrowlAt = 24;
        /// <summary>弧顶判定至少在出手后这么多帧,出手那几帧竖直速度还没稳定</summary>
        private const int HangEarliest = 8;
        /// <summary>落回沙里的判定至少在出手后这么多帧</summary>
        private const int LandEarliest = 40;

        /// <summary>进入滞空的帧,纯本地,-1 为还没到弧顶</summary>
        private int hangAt = -1;

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            hangAt = -1;
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int leapAt = SandseaDirector.EntranceLeapAt;
            ctx.Invulnerable = true;
            ctx.ContactActive = false;
            float breachX = ctx.Target.Center.X + ctx.SideDir * SandseaDirector.EntranceBreachDist;

            if (At(1) && IsServer) {
                for (int side = -1; side <= 1; side += 2) {
                    Shoot<SandseaArenaWall>(ctx, new Vector2(ctx.ArenaCenterX + side * ctx.ArenaHalfWidth, ctx.ArenaFloorY), Vector2.Zero,
                        SandseaDirector.DmgWall, npc.whoAmI, side);
                }
            }

            if (Timer < leapAt) {
                //沙下慢慢浮到破沙点正下方停住,沙面越喷越急
                Swim(ctx, new Vector2(breachX, SurfaceAt(ctx, breachX) + PoiseDepth), PoiseSpeed);
                DeclareOmen(ctx, breachX, SandseaDirector.Progress(Timer, 6, leapAt - 6));
                if (At(GrowlAt)) {
                    SandseaVfx.Roar(npc.Center, false);
                }
                return null;
            }

            if (At(leapAt)) {
                //上升段走完正好到玩家头顶,弧顶高出沙面 EntranceApex,下落段落向另一侧
                float surface = SurfaceAt(ctx, npc.Center.X);
                float depth = Math.Max(0f, npc.Center.Y - surface);
                float vy = MathF.Sqrt(2f * SandseaDirector.Gravity * (SandseaDirector.EntranceApex + depth));
                float vx = (ctx.Target.Center.X - npc.Center.X) / (vy / SandseaDirector.Gravity);
                npc.velocity = new Vector2(MathHelper.Clamp(vx, -SandseaDirector.EntranceMaxHorizontalSpeed, SandseaDirector.EntranceMaxHorizontalSpeed), -vy);
                SandseaVfx.BreachSound(npc.Center, 1f);
                SandseaVfx.SandBurst(new Vector2(npc.Center.X, surface), 2.8f, new Vector2(0f, -3f));
                SandseaVfx.Shake(npc.Center, 6f);
                MarkNetUpdate(ctx);
            }

            if (hangAt < 0 && Timer > leapAt + HangEarliest && npc.velocity.Y > -SandseaDirector.Gravity * SandseaDirector.HangLead) {
                hangAt = Timer;
                ctx.EyeFlash = 1f;
                SandseaVfx.RoarBlast(ctx.Owner.SnoutWorld(70f));
            }

            bool hanging = hangAt >= 0 && Timer < hangAt + SandseaDirector.HangFrames;
            if (hanging) {
                //滞空:重力几乎为零,竖直速度钳住,横向慢慢收,整条身体在空中拱成一道弧
                npc.velocity.X *= SandseaDirector.HangDrag;
                npc.velocity.Y = MathHelper.Clamp(npc.velocity.Y + SandseaDirector.HangGravity, -SandseaDirector.HangMaxVerticalSpeed, SandseaDirector.HangMaxVerticalSpeed);
                ctx.Mode = SandseaMoveMode.Direct;
                float k = SandseaDirector.Progress(Timer, hangAt, SandseaDirector.HangFrames);
                ctx.JawOpen = 1f;
                ctx.HeadTilt = SandseaDirector.HeadTiltMax * (1f - 0.4f * k);
                ctx.Curl = 0.45f;
                ctx.Effort = 0.3f;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.55f * (1f - k));
            }
            else {
                Ballistic(ctx);
                ctx.Effort = 0.5f;
                ctx.Curl = 0.35f * SandseaDirector.Progress(Timer, leapAt + 10, 30);
                ctx.JawOpen = hangAt >= 0 ? 0.35f : 0.2f;
            }

            bool landed = Timer > leapAt + LandEarliest && npc.velocity.Y > 0f && InSand(ctx);
            if (IsServer && (landed || Timer >= SandseaDirector.EntranceTimeout)) {
                return new SandseaHubState();
            }
            return null;
        }
    }
}
