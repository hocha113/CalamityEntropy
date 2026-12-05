using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 转三阶段(15% 血):清场,静止不动,金光逐渐把本体遮蔽,半径 100 格的限制圈从本体处扩开
    /// 爆闪拍切阶段并展开限制圈,把随机出招计数拨满,第一手就是超速长枪;全程不可受伤、没有接触伤害
    /// </summary>
    [VaultState((int)SunStateIndex.Ascend, typeof(SunStateContext))]
    public class SunAscendState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Ascend;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        public override void OnEnter(SunStateContext ctx) {
            base.OnEnter(ctx);
            ctx.BlinkTimer = 0;
            GodHostileProjectile.ClearAll(GodKind.Sun);
        }

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int burst = SunDirector.AscendBurstFrame;
            ctx.Invulnerable = true;
            ctx.NoContact = true;
            Direct(ctx);
            npc.velocity *= 0.85f;
            if (npc.velocity.LengthSquared() < 0.01f) {
                npc.velocity = Vector2.Zero;
            }

            float gather = SunDirector.Progress(Timer, 0, burst);
            if (Timer < burst) {
                ctx.Shroud = SunDirector.ShroudStrength * gather;
                ctx.BodyGlow = 0.8f * gather;
                ctx.HaloGlow = 0.5f + 0.5f * gather;
                ctx.WingPose = -gather;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.4f * gather);
                ctx.ArmLeft = 4;
                ctx.ArmRight = 4;
                ctx.ArenaGrow = GodEase(gather);
                SunVfx.Converge(npc.Center + SunGoddess.HaloOffset, 140f, 360f);
                if (Timer % 20 == 0) {
                    SunVfx.Sound(SoundID.Item29 with { Volume = 0.5f, Pitch = -0.6f + gather, MaxInstances = 2 }, npc.Center);
                }
            }
            else {
                float settle = SunDirector.Progress(Timer, burst, SunDirector.AscendDuration - burst);
                ctx.BodyGlow = 0.8f - 0.4f * settle;
                ctx.HaloGlow = 1f;
                ctx.WingPose = -1f + 0.6f * settle;
                ctx.ArmLeft = settle < 0.5f ? 4 : 0;
                ctx.ArmRight = ctx.ArmLeft;
            }

            if (At(0)) {
                SunVfx.Sound(SoundID.Item165 with { Pitch = -0.5f }, npc.Center);
            }
            if (At(burst)) {
                if (IsServer) {
                    ctx.Phase = 3;
                    ctx.AttackIndex = 0;
                    ctx.CastsSinceOverdrive = SunDirector.OverdriveEvery;
                    ctx.LastPicked = -1;
                    GodHostileProjectile.ClearAll(GodKind.Sun);
                    MarkNetUpdate(ctx);
                }
                //限制圈各端在同一拍以本体位置展开,圆心随包校正
                ctx.ArenaActive = true;
                ctx.ArenaCenter = npc.Center;
                ctx.HaloPulse = 1f;
                ctx.ShakeStrength = 0.9f;
                SunVfx.Burst(npc.Center, 4.5f);
                SunVfx.Embers(npc.Center, 70, 6f, 18f, 1.5f);
                SunVfx.Shake(npc.Center, 12f);
                SunVfx.Flash(npc.Center, 0.4f);
                SunVfx.SkyFlash(1f);
                SunVfx.Sound(SoundID.Item161 with { Pitch = -0.4f }, npc.Center);
                SunVfx.Sound(SoundID.DD2_BetsyFireballImpact with { Volume = 1f, Pitch = -0.5f }, npc.Center);
            }
            return Timer >= SunDirector.AscendDuration ? new SunHubState() : null;
        }

        private static float GodEase(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }
    }
}
