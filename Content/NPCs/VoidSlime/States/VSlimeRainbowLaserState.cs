using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 彩虹激光:原地停住,限制圈缩到 80 格;以自身为心亮出 8 道彩虹预警线,1 秒后变成 6 格粗的彩虹射线,顺时针转 270 度,越转越快
    /// 二阶段:每组只顺时针转 75 度就瞬间消失,立刻在原射线之间插进 6 道反向旋转的射线,8 道与 6 道交替,共 4 组
    /// 插空的那一组提前 30 帧在落点亮预警线,新旧两组在同一帧交接,"瞬间"与"能读"两头都顾到
    /// 角度都由起手那一帧对准玩家的方向推出,玩家起手时站在两道射线正中间
    /// </summary>
    [VaultState((int)VSlimeStateIndex.RainbowLaser, typeof(VSlimeStateContext))]
    public class VSlimeRainbowLaserState : VSlimeStateBase
    {
        private const int Settle = 14;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.RainbowLaser;

        private static int SweepFrames => VSlimeDirector.LaserSweepFrames(VSlimeDirector.LaserSweep);
        private static int ExFrames => VSlimeDirector.LaserSweepFrames(VSlimeDirector.LaserExSweep);

        /// <summary>二阶段第 s 组的出生帧与射出帧</summary>
        private static int ExFire(int s) => Settle + VSlimeDirector.LaserWarn + s * ExFrames;
        private static int ExSpawn(int s) => s == 0 ? Settle : ExFire(s) - VSlimeDirector.LaserExWarn;

        private static int EndFrame(int form) => form >= VSlimeForm.Singularity
            ? ExFire(VSlimeDirector.LaserExSegments - 1) + ExFrames + 20
            : Settle + VSlimeDirector.LaserWarn + SweepFrames + VSlimeDirector.LaserFade + 10;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int form = ctx.Phase;
            bool ex = form >= VSlimeForm.Singularity;
            Direct(ctx);
            npc.velocity *= 0.85f;
            ctx.ArenaRadiusTarget = VSlimeDirector.ArenaLaserRadius;
            ctx.ArenaFollow = false;
            int fire = Settle + VSlimeDirector.LaserWarn;
            int end = EndFrame(form);
            float charge = VSlimeDirector.Progress(Timer, Settle, VSlimeDirector.LaserWarn);
            ctx.Prism = Timer < fire ? charge : 1f - VSlimeDirector.Progress(Timer, end - 24, 24);
            ctx.RimGlow = 0.4f + 0.6f * ctx.Prism;
            ctx.Squash = Timer < fire ? 0.25f * charge : 0.05f * MathF.Sin(Timer * 0.5f);
            if (Timer < fire && Timer % 2 == 0) {
                VSlimeVfx.Converge(npc.Center, 120f, 320f, DustID.RainbowMk2);
            }

            if (At(Settle)) {
                if (IsServer) {
                    ctx.LockedAngle = (ctx.Target.Center - npc.Center).ToRotation();
                    MarkNetUpdate(ctx);
                }
                VSlimeVfx.Cue("lasercharge", npc.Center, 1f, 0.8f, 2);
                if (!ex) {
                    SpawnGroup(ctx, ctx.LockedAngle + MathHelper.Pi / VSlimeDirector.LaserBeams, VSlimeDirector.LaserBeams, VSlimeDirector.LaserSweep,
                        VSlimeDirector.LaserWarn, SweepFrames, VSlimeDirector.LaserFade);
                }
            }
            if (ex) {
                for (int s = 0; s < VSlimeDirector.LaserExSegments; s++) {
                    if (At(ExSpawn(s))) {
                        SpawnExSegment(ctx, s);
                    }
                    if (s > 0 && At(ExFire(s))) {
                        ctx.Pulse = 0.5f;
                        ctx.Owner.KickSpring(0.2f);
                    }
                }
            }
            if (At(fire)) {
                ctx.Pulse = 0.8f;
                ctx.Owner.KickSpring(0.3f);
                VSlimeVfx.Shake(npc.Center, 6f);
                VSlimeVfx.SkyFlash(0.5f);
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>
        /// 二阶段第 s 组:偶数组 8 道顺时针,奇数组 6 道逆时针;每组的起始角接在上一组扫完的位置上,插在相邻两道正中
        /// 只依赖起手锁定的角,逐组递推,各端算出同一组角
        /// </summary>
        private static void SpawnExSegment(VSlimeStateContext ctx, int s) {
            float start = ctx.LockedAngle + MathHelper.Pi / VSlimeDirector.LaserBeams;
            int count = VSlimeDirector.LaserBeams;
            float dir = 1f;
            for (int k = 1; k <= s; k++) {
                float end = start + dir * VSlimeDirector.LaserExSweep;
                float spacing = MathHelper.TwoPi / count;
                count = k % 2 == 0 ? VSlimeDirector.LaserBeams : VSlimeDirector.LaserExBeamsAlt;
                dir = k % 2 == 0 ? 1f : -1f;
                start = end + spacing * 0.5f;
            }
            int warn = s == 0 ? VSlimeDirector.LaserWarn : VSlimeDirector.LaserExWarn;
            SpawnGroup(ctx, start, count, dir * VSlimeDirector.LaserExSweep, warn, ExFrames, 4);
        }

        private static void SpawnGroup(VSlimeStateContext ctx, float start, int count, float sweep, int warn, int active, int fade) {
            if (!IsServer) {
                return;
            }
            NPC npc = ctx.Npc;
            Vector2 timing = VSlimeRainbowBeam.Timing(warn, active, fade);
            for (int k = 0; k < count; k++) {
                float angle = start + MathHelper.TwoPi * k / count;
                Shoot<VSlimeRainbowBeam>(ctx, npc.Center, timing, VSlimeDirector.DmgRainbowLaser, angle, sweep, npc.whoAmI);
            }
        }
    }
}
