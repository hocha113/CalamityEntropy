using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 空灵长枪一,对应原版 case 4:悬在玩家头顶 350,每 4 帧在玩家外 450 处放一支长枪,共 30 支
    /// 方位在 10 个方向里轮转,总从玩家运动方向的背面出生,瞄准玩家速度 90 帧后的位置;长枪定 60 帧后以 48 飞出
    /// 多人时照原版轮流给其他玩家各放一支
    /// </summary>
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
            return Timer >= emit + SunDirector.LanceTail(ctx.Phase) ? EndAttack(ctx) : null;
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
            Shoot<SunGoddessLance>(ctx, spawn, Vector2.Zero, SunDirector.DmgProj, (aimAt - spawn).ToRotation(), hue);
        }
    }
}
