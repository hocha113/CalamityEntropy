using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 彩虹激光 2.0:每一轮死兆星先爆一次耀眼白光,24 帧内逼到玩家 60 格以内(已在 60 格内就朝玩家再走 10 格,最近停在 12 格),
    /// 随即在玩家周边亮出 16 道随机方向、两头伸出屏外的彩虹预警线,45 帧后沿线射出彩虹射线,射线留 45 帧;共 6 轮
    /// 公平阀:每轮先在玩家身边 6 格内掷一个安全点,16 条线离它都在 84 到 560 像素之间,站到安全点一条都碰不到
    /// 起点、落点、安全点与每条线的角度和偏移都只在权威端掷;线的位置与角度随弹幕出生包过线
    /// </summary>
    [VaultState((int)VSlimeStateIndex.RainbowLaser2, typeof(VSlimeStateContext))]
    public class VSlimeRainbowLaser2State : VSlimeStateBase
    {
        private const float MinDistance = 12f * VSlimeDirector.Tile;
        private const int Fade = 8;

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
            //白光在每轮开头爆满,射线亮着时死兆星保持一层白热
            bool firing = local >= VSlimeDirector.Laser2Move + VSlimeDirector.Laser2Warn;
            ctx.BodyGlow = Math.Max(1f - VSlimeDirector.Progress(local, 0, 20), firing ? 0.35f : 0.15f);
            ctx.RimGlow = 0.6f;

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

        /// <summary>
        /// 白光一闪,定这一轮的起点与落点:远于 60 格就停到 60 格处,否则朝玩家走 10 格,不近过 12 格
        /// 各端拿同步过的位置各算一遍,不等包也不会拿上一招的旧点去插值;权威端再过线校正
        /// </summary>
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

        /// <summary>
        /// 16 道两头伸出去的直线:先掷安全点,再为每条线掷方向与它到安全点的有向距离,线的中点放在安全点的垂足上
        /// 有向距离一半取正一半取负,线从安全点两侧夹过来,四周都有
        /// </summary>
        private static void SpawnLines(VSlimeStateContext ctx) {
            VSlimeVfx.Cue("lasercharge", ctx.Npc.Center, 1.35f, 0.5f, 2);
            VSlimeVfx.Sound(SoundID.Item9 with { Volume = 0.6f, Pitch = -0.3f, MaxInstances = 3 }, ctx.Target.Center);
            if (!IsServer) {
                return;
            }
            Vector2 safe = ctx.Target.Center + Main.rand.NextVector2Circular(VSlimeDirector.Laser2SafeJitter, VSlimeDirector.Laser2SafeJitter);
            Vector2 timing = VSlimeRainbowBeam.Timing(VSlimeDirector.Laser2Warn, VSlimeDirector.Laser2Fire, Fade);
            for (int i = 0; i < VSlimeDirector.Laser2Lines; i++) {
                float angle = Main.rand.NextFloat(MathHelper.Pi);
                Vector2 normal = angle.ToRotationVector2().RotatedBy(MathHelper.PiOver2);
                float offset = Main.rand.NextFloat(VSlimeDirector.Laser2SafeGap, VSlimeDirector.Laser2Spread) * (i % 2 == 0 ? 1f : -1f);
                Shoot<VSlimeRainbowBeam>(ctx, safe + normal * offset, timing, VSlimeDirector.DmgRainbowLaser, angle, 0f, -1f);
            }
        }
    }
}
