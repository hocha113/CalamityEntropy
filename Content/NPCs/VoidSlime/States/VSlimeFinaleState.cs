using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 尾杀:死兆星血量归零后不死,停住并向四周散发白色粒子;2 秒后一道白色十字闪光,炸开后只剩一颗残核
    /// 残核 9 秒内每 9 帧朝随机方向射出一个星系(类型、大小、颜色、倾角都随机),限制圈改到 100 格,天幕压成墨黑
    /// 全部星系飞出 90 格后,残核收缩成一点微芒、画面朝它吸暗,随后白光从它那里放射状吞满全屏,满了就结算掉落;白光在本体死后慢慢褪去
    /// 收尾的起点写进 Combo 过线,各端按同一拍收光;星系发射结束 8 秒还没清完也直接收尾
    /// </summary>
    [VaultState((int)VSlimeStateIndex.Finale, typeof(VSlimeStateContext))]
    public class VSlimeFinaleState : VSlimeStateBase
    {
        private const int Still = VSlimeDirector.FinaleStill;
        private const int Shots = VSlimeDirector.FinaleLaunch / VSlimeDirector.FinaleGalaxyInterval;
        private const int LaunchEnd = Still + VSlimeDirector.FinaleLaunch;
        private const int Glimmer = VSlimeDirector.FinaleGlimmer;
        private const int Finish = Glimmer + VSlimeDirector.FinaleWhiteRise;
        /// <summary>星系从残核外这么远处出生</summary>
        private const float LaunchOffset = 30f;
        /// <summary>微芒收缩到原大的这么多</summary>
        private const float GlimmerSize = 0.12f;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.Finale;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            ctx.Dying = true;
            ctx.Combo = 0;
            VSlimeHostileProjectile.ClearAll();
            VSlimeVfx.Cue("VoidAnticipation", ctx.Npc.Center, 0.7f, 1f, 1);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Invulnerable = true;
            ctx.NoContact = true;
            Direct(ctx);
            npc.velocity *= 0.85f;
            npc.life = Math.Max(1, npc.life);
            ctx.ArenaRadiusTarget = VSlimeDirector.ArenaFinaleRadius;
            ctx.SkyDarkness = VSlimeDirector.Progress(Timer, 0, Still);

            if (Timer < Still) {
                Gather(ctx);
            }
            else {
                ctx.AlphaDeclared = 0f;
                ctx.Shape = VSlimeShape.Hidden;
                ctx.CoreGlow = 1f;
                ctx.CoreSize = 1f + 0.12f * MathF.Sin(Timer * 0.15f);
                ctx.CrossFlash = 1f - VSlimeDirector.Progress(Timer, Still, VSlimeDirector.FinaleCrossFrames);
            }
            if (At(Still)) {
                Explode(ctx);
            }
            int shot = Every(Still, VSlimeDirector.FinaleGalaxyInterval, Shots);
            if (shot >= 0) {
                Launch(ctx);
            }

            if (ctx.Combo <= 0) {
                if (IsServer && Timer >= LaunchEnd && (Timer >= LaunchEnd + VSlimeDirector.FinaleClearTimeout || !AnyGalaxyNear(npc.Center))) {
                    ctx.Combo = Timer;
                    MarkNetUpdate(ctx);
                }
                return null;
            }
            Ending(ctx, Timer - ctx.Combo);
            return null;
        }

        /// <summary>前 2 秒:越来越亮、越抖越凶,白色粒子从身体边缘往外飘</summary>
        private void Gather(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            float k = VSlimeDirector.Progress(Timer, 0, Still);
            ctx.BodyGlow = k;
            ctx.Swell = 0.1f * k;
            ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, k * 0.8f);
            if (Main.dedServ) {
                return;
            }
            int count = 1 + (int)(k * 3f);
            for (int i = 0; i < count; i++) {
                Vector2 dir = Main.rand.NextVector2Unit();
                Vector2 pos = npc.Center + dir * Main.rand.NextFloat(60f, 110f);
                PRTLoader.NewParticle<PRT_PointCal>(pos, dir * Main.rand.NextFloat(2f, 7f) * (0.6f + k), Color.White, Main.rand.NextFloat(0.7f, 1.3f))
                    .Configure(false, Main.rand.Next(30, 50));
            }
            if (Timer % 6 == 0) {
                PRTLoader.NewParticle<PRT_GlowOrbCal>(npc.Center + Main.rand.NextVector2Circular(70f, 50f), Main.rand.NextVector2Circular(2f, 2f), Color.White, Main.rand.NextFloat(0.5f, 0.9f))
                    .Configure(false, 40);
            }
        }

        /// <summary>白色十字闪光加爆炸:十字由宿主按 CrossFlash 画,这里给冲击、闪白、震屏与声音</summary>
        private static void Explode(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 1f;
            VSlimeVfx.Burst(npc.Center, 7f, Color.White, Color.White);
            VSlimeVfx.Stardust(npc.Center, 60, 8f, 24f, 1.6f);
            VSlimeVfx.Shake(npc.Center, 20f);
            VSlimeVfx.Flash(npc.Center, 0.6f);
            VSlimeVfx.SkyFlash(1f);
            VSlimeVfx.Cue("truemoonlighthit", npc.Center, 0.5f, 1f, 2);
            VSlimeVfx.Cue("explosionbig", npc.Center, 0.7f, 0.9f, 2);
        }

        /// <summary>朝随机方向射一个星系,类型、种子、色相与速度都只在权威端掷,写进弹幕的 ai 与出生速度</summary>
        private static void Launch(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = Math.Max(ctx.Pulse, 0.35f);
            VSlimeVfx.Cue("soulshine", npc.Center, Main.rand.NextFloat(0.8f, 1.3f), 0.35f, 3);
            if (!IsServer) {
                return;
            }
            Vector2 dir = Main.rand.NextVector2Unit();
            float speed = Main.rand.NextFloat(VSlimeDirector.GalaxySpeedMin, VSlimeDirector.GalaxySpeedMax);
            Shoot<VSlimeGalaxy>(ctx, npc.Center + dir * LaunchOffset, dir * speed, VSlimeDirector.DmgGalaxy,
                Main.rand.Next(VSlimeGalaxy.Kinds), Main.rand.NextFloat(), Main.rand.NextFloat());
        }

        private static bool AnyGalaxyNear(Vector2 center) {
            float limit = VSlimeDirector.FinaleClearDistance * VSlimeDirector.FinaleClearDistance;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is VSlimeGalaxy && Vector2.DistanceSquared(p.Center, center) < limit) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>收尾第 e 帧:残核收缩成微芒、画面朝它吸暗;随后白光从它那里吞满全屏,满了权威端结算</summary>
        private void Ending(VSlimeStateContext ctx, int e) {
            NPC npc = ctx.Npc;
            float shrink = VSlimeDirector.Progress(e, 0, Glimmer);
            float white = VSlimeDirector.Smooth(VSlimeDirector.Progress(e, Glimmer, VSlimeDirector.FinaleWhiteRise));
            ctx.CrossFlash = 0f;
            ctx.CoreSize = MathHelper.Lerp(1f, GlimmerSize, VSlimeDirector.EaseIn(shrink));
            ctx.CoreGlow = 1f + shrink;
            VSlimeScreenFx.ReportVacuum(npc.Center, 0.9f * shrink * (1f - white));
            if (e < Glimmer && !Main.dedServ && e % 2 == 0) {
                VSlimeVfx.Converge(npc.Center, 200f, 700f, DustID.GemDiamond);
            }
            if (At(ctx.Combo + Glimmer)) {
                VSlimeVfx.Cue("VividClarityBeamAppear", npc.Center, 0.6f, 1f, 1);
                VSlimeVfx.SkyFlash(1f);
            }
            if (e >= Glimmer) {
                VSlimeScreenFx.PushWhiteout(npc.Center, white);
            }
            if (e >= Finish && IsServer && !ctx.DeathFinished) {
                ctx.DeathFinished = true;
                npc.StrikeInstantKill();
                npc.netSpam = 9;
                npc.netUpdate = true;
            }
        }
    }
}
