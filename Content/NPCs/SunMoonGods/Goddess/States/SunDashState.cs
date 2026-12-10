using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>猛冲(0-40原地蓄势且6-40无敌,40锁向起冲,沿途上抛3-5颗耀斑火球)</summary>
    [VaultState((int)SunStateIndex.Dash, typeof(SunStateContext))]
    public class SunDashState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Dash;

        private int flaresLeft; //仅服务端抛射计数
        private int nextFlare;

        public override Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.DashAnchor.X, SunDirector.DashAnchor.Y);

        public override void OnEnter(SunStateContext ctx) {
            base.OnEnter(ctx);
            flaresLeft = 0;
        }

        /// <summary>从当前所在侧起手,不越过玩家换边</summary>
        public override void OnPicked(SunStateContext ctx) {
            ctx.SideDir = ctx.Npc.Center.X >= ctx.Target.Center.X ? 1 : -1;
        }

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int windup = SunDirector.DashWindup;
            int flyEnd = windup + SunDirector.DashFlyFrames;
            Direct(ctx);

            //残影展开度与本体溶解透明
            float spin = Utils.GetLerpValue(0f, 30f, Timer, true) * Utils.GetLerpValue(90f, 30f, Timer, true);
            float dissolve = Utils.GetLerpValue(0f, 15f, Timer, true) * Utils.GetLerpValue(45f, 30f, Timer, true);
            ctx.DashSpin = spin;
            ctx.DashSpinClock = Timer;
            ctx.AlphaDeclared = Math.Max(0.3f, 1f - dissolve);

            if (Timer < windup) {
                npc.velocity *= 0.9f;
                ctx.Invulnerable = Timer >= SunDirector.DashInvulnStart;
                float p = Timer / (float)windup;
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
                Vector2 dir = ctx.LockedAngle.ToRotationVector2();
                npc.velocity = Vector2.Lerp(npc.velocity, dir * SunDirector.DashSpeed, SunDirector.DashLerp);
                ctx.DashTrail = Utils.GetLerpValue(windup - 10f, windup + 30f, Timer, true);
                ctx.TiltOverride = 0.3f * Math.Sign(dir.X);
                ctx.WingPose = 0.45f;
                ctx.HaloGlow = 1f;
                ctx.ArmLeft = dir.X >= 0f ? 5 : 6;
                ctx.ArmRight = dir.X >= 0f ? 6 : 5;
                SunVfx.Embers(npc.Center - dir * 30f, 2, 1f, 4f);
                if (IsServer && flaresLeft > 0 && Timer >= nextFlare) {
                    flaresLeft--;
                    nextFlare = Timer + Main.rand.Next(SunDirector.FlareGapMin, SunDirector.FlareGapMax + 1);
                    Vector2 vel = new Vector2(npc.velocity.X * SunDirector.FlareInherit + Main.rand.NextFloat(-1f, 1f) * SunDirector.FlareSideSpread,
                        -Main.rand.NextFloat(SunDirector.FlareRiseMin, SunDirector.FlareRiseMax));
                    Shoot<SunGoddessFlareBall>(ctx, npc.Center, vel, SunDirector.DmgFlareBall);
                    SunVfx.Sound(SoundID.DD2_BetsyFireballShot with { Volume = 0.6f, MaxInstances = 3 }, npc.Center);
                }
            }
            else {
                npc.velocity *= 0.92f;
            }

            if (At(SunDirector.DashSoundFrame)) {
                SunVfx.Sound(SoundID.Item160, npc.Center);
            }
            if (At(windup)) {
                //各端同式锁向,由服务端同步覆盖
                ctx.LockedAngle = DashAngle(ctx);
                if (IsServer) {
                    flaresLeft = Main.rand.Next(SunDirector.FlareCountMin, SunDirector.FlareCountMax + 1);
                    nextFlare = windup + Main.rand.Next(2, SunDirector.FlareGapMax);
                }
                npc.velocity *= 0.3f;
                ctx.HaloPulse = 1f;
                SunVfx.Burst(npc.Center, 1.6f);
                SunVfx.Shake(npc.Center, 5f, 2000f);
                SunVfx.Sound(SoundID.DD2_PhantomPhoenixShot with { Volume = 0.9f, Pitch = -0.3f }, npc.Center);
                MarkNetUpdate(ctx);
            }
            if (At(flyEnd)) {
                npc.velocity *= SunDirector.DashEndKeep;
            }
            return Timer >= flyEnd + SunDirector.DashTail(ctx.Phase) ? EndAttack(ctx) : null;
        }

        /// <summary>朝玩家一侧计算偏转角(钳在 ±DashMaxTilt 内)</summary>
        private static float DashAngle(SunStateContext ctx) {
            Vector2 diff = ctx.Target.Center - ctx.Npc.Center;
            int side = Math.Abs(diff.X) < 1f ? -ctx.SideDir : Math.Sign(diff.X);
            float tilt = MathF.Atan2(diff.Y, Math.Max(1f, Math.Abs(diff.X)));
            tilt = MathHelper.Clamp(tilt, -SunDirector.DashMaxTilt, SunDirector.DashMaxTilt);
            return side > 0 ? tilt : MathHelper.Pi - tilt;
        }
    }
}
