using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using CalamityEntropy.Content.Skies;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 死兆星尾杀:黑幕压满缩圈85格,吸入星系后爆25发辉星,随后按月亮领主式全屏白光清场退场
    /// 白光铺满屏时隐去本体并撤除虚空天幕与黑幕,白光松开褪去的一刻立刻结算爆出宝藏袋
    /// 收尾起点写入Combo同步(吸收结束240帧未清完则强制收尾)
    /// </summary>
    [VaultState((int)VSlimeStateIndex.Finale, typeof(VSlimeStateContext))]
    public class VSlimeFinaleState : VSlimeStateBase
    {
        private const int Still = VSlimeDirector.FinaleStill;
        private const int Shots = VSlimeDirector.FinaleGalaxyCount;
        private const int SuckEnd = Still + VSlimeDirector.FinaleSuck;
        private const int RayFrom = VSlimeDirector.FinaleBurstHold;
        private const int WhiteFrom = RayFrom + VSlimeDirector.FinaleRayRise / 2;
        private const int WhiteFull = WhiteFrom + VSlimeDirector.FinaleWhiteRise;
        private const int WhiteRelease = WhiteFull + VSlimeDirector.FinaleWhiteHold;
        private const int Finish = WhiteRelease + VSlimeDirector.FinaleFadeWait;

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

            bool ending = ctx.Combo > 0;
            int e = ending ? Timer - ctx.Combo : -1;
            bool hidden = ending && e >= WhiteFull;
            if (IsServer && !hidden && !AnyPlayerWithin(npc.Center, VSlimeDirector.FinaleDespawnDistance)) {
                VSlimeHostileProjectile.ClearAll();
                if (!Main.dedServ) {
                    VSlimeSkyDrive.ClearImmediate();
                }
                npc.active = false;
                npc.netUpdate = true;
                return null;
            }
            float dark = hidden ? 0f : VSlimeDirector.Progress(Timer, 0, Still);
            ctx.SkyDarkness = dark;
            ctx.Blackout = dark;
            if (hidden) {
                ctx.SkyIntensity = 0f;
                ctx.ArenaActive = false;
            }

            if (!ending) {
                Absorb(ctx);
                int shot = Every(Still, VSlimeDirector.FinaleGalaxyInterval, Shots);
                if (shot >= 0) {
                    Launch(ctx);
                }
                if (IsServer && Timer >= SuckEnd && (Timer >= SuckEnd + VSlimeDirector.FinaleClearTimeout || !AnyGalaxy())) {
                    ctx.Combo = Timer;
                    MarkNetUpdate(ctx);
                }
                return null;
            }
            Ending(ctx, e, hidden);
            return null;
        }

        /// <summary>吸收段:渐亮抖动并飘散白色粒子</summary>
        private void Absorb(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            float k = VSlimeDirector.Progress(Timer, 0, SuckEnd);
            ctx.BodyGlow = 0.3f + 0.7f * k;
            ctx.Swell = 0.08f * k;
            ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.2f + 0.5f * k);
            if (Main.dedServ) {
                return;
            }
            int count = 1 + (int)(k * 3f);
            for (int i = 0; i < count; i++) {
                Vector2 dir = Main.rand.NextVector2Unit();
                Vector2 pos = npc.Center + dir * Main.rand.NextFloat(50f, 90f);
                PRTLoader.NewParticle<PRT_PointCal>(pos, dir * Main.rand.NextFloat(2f, 7f) * (0.6f + k), Color.White, Main.rand.NextFloat(0.7f, 1.3f))
                    .Configure(false, Main.rand.Next(30, 50));
            }
            if (Timer % 6 == 0) {
                PRTLoader.NewParticle<PRT_GlowOrbCal>(npc.Center + Main.rand.NextVector2Circular(60f, 40f), Main.rand.NextVector2Circular(2f, 2f), Color.White, Main.rand.NextFloat(0.5f, 0.9f))
                    .Configure(false, 40);
            }
        }

        /// <summary>从70~82格外随机方位吸入星系(参数仅服务端随机)</summary>
        private static void Launch(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = Math.Max(ctx.Pulse, 0.25f);
            if (!IsServer) {
                return;
            }
            Vector2 dir = Main.rand.NextVector2Unit();
            float r = Main.rand.NextFloat(VSlimeDirector.FinaleGalaxyFromMin, VSlimeDirector.FinaleGalaxyFromMax);
            Shoot<VSlimeGalaxy>(ctx, npc.Center + dir * r, npc.Center, VSlimeDirector.DmgGalaxy,
                Main.rand.Next(VSlimeGalaxy.Kinds), Main.rand.NextFloat(), Main.rand.NextFloat());
        }

        private static bool AnyPlayerWithin(Vector2 center, float radius) {
            float limitSq = radius * radius;
            foreach (Player p in Main.ActivePlayers) {
                if (!p.dead && !p.ghost && Vector2.DistanceSquared(p.Center, center) <= limitSq) {
                    return true;
                }
            }
            return false;
        }

        private static bool AnyGalaxy() {
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is VSlimeGalaxy) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>收尾第e帧:放射白芒→月亮领主式全屏吞白→全白瞬撤天幕隐本体→褪白即刻结算爆出宝藏袋</summary>
        private void Ending(VSlimeStateContext ctx, int e, bool hidden) {
            NPC npc = ctx.Npc;
            int combo = ctx.Combo;
            ctx.BodyGlow = 1f;
            ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, hidden ? 0f : 0.6f);
            if (At(combo)) {
                Burst(ctx);
            }
            if (e < WhiteFull) {
                ctx.RayBurst = VSlimeDirector.Progress(e, RayFrom, VSlimeDirector.FinaleRayRise);
            }
            if (e >= WhiteFrom && e < WhiteRelease) {
                float wp = VSlimeDirector.Smooth(VSlimeDirector.Progress(e, WhiteFrom, VSlimeDirector.FinaleWhiteRise));
                VSlimeScreenFx.PushWhiteout(npc.Center, wp);
                //联动原版月总白光幕:固定请求1f使whitening按+0.02/帧恰好在WhiteFull(50帧)铺满1.0纯白
                if (!Main.dedServ) {
                    MoonlordDeathDrama.RequestLight(1f, npc.Center);
                }
            }
            if (At(combo + RayFrom)) {
                VSlimeVfx.Cue("VividClarityBeamAppear", npc.Center, 0.6f, 1f, 1);
                VSlimeVfx.Shake(npc.Center, 14f);
            }
            if (hidden) {
                ctx.AlphaDeclared = 0f;
                ctx.Shape = VSlimeShape.Hidden;
            }
            if (At(combo + WhiteFull)) {
                VSlimeHostileProjectile.ClearAll();
                VSlimeSkyDrive.ClearImmediate();
                VSlimeVfx.Cue("truemoonlighthit", npc.Center, 0.5f, 1f, 2);
            }
            if (At(combo + WhiteRelease)) {
                VSlimeVfx.Stardust(npc.Center, 36, 4f, 14f, 1.35f);
                VSlimeVfx.Burst(npc.Center, 3.6f, Color.White, VSlimeVfx.Lavender);
            }
            if (e >= Finish && IsServer && !ctx.DeathFinished) {
                ctx.DeathFinished = true;
                npc.StrikeInstantKill();
                npc.netSpam = 9;
                npc.netUpdate = true;
            }
        }

        /// <summary>爆开一圈25发加速彩虹辉星</summary>
        private static void Burst(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 1f;
            ctx.Owner.KickSpring(-0.45f);
            VSlimeVfx.Burst(npc.Center, 5f, Color.White, Color.White);
            VSlimeVfx.Stardust(npc.Center, 40, 6f, 18f, 1.4f);
            VSlimeVfx.Shake(npc.Center, 16f);
            VSlimeVfx.Flash(npc.Center, 0.4f);
            VSlimeVfx.Cue("explosionbig", npc.Center, 0.8f, 0.9f, 2);
            if (!IsServer) {
                return;
            }
            float offset = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < VSlimeDirector.FinaleBurst; i++) {
                Vector2 dir = (offset + MathHelper.TwoPi * i / VSlimeDirector.FinaleBurst).ToRotationVector2();
                Shoot<VSlimeStar>(ctx, npc.Center, dir * VSlimeDirector.FinaleBurstSpeed, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst,
                    VSlimeDirector.FinaleBurstAccel, VSlimeDirector.FinaleBurstMaxSpeed);
            }
        }
    }
}
