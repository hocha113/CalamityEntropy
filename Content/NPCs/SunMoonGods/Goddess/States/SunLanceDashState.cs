using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>二阶段长枪猛冲(侧面720px蓄势30帧后纯水平冲刺,沿途放置竖直长枪对)</summary>
    [VaultState((int)SunStateIndex.LanceDash, typeof(SunStateContext))]
    public class SunLanceDashState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.LanceDash;

        private float traveled; //仅服务端累计路程(px)
        private float nextPair;
        private int pairs;

        public override Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.LanceDashSideDistance, 0f);

        public override void OnPicked(SunStateContext ctx) {
            ctx.SideDir = ctx.Npc.Center.X >= ctx.Target.Center.X ? 1 : -1;
        }

        public override void OnEnter(SunStateContext ctx) {
            base.OnEnter(ctx);
            traveled = 0f;
            nextPair = float.MaxValue;
            pairs = 0;
        }

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int windup = SunDirector.LanceDashWindup;
            int flyEnd = windup + SunDirector.LanceDashFlyFrames;

            if (At(SunDirector.DashSoundFrame)) {
                SunVfx.Sound(SoundID.Item160 with { Pitch = 0.3f }, npc.Center);
            }
            //锁向先于运动分支,各端同算由服务端覆盖
            if (At(windup)) {
                ctx.LockedAngle = ctx.Target.Center.X >= npc.Center.X ? 0f : MathHelper.Pi;
                npc.velocity *= 0.2f;
                ctx.HaloPulse = 1f;
                SunVfx.Burst(npc.Center, 1.6f);
                SunVfx.Shake(npc.Center, 5f, 2000f);
                SunVfx.Sound(SoundID.DD2_PhantomPhoenixShot with { Volume = 0.9f, Pitch = 0f }, npc.Center);
                if (IsServer) {
                    traveled = 0f;
                    nextPair = Main.rand.NextFloat(SunDirector.LanceDashPairMin, SunDirector.LanceDashPairMax) * 0.5f;
                }
                MarkNetUpdate(ctx);
            }

            if (Timer < windup) {
                float p = Timer / (float)windup;
                Hover(ctx, AnchorFor(ctx), 34f, 0.3f, 160f);
                ctx.DashSpin = p;
                ctx.DashSpinClock = Timer;
                ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.5f + 0.5f * p);
                ctx.WingPose = 0.6f * p;
                ctx.ArmLeft = 1;
                ctx.ArmRight = 1;
                ctx.BodyGlow = 0.4f * p;
                if (Timer % 2 == 0) {
                    SunVfx.Converge(npc.Center, 90f, 220f);
                }
            }
            else if (Timer < flyEnd) {
                Direct(ctx);
                Vector2 dir = ctx.LockedAngle.ToRotationVector2();
                npc.velocity = Vector2.Lerp(npc.velocity, dir * SunDirector.LanceDashSpeed, SunDirector.LanceDashLerp);
                npc.velocity.Y = 0f;
                ctx.DashTrail = 1f;
                ctx.TiltOverride = 0.3f * Math.Sign(dir.X);
                ctx.WingPose = 0.45f;
                ctx.HaloGlow = 1f;
                ctx.ArmLeft = dir.X >= 0f ? 5 : 6;
                ctx.ArmRight = dir.X >= 0f ? 6 : 5;
                if (IsServer) {
                    DropPairs(ctx, dir);
                }
            }
            else {
                Direct(ctx);
                npc.velocity *= 0.9f;
            }
            return Timer >= flyEnd + SunDirector.LanceDashTail ? EndAttack(ctx) : null;
        }

        /// <summary>按累计路程在当前位移段内放置上下长枪对</summary>
        private void DropPairs(SunStateContext ctx, Vector2 dir) {
            NPC npc = ctx.Npc;
            float step = Math.Abs(npc.velocity.X);
            float before = traveled;
            traveled += step;
            while (nextPair <= traveled) {
                Vector2 pos = npc.Center + dir * (nextPair - before);
                float hue = (pairs % 4) / 3f;
                Shoot<SunGoddessLance>(ctx, pos, Vector2.Zero, SunDirector.DmgLance, -MathHelper.PiOver2, hue);
                Shoot<SunGoddessLance>(ctx, pos, Vector2.Zero, SunDirector.DmgLance, MathHelper.PiOver2, hue);
                pairs++;
                nextPair += Main.rand.NextFloat(SunDirector.LanceDashPairMin, SunDirector.LanceDashPairMax);
            }
        }
    }
}
