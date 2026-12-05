using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 星辰利箭:传送到玩家周围,一秒内流水般朝玩家连射 12 发星云箭矢;随即传送到玩家前进方向附近,再连射 15 发;一阶段重复 4 次,二阶段 3 次
    /// 二阶段每一发都是十字齐射:一支瞄准玩家,另外三支与它成十字,随着玩家移动整个十字跟着转
    /// 传送走宿主的星门闪现,出发点与落点各亮一次星门,落地后一小段没有接触伤害
    /// </summary>
    [VaultState((int)VSlimeStateIndex.StarArrows, typeof(VSlimeStateContext))]
    public class VSlimeStarArrowsState : VSlimeStateBase
    {
        private static int BlinkFrames => VSlimeDirector.TeleportOut + VSlimeDirector.TeleportIn;
        private static int Half => BlinkFrames + VSlimeDirector.ArrowVolleyFrames;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.StarArrows;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            Reseed(ctx);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int halves = VSlimeDirector.ArrowRounds(ctx.Phase) * 2;
            if (Timer >= halves * Half + 20) {
                return EndAttack(ctx);
            }
            int h = Math.Min(Timer / Half, halves - 1);
            int local = Timer - h * Half;
            Direct(ctx);
            npc.velocity *= 0.85f;
            ctx.RimGlow = 0.5f;

            if (At(h * Half) && h < halves) {
                Teleport(ctx, h);
            }
            int count = h % 2 == 0 ? VSlimeDirector.ArrowVolleyA : VSlimeDirector.ArrowVolleyB;
            int interval = Math.Max(1, VSlimeDirector.ArrowVolleyFrames / count);
            int shot = Every(h * Half + BlinkFrames, interval, count);
            if (shot >= 0) {
                Fire(ctx, h, shot);
            }
            if (local >= BlinkFrames) {
                ctx.Squash = 0.12f * MathF.Sin(local * 0.9f);
            }
            return null;
        }

        /// <summary>偶数次传到玩家身边随机方位,奇数次传到玩家前进方向的前方;落点收进限制圈</summary>
        private static void Teleport(VSlimeStateContext ctx, int h) {
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, h + 1);
            Player target = ctx.Target;
            Vector2 dest;
            if (h % 2 == 0 || target.velocity.LengthSquared() < 9f) {
                dest = target.Center + rng.NextFloat(MathHelper.TwoPi).ToRotationVector2() * VSlimeDirector.ArrowTeleportDistance;
            }
            else {
                Vector2 ahead = target.velocity.SafeNormalize(Vector2.UnitX);
                dest = target.Center + ahead.RotatedBy(rng.NextFloat(-0.45f, 0.45f)) * VSlimeDirector.ArrowTeleportDistance * 1.15f;
            }
            ctx.Owner.StartBlink(VSlimeDirector.ClampToArena(ctx, dest, 160f));
        }

        /// <summary>每发朝玩家当前位置,方向按正弦轻轻摆,连起来像一股水流;二阶段四向十字</summary>
        private static void Fire(VSlimeStateContext ctx, int h, int shot) {
            NPC npc = ctx.Npc;
            ctx.Owner.KickSpring(0.08f);
            VSlimeVfx.Sound(Terraria.ID.SoundID.Item117 with { Volume = 0.35f, Pitch = 0.5f + shot * 0.02f, MaxInstances = 6 }, npc.Center);
            if (!IsServer) {
                return;
            }
            float aim = (ctx.Target.Center - npc.Center).ToRotation() + 0.1f * MathF.Sin(shot * 0.9f + h);
            int arms = ctx.Phase >= VSlimeForm.Singularity ? 4 : 1;
            for (int k = 0; k < arms; k++) {
                Vector2 dir = (aim + MathHelper.PiOver2 * k).ToRotationVector2();
                Shoot<VSlimeNebulaArrow>(ctx, npc.Center + dir * 40f, dir * VSlimeDirector.ArrowSpeed, VSlimeDirector.DmgNebulaArrow);
            }
        }
    }
}
