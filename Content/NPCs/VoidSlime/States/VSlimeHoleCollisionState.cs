using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 黑洞对撞:死兆星悬在玩家头顶 22 格,每一轮在玩家两侧 40 格、随机方向上对称地放出两个黑洞
    /// 两个黑洞用 40 帧绕玩家极速转 135 到 270 度,转完立刻对撞,撞点炸出一圈 15 发彩虹辉星;撞完 30 帧开下一轮,共 5 轮
    /// 黑洞的运动、追踪与对撞路线都在 VSlimeCollideHole 里;这里只掷起始角与转角并交代死兆星的姿态
    /// 公平阀:对撞路线在旋转结束前 20 帧锁死并亮出来,连冲撞共 36 帧可读;两次对撞之间留 30 帧
    /// </summary>
    [VaultState((int)VSlimeStateIndex.HoleCollision, typeof(VSlimeStateContext))]
    public class VSlimeHoleCollisionState : VSlimeStateBase
    {
        private const int Lead = 24;
        private const float Perch = 22f * VSlimeDirector.Tile;
        /// <summary>每轮绕转 135 到 270 度,方向随机</summary>
        private const float SweepMin = MathHelper.Pi * 0.75f;
        private const float SweepMax = MathHelper.Pi * 1.5f;
        private const int Impact = VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit + VSlimeDirector.CollideRush;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.HoleCollision;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, Perch);

        private static int RoundStart(int k) => Lead + k * VSlimeDirector.CollideCycle;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int end = RoundStart(VSlimeDirector.CollideRounds) + 10;
            Hover(ctx, OverheadAnchor(ctx, Perch), 12f, 0.08f, 200f);

            //每轮开头死兆星先亮一下再把黑洞甩出去,撞击那一拍跟着抖
            int local = Timer >= Lead && Timer < RoundStart(VSlimeDirector.CollideRounds) ? (Timer - Lead) % VSlimeDirector.CollideCycle : -1;
            if (local >= 0) {
                ctx.BodyGlow = 0.5f * (1f - VSlimeDirector.Progress(local, 0, VSlimeDirector.CollideSpawn));
                ctx.RimGlow = 0.6f;
            }
            else {
                ctx.BodyGlow = 0.3f * VSlimeDirector.Progress(Timer, 0, Lead);
            }

            int round = Every(Lead, VSlimeDirector.CollideCycle, VSlimeDirector.CollideRounds);
            if (round >= 0) {
                ctx.Pulse = Math.Max(ctx.Pulse, 0.55f);
                ctx.Owner.KickSpring(0.25f);
                VSlimeVfx.Cue("soulshine", npc.Center, 0.7f, 0.6f, 2);
                SpawnPair(ctx);
            }
            if (Every(Lead + Impact, VSlimeDirector.CollideCycle, VSlimeDirector.CollideRounds) >= 0) {
                ctx.Owner.KickSpring(-0.2f);
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>枢轴取玩家此刻的位置,起始角与转角只在权威端掷,写进两颗黑洞的 ai</summary>
        private static void SpawnPair(VSlimeStateContext ctx) {
            if (!IsServer) {
                return;
            }
            Vector2 pivot = ctx.Target.Center;
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            float sweep = Main.rand.NextFloat(SweepMin, SweepMax) * (Main.rand.NextBool() ? 1f : -1f);
            for (int side = 0; side < 2; side++) {
                Vector2 pos = pivot + (start + side * MathHelper.Pi).ToRotationVector2() * VSlimeDirector.CollideDistance;
                Shoot<VSlimeCollideHole>(ctx, pos, pivot, VSlimeDirector.DmgCollideHole, start, sweep, side);
            }
        }
    }
}
