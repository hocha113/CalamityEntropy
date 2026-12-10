using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>三阶段耀斑爆发(原地每75帧放12发交替旋向螺旋火球,每40帧瞄准长枪)</summary>
    [VaultState((int)SunStateIndex.FlareBurst, typeof(SunStateContext))]
    public class SunFlareBurstState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.FlareBurst;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Npc.Center;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int total = SunDirector.FlareBurstFrames;
            Direct(ctx);
            npc.velocity *= 0.8f;
            ctx.ArmLeft = 4;
            ctx.ArmRight = 4;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.9f);
            ctx.BodyGlow = 0.3f;
            ctx.WingPose = -0.7f;

            int wave = Every(0, total, SunDirector.FlareBurstWaveInterval);
            if (wave >= 0) {
                ctx.HaloPulse = 1f;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.35f);
                SunVfx.Burst(npc.Center, 1.8f);
                SunVfx.Sound(SoundID.DD2_BetsyFireballShot with { Pitch = -0.3f, MaxInstances = 2 }, npc.Center);
                if (IsServer) {
                    Ring(ctx, wave);
                }
            }
            int lance = Every(0, total, SunDirector.FlareBurstLanceInterval);
            if (lance >= 0) {
                SunVfx.Sound(SoundID.Item162 with { Volume = 0.8f, MaxInstances = 3 }, npc.Center);
                if (IsServer) {
                    Vector2 aim = npc.DirectionTo(ctx.Target.Center);
                    Shoot<SunGoddessLance>(ctx, npc.Center + aim * 60f, Vector2.Zero, SunDirector.DmgLance, aim.ToRotation(), lance % 2 * 0.5f, 1f);
                }
            }
            return Timer >= total ? EndAttack(ctx) : null;
        }

        /// <summary>生成一圈错开半格、旋向交替的螺旋火球</summary>
        private static void Ring(SunStateContext ctx, int wave) {
            int count = SunDirector.FlareBurstRing;
            float offset = wave * MathHelper.Pi / count;
            float turn = (wave % 2 == 0 ? 1f : -1f) * SunDirector.FlareBurstTurn;
            for (int i = 0; i < count; i++) {
                Vector2 dir = (offset + MathHelper.TwoPi * i / count).ToRotationVector2();
                Shoot<SunGoddessSolarOrb>(ctx, ctx.Npc.Center + dir * 40f, dir * SunDirector.FlareBurstOrbSpeed, SunDirector.DmgSolarOrb, turn);
            }
        }
    }
}
