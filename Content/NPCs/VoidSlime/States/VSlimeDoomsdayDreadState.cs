using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using System.Collections.Generic;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 末日恐惧:头顶30格悬停8秒(480帧,减伤50%),洒落金光黑洞星(数目降20%)并释放竖直偏斜10~20度的黑日激光
    /// 激光生成间隔从40帧起4秒内加速至24帧,预警45帧,随机横区玩家左右各25格;出线帧表预计算各端一致
    /// </summary>
    [VaultState((int)VSlimeStateIndex.DoomsdayDread, typeof(VSlimeStateContext))]
    public class VSlimeDoomsdayDreadState : VSlimeStateBase
    {
        private const int Lead = 30;
        private const int Tail = 30;
        private const int ActiveEnd = Lead + VSlimeDirector.DreadDuration;
        private const int End = ActiveEnd + Tail;
        private static readonly int[] BeamBeats = BuildBeamBeats();
        private static readonly int[] OrbBeats = BuildOrbBeats();

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.DoomsdayDread;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, VSlimeDirector.DreadHeight);

        /// <summary>相对Lead的激光出线帧表(末道在技能结束前射完)</summary>
        private static int[] BuildBeamBeats() {
            List<int> beats = new();
            int t = 0;
            while (t + VSlimeDirector.DreadBeamWarn + VSlimeDirector.DreadBeamFire <= VSlimeDirector.DreadDuration) {
                beats.Add(t);
                float k = Math.Min(1f, t / (float)VSlimeDirector.DreadBeamRamp);
                t += (int)MathF.Round(MathHelper.Lerp(VSlimeDirector.DreadBeamIntervalStart, VSlimeDirector.DreadBeamIntervalEnd, k));
            }
            return beats.ToArray();
        }

        /// <summary>相对Lead的黑洞星落点帧表(每7.5帧1发,精确降幅20%)</summary>
        private static int[] BuildOrbBeats() {
            List<int> beats = new();
            for (int k = 0; ; k++) {
                int t = (int)MathF.Round(k * VSlimeDirector.DreadOrbInterval);
                if (t >= VSlimeDirector.DreadDuration) {
                    break;
                }
                beats.Add(t);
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
            if (active && IsServer) {
                for (int i = 0; i < OrbBeats.Length; i++) {
                    if (At(Lead + OrbBeats[i])) {
                        DropOrb(ctx);
                    }
                }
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

        /// <summary>玩家左右各25格内随机生成仅竖直方向、带10~20度随机倾角的黑日激光</summary>
        private static void SpawnBeam(VSlimeStateContext ctx) {
            ctx.Owner.KickSpring(0.08f);
            if (!IsServer) {
                return;
            }
            float tiltRad = MathHelper.ToRadians(Main.rand.NextFloat(VSlimeDirector.DreadBeamTiltMinDeg, VSlimeDirector.DreadBeamTiltMaxDeg));
            float angle = MathHelper.PiOver2 + (Main.rand.NextBool() ? tiltRad : -tiltRad);
            Vector2 pos = new Vector2(
                ctx.Target.Center.X + Main.rand.NextFloat(-VSlimeDirector.DreadBeamScatter, VSlimeDirector.DreadBeamScatter),
                ctx.Target.Center.Y);
            Shoot<VSlimeBlackSunBeam>(ctx, pos, Vector2.Zero, VSlimeDirector.DmgBlackSun, angle,
                VSlimeDirector.DreadBeamWarn, VSlimeDirector.DreadBeamFire);
        }
    }
}
