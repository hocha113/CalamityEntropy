using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>长枪墙(每40帧按6方向轮换生成23支一排的预判长枪墙)</summary>
    [VaultState((int)SunStateIndex.LanceWall, typeof(SunStateContext))]
    public class SunLanceWallState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.LanceWall;
        public const float WallFollowMult = 0.4f; //跟随速度倍率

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

        /// <summary>按6种方向轮换生成一排长枪(仅服务端生成弹幕)</summary>
        private static void SpawnWall(SunStateContext ctx, int wall, bool misted) {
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
                Shoot<SunGoddessLance>(ctx, origin, Vector2.Zero, SunDirector.DmgLance, aim.ToRotation(), t, misted ? 1f : 0f);
            }
        }
    }
}
