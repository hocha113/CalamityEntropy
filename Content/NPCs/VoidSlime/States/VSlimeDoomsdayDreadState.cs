using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using System.Collections.Generic;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 末日恐惧:头顶30格悬停540帧(减伤50%),落金色暗离子球并随机施放横竖黑日激光
    /// 出线帧表线性缩间隔预计算(各端一致),位置朝向仅服务端随机并随弹幕同步
    /// </summary>
    [VaultState((int)VSlimeStateIndex.DoomsdayDread, typeof(VSlimeStateContext))]
    public class VSlimeDoomsdayDreadState : VSlimeStateBase
    {
        private const int Lead = 30;
        private const int Tail = 30;
        private const int ActiveEnd = Lead + VSlimeDirector.DreadDuration;
        private const int End = ActiveEnd + Tail;
        private static readonly int[] BeamBeats = BuildBeats();

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.DoomsdayDread;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, VSlimeDirector.DreadHeight);

        /// <summary>相对Lead的出线帧表(末道在技能结束前射完)</summary>
        private static int[] BuildBeats() {
            List<int> beats = new();
            int t = 0;
            while (t + VSlimeDirector.DreadBeamWarn + VSlimeDirector.DreadBeamFire <= VSlimeDirector.DreadDuration) {
                beats.Add(t);
                float k = Math.Min(1f, t / (float)VSlimeDirector.DreadBeamRamp);
                t += (int)MathF.Round(MathHelper.Lerp(VSlimeDirector.DreadBeamIntervalStart, VSlimeDirector.DreadBeamIntervalEnd, k));
            }
            return beats.ToArray();
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            Hover(ctx, OverheadAnchor(ctx, VSlimeDirector.DreadHeight), 18f, 0.1f, 140f);
            bool active = Timer >= Lead && Timer < ActiveEnd;
            if (active) {
                ctx.DamageReduction = VSlimeDirector.DreadDamageReduction;
                ctx.SuppressHitSquash = true;
            }
            float presence = VSlimeDirector.Progress(Timer, 0, Lead) * (1f - VSlimeDirector.Progress(Timer, ActiveEnd, Tail));
            ctx.SkyDarkness = 0.4f * presence;
            ctx.BodyGlow = (0.25f + 0.1f * MathF.Sin(Timer * 0.2f)) * presence;
            ctx.RimGlow = 0.6f;

            if (At(Lead)) {
                ctx.Pulse = 0.9f;
                ctx.Owner.KickSpring(-0.3f);
                VSlimeVfx.Burst(npc.Center, 2.6f, VSlimeVfx.StarGold, Color.White);
                VSlimeVfx.Cue("BlackholeSpawn", npc.Center, 0.6f, 0.8f, 2);
                VSlimeVfx.SkyFlash(0.6f);
            }
            if (active && IsServer && Every(Lead, VSlimeDirector.DreadOrbInterval, VSlimeDirector.DreadDuration / VSlimeDirector.DreadOrbInterval) >= 0) {
                DropOrb(ctx);
            }
            for (int i = 0; i < BeamBeats.Length; i++) {
                if (At(Lead + BeamBeats[i])) {
                    SpawnBeam(ctx);
                }
            }
            return Timer >= End ? EndAttack(ctx) : null;
        }

        private static void DropOrb(VSlimeStateContext ctx) {
            Vector2 pos = ctx.Target.Center + new Vector2(Main.rand.NextFloat(-VSlimeDirector.DreadOrbSpread, VSlimeDirector.DreadOrbSpread), -VSlimeDirector.DreadOrbHeight);
            Vector2 vel = new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), VSlimeDirector.DreadOrbSpeed);
            Shoot<VSlimeIonOrb>(ctx, pos, vel, VSlimeDirector.DmgIonOrb);
        }

        /// <summary>玩家周围15格内随机横竖激光</summary>
        private static void SpawnBeam(VSlimeStateContext ctx) {
            ctx.Owner.KickSpring(0.08f);
            if (!IsServer) {
                return;
            }
            bool vertical = Main.rand.NextBool();
            Vector2 pos = ctx.Target.Center + Main.rand.NextVector2Square(-VSlimeDirector.DreadBeamScatter, VSlimeDirector.DreadBeamScatter);
            Shoot<VSlimeBlackSunBeam>(ctx, pos, Vector2.Zero, VSlimeDirector.DmgBlackSun, vertical ? MathHelper.PiOver2 : 0f,
                VSlimeDirector.DreadBeamWarn, VSlimeDirector.DreadBeamFire);
        }
    }
}
