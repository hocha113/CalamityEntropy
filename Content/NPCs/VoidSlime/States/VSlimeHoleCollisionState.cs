using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 黑洞对撞:头顶22格悬停,分轮在两侧40格生成双黑洞绕转对撞炸出15发辉星
    /// 旋转结束前20帧锁定连线预警(运动与对撞见VSlimeCollideHole)
    /// </summary>
    [VaultState((int)VSlimeStateIndex.HoleCollision, typeof(VSlimeStateContext))]
    public class VSlimeHoleCollisionState : VSlimeStateBase
    {
        private const int Lead = 24;
        private const float Perch = 22f * VSlimeDirector.Tile;
        private const float SweepMin = MathHelper.Pi * 0.75f; //绕转135-270度(弧度)
        private const float SweepMax = MathHelper.Pi * 1.5f;
        private const int Impact = VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit + VSlimeDirector.CollideRush;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.HoleCollision;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, Perch);

        private static int RoundStart(int k) => Lead + k * VSlimeDirector.CollideCycle;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int end = RoundStart(VSlimeDirector.CollideRounds) + 10;
            Hover(ctx, OverheadAnchor(ctx, Perch), 12f, 0.08f, 200f);

            //每轮起手发光预警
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

        /// <summary>以当前玩家位置为枢轴生成双黑洞(仅服务端随机角度)</summary>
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
