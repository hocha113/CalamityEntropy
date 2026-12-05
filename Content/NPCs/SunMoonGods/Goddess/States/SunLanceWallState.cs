using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 空灵长枪二(长枪墙),对应原版专家档 case 7:每 40 帧一排,6 排依次从 左、右、左上、右上、左下、右下 压来
    /// 每排 23 支、间距 72,排长 1584,离玩家 792 起(原版 19 支、间距 54、排长 975);每支朝玩家速度 20 帧后的预判点偏 75%
    /// 公平阀:每支定 60 帧再飞,排与排的方向固定轮换,枪间缺口 64 像素
    /// </summary>
    [VaultState((int)SunStateIndex.LanceWall, typeof(SunStateContext))]
    public class SunLanceWallState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.LanceWall;
        /// <summary>原版墙招跟随只用 0.4 倍速度</summary>
        public const float WallFollowMult = 0.4f;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Target.Center + SunDirector.LanceAnchor;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int active = SunDirector.WallCount * SunDirector.WallInterval;
            Follow(ctx, SunDirector.LanceAnchor, WallFollowMult);
            bool casting = Timer < active;
            ctx.ArmLeft = casting ? 4 : 0;
            ctx.ArmRight = ctx.ArmLeft;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, casting ? 0.75f : 0.4f);
            ctx.WingPose = casting ? -0.6f : 0f;

            int wall = Every(0, active, SunDirector.WallInterval);
            if (wall >= 0) {
                SpawnWall(ctx, wall, false);
                SunVfx.Sound(SoundID.Item162, npc.Center);
                ctx.HaloPulse = Math.Max(ctx.HaloPulse, 0.6f);
            }
            return Timer >= active + SunDirector.WallTail(ctx.Phase) ? EndAttack(ctx) : null;
        }

        /// <summary>按原版 case 7 的 6 种站位放一排长枪,wall 取模轮换;只有权威端真正生成</summary>
        public static void SpawnWall(SunStateContext ctx, int wall, bool misted) {
            Player target = ctx.Target;
            if (ctx.Npc.Distance(target.Center) > 3200f) {
                return;
            }
            float length = SunDirector.WallLength;
            float spacing = SunDirector.WallSpacing;
            float offset = SunDirector.WallDiagonalOffset;
            float diagonal = SunDirector.WallDiagonalLength;
            Vector2 center = target.Center;
            Vector2 line;
            Vector2 dir;
            switch (wall % 6) {
                case 0:
                    center += new Vector2(-length / 2f, 0f);
                    line = new Vector2(0f, length);
                    dir = Vector2.UnitX;
                    break;
                case 1:
                    center += new Vector2(length / 2f, spacing / 2f);
                    line = new Vector2(0f, length);
                    dir = -Vector2.UnitX;
                    break;
                case 2:
                    center += new Vector2(-length, -length) * offset;
                    line = new Vector2(length * diagonal, 0f);
                    dir = new Vector2(1f, 1f);
                    break;
                case 3:
                    center += new Vector2(length * offset + spacing / 2f, -length * offset);
                    line = new Vector2(-length * diagonal, 0f);
                    dir = new Vector2(-1f, 1f);
                    break;
                case 4:
                    center += new Vector2(-length, length) * offset;
                    line = new Vector2(length * diagonal, 0f);
                    dir = center.DirectionTo(target.Center);
                    break;
                default:
                    center += new Vector2(length * offset + spacing / 2f, length * offset);
                    line = new Vector2(-length * diagonal, 0f);
                    dir = center.DirectionTo(target.Center);
                    break;
            }
            int segments = SunDirector.WallSegments;
            for (int i = 0; i <= segments; i++) {
                float t = i / (float)segments;
                Vector2 origin = center + line * (t - 0.5f);
                Vector2 predicted = target.Center + target.velocity * SunDirector.WallAimLead * t;
                Vector2 aim = Vector2.Lerp(dir, origin.DirectionTo(predicted), SunDirector.WallAimBlend).SafeNormalize(Vector2.UnitY);
                Shoot<SunGoddessLance>(ctx, origin, Vector2.Zero, SunDirector.DmgProj, aim.ToRotation(), t, misted ? 1f : 0f);
            }
        }
    }
}
