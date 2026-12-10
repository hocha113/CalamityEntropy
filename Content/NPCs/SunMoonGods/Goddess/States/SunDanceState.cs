using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>太阳舞(三波旋转光柱,末波熄灭时放金色冲击波与太阳火球环)</summary>
    [VaultState((int)SunStateIndex.SunDance, typeof(SunStateContext))]
    public class SunDanceState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.SunDance;

        public override Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.DanceAnchor.X, SunDirector.DanceAnchor.Y);

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int waves = SunDirector.DanceWaves;
            int interval = SunDirector.DanceWaveInterval;
            int active = waves * interval;
            //末波光柱熄灭前不离场
            int finale = (waves - 1) * interval + SunDirector.DanceRayLife;
            Follow(ctx, new Vector2(ctx.SideDir * SunDirector.DanceAnchor.X, SunDirector.DanceAnchor.Y), SunDirector.DanceFollowMult, 0.7f);

            bool dancing = Timer < active;
            ctx.ArmLeft = dancing ? 4 : 0;
            ctx.ArmRight = ctx.ArmLeft;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, dancing ? 0.85f : 0.4f);
            ctx.WingPose = dancing ? -0.8f : 0f;
            ctx.BodyGlow = dancing ? 0.25f : 0f;

            int wave = Every(0, active, interval);
            if (wave >= 0) {
                int rays = SunDirector.DanceRays;
                float step = 1f / rays;
                for (int i = 0; i < rays; i++) {
                    float frac = (i * step + step * 0.5f + wave * step * 0.5f) % 1f;
                    Shoot<SunGoddessSunDance>(ctx, npc.Center, Vector2.Zero, SunDirector.DmgSunDance, MathHelper.TwoPi * frac, npc.whoAmI);
                }
                ctx.HaloPulse = 1f;
                SunVfx.Burst(npc.Center, 1.4f);
                SunVfx.Sound(SoundID.Item159 with { Volume = 0.9f }, npc.Center);
                SunVfx.SkyFlash(0.35f);
            }

            //收尾前20帧高举蓄光
            if (Timer >= finale - 20 && Timer < finale) {
                float gather = SunDirector.Progress(Timer, finale - 20, 20);
                ctx.ArmLeft = 4;
                ctx.ArmRight = 4;
                ctx.BodyGlow = 0.5f * gather;
                ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.6f + 0.4f * gather);
                SunVfx.Converge(npc.Center + SunGoddess.HaloOffset, 80f, 260f);
            }
            if (At(finale)) {
                Finale(ctx);
            }
            int shock = Timer - finale;
            if (shock >= 0 && shock < SunDirector.DanceShockFrames) {
                float p = (shock + 1f) / SunDirector.DanceShockFrames;
                ctx.Shockwave = p;
                VDScreenFx.ReportLens(npc.Center, 0.07f * (1f - p), SunDirector.DanceShockRadius * (0.3f + 0.7f * p));
            }
            int end = Math.Max(active + SunDirector.DanceTail(ctx.Phase), finale + SunDirector.DanceFinaleTail);
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>收尾冲击波与火球(仅服务端生成弹幕)</summary>
        private static void Finale(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.HaloPulse = 1f;
            ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.6f);
            SunVfx.Burst(npc.Center, 3f);
            SunVfx.Embers(npc.Center, 40, 8f, 20f, 1.3f);
            SunVfx.Shake(npc.Center, 7f, 2400f);
            SunVfx.Flash(npc.Center, 0.25f);
            SunVfx.SkyFlash(0.7f);
            SunVfx.Sound(SoundID.Item161 with { Pitch = 0.1f }, npc.Center);
            SunVfx.Sound(SoundID.DD2_BetsyFireballImpact with { Volume = 0.9f, Pitch = -0.2f }, npc.Center);
            if (!IsServer) {
                return;
            }
            int ring = SunDirector.DanceOrbRing(ctx.Phase);
            float offset = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < ring; i++) {
                Vector2 dir = (offset + MathHelper.TwoPi * i / ring).ToRotationVector2();
                Shoot<SunGoddessSolarOrb>(ctx, npc.Center + dir * 30f, dir * SunDirector.DanceOrbRingSpeed, SunDirector.DmgSolarOrb);
            }
            Vector2 aim = npc.DirectionTo(ctx.Target.Center);
            int aimed = SunDirector.DanceOrbAimed;
            for (int i = 0; i < aimed; i++) {
                float spread = (i - (aimed - 1) * 0.5f) * SunDirector.DanceOrbAimedSpread;
                Vector2 dir = aim.RotatedBy(spread);
                Shoot<SunGoddessSolarOrb>(ctx, npc.Center + dir * 40f, dir * SunDirector.DanceOrbAimedSpeed, SunDirector.DmgSolarOrb);
            }
        }
    }
}
