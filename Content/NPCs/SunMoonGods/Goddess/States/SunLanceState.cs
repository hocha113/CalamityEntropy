using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>空灵长枪一(环绕玩家每4帧放30支预判长枪,收尾随机8方向摆16支平行长枪排)</summary>
    [VaultState((int)SunStateIndex.Lance, typeof(SunStateContext))]
    public class SunLanceState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Lance;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Target.Center + SunDirector.LanceAnchor;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int emit = SunDirector.LanceEmitFrames;
            Follow(ctx, SunDirector.LanceAnchor);
            bool casting = Timer < emit;
            ctx.ArmLeft = ArmCast(Timer, 0, emit + 6);
            ctx.ArmRight = ctx.ArmLeft;
            float cast = casting ? SunDirector.Progress(Timer, 6, 20) : 0f;
            ctx.CastLeft = cast;
            ctx.CastRight = cast;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.5f + 0.35f * cast);

            if (At(0)) {
                SunVfx.Sound(SoundID.Item162, npc.Center);
            }
            int k = Every(0, emit, SunDirector.LanceInterval);
            if (k >= 0) {
                float hue = Timer / (float)emit;
                if (npc.Distance(ctx.Target.Center) <= 2400f) {
                    RingLance(ctx, ctx.Target, k, hue);
                }
                if (IsServer) {
                    for (int i = 0; i < Main.maxPlayers; i++) {
                        if (npc.Boss_CanShootExtraAt(i, k % 3, 3, 2400f)) {
                            RingLance(ctx, Main.player[i], k, hue);
                        }
                    }
                }
            }
            if (At(emit)) {
                if (IsServer) {
                    ctx.LockedAngle = MathHelper.TwoPi * Main.rand.Next(SunDirector.LanceRowDirections) / SunDirector.LanceRowDirections;
                    SpawnRow(ctx, ctx.LockedAngle);
                    MarkNetUpdate(ctx);
                }
                SunVfx.Sound(SoundID.Item162 with { Pitch = 0.25f }, ctx.Target.Center);
                ctx.HaloPulse = Math.Max(ctx.HaloPulse, 0.6f);
            }
            int end = Math.Max(emit + SunDirector.LanceTail(ctx.Phase), emit + SunDirector.LanceTelegraphFrames + 6);
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>在玩家指定方向40格外生成16支平行长枪排</summary>
        private static void SpawnRow(SunStateContext ctx, float angle) {
            Vector2 dir = angle.ToRotationVector2();
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            Vector2 rowCenter = ctx.Target.Center + dir * SunDirector.LanceRowDistance;
            int count = SunDirector.LanceRowCount;
            float spacing = SunDirector.LanceRowLength / (count - 1);
            float aim = (-dir).ToRotation();
            for (int i = 0; i < count; i++) {
                Vector2 pos = rowCenter + normal * (i - (count - 1) * 0.5f) * spacing;
                Shoot<SunGoddessLance>(ctx, pos, Vector2.Zero, SunDirector.DmgLance, aim, i / (float)(count - 1));
            }
        }

        private static void RingLance(SunStateContext ctx, Player player, int k, float hue) {
            int dirs = SunDirector.LanceDirections;
            Vector2 dir = Vector2.UnitX.RotatedBy(MathHelper.Pi / (dirs * 2) + k * (MathHelper.Pi / dirs));
            Vector2 center = player.Center;
            Vector2 vel = player.velocity;
            if (Vector2.Dot(vel.SafeNormalize(Vector2.UnitY), dir) > 0f) {
                dir = -dir;
            }
            float dist = SunDirector.LanceSpawnDistance;
            Vector2 aimAt = center + vel * SunDirector.LanceAimLead;
            Vector2 spawn = center + dir * dist - vel * SunDirector.LanceSpawnBack;
            if (spawn.Distance(center) < dist) {
                Vector2 away = center - spawn;
                if (away == Vector2.Zero) {
                    away = dir;
                }
                spawn = center - Vector2.Normalize(away) * dist;
            }
            Shoot<SunGoddessLance>(ctx, spawn, Vector2.Zero, SunDirector.DmgLance, (aimAt - spawn).ToRotation(), hue);
        }
    }
}
