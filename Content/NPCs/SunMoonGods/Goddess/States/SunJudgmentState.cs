using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>三阶段烈日裁决(原地蓄力2秒放6秒垂直巨光束,1秒后每5帧生成公转火球)</summary>
    [VaultState((int)SunStateIndex.Judgment, typeof(SunStateContext))]
    public class SunJudgmentState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Judgment;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Npc.Center;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            Direct(ctx);
            npc.velocity *= 0.8f;
            int charge = SunDirector.JudgmentChargeFrames;
            int beamEnd = charge + SunDirector.JudgmentBeamFrames;
            int end = beamEnd + SunDirector.JudgmentEndFrames;
            ctx.ArmLeft = 4;
            ctx.ArmRight = 4;
            ctx.CameraPull = Timer < end ? SunDirector.Progress(Timer, 0, 30) : 0f;

            if (Timer < charge) {
                float p = SunDirector.Progress(Timer, 0, charge);
                ctx.JudgmentCharge = p;
                ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.6f + 0.4f * p);
                ctx.BodyGlow = 0.6f * p;
                ctx.WingPose = -p;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.5f * p);
                SunVfx.Converge(npc.Center, 200f, 900f);
                SunVfx.Converge(npc.Center + SunGoddess.HaloOffset, 120f, 420f);
                if (Timer % 20 == 0) {
                    SunVfx.Sound(SoundID.Item29 with { Volume = 0.5f, Pitch = -0.6f + p, MaxInstances = 2 }, npc.Center);
                }
            }
            else if (Timer < beamEnd) {
                ctx.HaloGlow = 1f;
                ctx.BodyGlow = 0.5f;
                ctx.WingPose = -1f;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.3f);
                VDScreenFx.ReportLens(npc.Center, 0.04f, 520f);
            }

            if (At(0)) {
                SunVfx.Sound(SoundID.Item165 with { Pitch = -0.6f }, npc.Center);
            }
            if (At(charge)) {
                Shoot<SunGoddessJudgmentBeam>(ctx, npc.Center, Vector2.Zero, SunDirector.DmgJudgment, npc.whoAmI);
                ctx.HaloPulse = 1f;
                ctx.ShakeStrength = 1f;
                SunVfx.Burst(npc.Center, 4f);
                SunVfx.Embers(npc.Center, 60, 6f, 20f, 1.5f);
                SunVfx.Shake(npc.Center, 14f);
                SunVfx.Flash(npc.Center, 0.5f);
                SunVfx.SkyFlash(1f);
                SunVfx.Sound(SoundID.Zombie104 with { Volume = 0.9f, Pitch = 0.2f, MaxInstances = 1 }, npc.Center);
                SunVfx.Sound(SoundID.Item161 with { Pitch = -0.3f }, npc.Center);
            }
            int orb = Every(charge + SunDirector.JudgmentOrbDelay, beamEnd, SunDirector.JudgmentOrbInterval);
            if (orb >= 0 && IsServer) {
                int orbLife = beamEnd - Timer + SunDirector.JudgmentEndFrames / 2;
                SpawnOrb(ctx, orbLife);
                //每3拍追加1发,火球总数+33%
                if (orb % 3 == 0) {
                    SpawnOrb(ctx, orbLife);
                }
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>在限制圈内随机高度与半径生成公转火球</summary>
        private static void SpawnOrb(SunStateContext ctx, int life) {
            float height = Main.rand.NextFloat(-SunDirector.JudgmentOrbHeight, SunDirector.JudgmentOrbHeight);
            float arena = SunDirector.ArenaRadius;
            float maxRadius = MathF.Sqrt(Math.Max(arena * arena - height * height, 0f));
            float radius = Main.rand.NextFloat(SunDirector.JudgmentOrbRadiusMin, Math.Max(SunDirector.JudgmentOrbRadiusMin, maxRadius));
            float theta = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 center = ctx.Npc.Center + new Vector2(0f, height);
            Shoot<SunGoddessOrbitOrb>(ctx, center, Vector2.Zero, SunDirector.DmgSolarOrb, theta, radius, life);
        }
    }
}
