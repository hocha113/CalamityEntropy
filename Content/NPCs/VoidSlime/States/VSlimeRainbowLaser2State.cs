using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 彩虹激光2.0(一/二阶段):每轮闪白逼近后放18道随机彩虹射线(二阶段加1道瞄准线),共4轮
    /// 先在玩家旁6格定安全点(所有线距安全点72~560px),参数仅服务端随机并随弹幕同步
    /// </summary>
    [VaultState((int)VSlimeStateIndex.RainbowLaser2, typeof(VSlimeStateContext))]
    public class VSlimeRainbowLaser2State : VSlimeStateBase
    {
        private const float MinDistance = 12f * VSlimeDirector.Tile;
        private const int Fade = 8;
        private const float AimSafeBand = 3f * VSlimeDirector.Tile; //二阶段安全点距瞄准线垂距带(px)

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.RainbowLaser2;

        private static int RoundStart(int k) => k * VSlimeDirector.Laser2Cycle;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int rounds = VSlimeDirector.Laser2Rounds;
            int end = RoundStart(rounds) + 20;
            int round = Math.Min(Timer / VSlimeDirector.Laser2Cycle, rounds - 1);
            int local = Timer - RoundStart(round);

            int k = Every(0, VSlimeDirector.Laser2Cycle, rounds);
            if (k >= 0) {
                StartRound(ctx);
            }
            if (Timer < RoundStart(rounds) && local < VSlimeDirector.Laser2Move) {
                float p = VSlimeDirector.Progress(local, 0, VSlimeDirector.Laser2Move);
                Direct(ctx);
                npc.velocity = Vector2.Lerp(ctx.LeapFrom, ctx.LockedPoint, VSlimeDirector.EaseOut(p)) - npc.Center;
                ctx.Squash = -0.3f * MathF.Sin(p * MathHelper.Pi);
            }
            else {
                Direct(ctx);
                npc.velocity *= 0.8f;
            }
            //开头爆白光,射线期间维持白热
            bool firing = local >= VSlimeDirector.Laser2Move + VSlimeDirector.Laser2Warn;
            ctx.BodyGlow = Math.Max(1f - VSlimeDirector.Progress(local, 0, 20), firing ? 0.35f : 0.15f);
            ctx.RimGlow = 0.6f;
            ctx.SuppressHitSquash = Timer < RoundStart(rounds);

            int lines = Every(VSlimeDirector.Laser2Move, VSlimeDirector.Laser2Cycle, rounds);
            if (lines >= 0) {
                SpawnLines(ctx);
            }
            if (Every(VSlimeDirector.Laser2Move + VSlimeDirector.Laser2Warn, VSlimeDirector.Laser2Cycle, rounds) >= 0) {
                ctx.Pulse = Math.Max(ctx.Pulse, 0.6f);
                ctx.Owner.KickSpring(0.3f);
                VSlimeVfx.Shake(npc.Center, 7f);
                VSlimeVfx.SkyFlash(0.4f);
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>定本轮起落点(远于60格停60格,否则前进10格不近于12格,服务端同步校正)</summary>
        private static void StartRound(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 1f;
            ctx.Owner.KickSpring(-0.35f);
            VSlimeVfx.Burst(npc.Center, 2.6f, Color.White, Color.White);
            VSlimeVfx.Flash(npc.Center, 0.12f);
            VSlimeVfx.Cue("VividClarityBeamAppear", npc.Center, 1.1f, 0.6f, 2);
            Vector2 from = ctx.Target.Center;
            Vector2 away = npc.Center - from;
            float dist = away.Length();
            Vector2 dir = dist > 1f ? away / dist : -Vector2.UnitY;
            float want = dist > VSlimeDirector.Laser2Range ? VSlimeDirector.Laser2Range : Math.Max(MinDistance, dist - VSlimeDirector.Laser2Step);
            ctx.LeapFrom = npc.Center;
            ctx.LockedPoint = VSlimeDirector.ClampToArena(ctx, from + dir * want, 160f);
            if (IsServer) {
                MarkNetUpdate(ctx);
            }
        }

        /// <summary>绕安全点两侧生成18道贯屏彩虹射线(二阶段先放穿玩家瞄准线)</summary>
        private static void SpawnLines(VSlimeStateContext ctx) {
            VSlimeVfx.Cue("lasercharge", ctx.Npc.Center, 1.35f, 0.5f, 2);
            VSlimeVfx.Sound(SoundID.Item9 with { Volume = 0.6f, Pitch = -0.3f, MaxInstances = 3 }, ctx.Target.Center);
            if (!IsServer) {
                return;
            }
            Vector2 player = ctx.Target.Center;
            Vector2 timing = VSlimeRainbowBeam.Timing(VSlimeDirector.Laser2Warn, VSlimeDirector.Laser2Fire, Fade);
            Vector2 safe;
            if (ctx.Phase >= VSlimeForm.Singularity) {
                float aim = Main.rand.NextFloat(MathHelper.Pi);
                Vector2 along = aim.ToRotationVector2();
                Vector2 across = along.RotatedBy(MathHelper.PiOver2) * (Main.rand.NextBool() ? 1f : -1f);
                safe = player + across * Main.rand.NextFloat(VSlimeDirector.Laser2SafeGap, VSlimeDirector.Laser2SafeGap + AimSafeBand)
                    + along * Main.rand.NextFloat(-VSlimeDirector.Laser2SafeJitter, VSlimeDirector.Laser2SafeJitter);
                Shoot<VSlimeRainbowBeam>(ctx, player, timing, VSlimeDirector.DmgRainbowLaser, aim);
            }
            else {
                safe = player + Main.rand.NextVector2Circular(VSlimeDirector.Laser2SafeJitter, VSlimeDirector.Laser2SafeJitter);
            }
            for (int i = 0; i < VSlimeDirector.Laser2Lines; i++) {
                float angle = Main.rand.NextFloat(MathHelper.Pi);
                Vector2 normal = angle.ToRotationVector2().RotatedBy(MathHelper.PiOver2);
                float offset = Main.rand.NextFloat(VSlimeDirector.Laser2SafeGap, VSlimeDirector.Laser2Spread) * (i % 2 == 0 ? 1f : -1f);
                Shoot<VSlimeRainbowBeam>(ctx, safe + normal * offset, timing, VSlimeDirector.DmgRainbowLaser, angle);
            }
        }
    }
}
