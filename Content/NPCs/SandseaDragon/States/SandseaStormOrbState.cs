using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 二阶段 3 电球:蓝色轮廓,停在玩家侧前方,头对着玩家张口花 1.5 秒积蓄一个半径 7 格的蓝色大电球,电流从四周汇进嘴里
    /// 放球时本体后坐弹开;电球追玩家 9 秒,速度参照星云奥秘的追踪弹,转向很差,到时缩小消失,命中带电 2 秒
    /// 子阶段:0 就位 1 蓄力 2 后坐
    /// </summary>
    [VaultState((int)SandseaStateIndex.StormOrb, typeof(SandseaStateContext))]
    public class SandseaStormOrbState : SandseaStateBase
    {
        private const int ApproachPhase = 0;
        private const int ChargePhase = 1;
        private const int RecoilPhase = 2;

        /// <summary>离就位点这么近就开始蓄力</summary>
        private const float ApproachReach = 120f;
        /// <summary>蓄力时一边对准玩家一边慢游,速度从 7 收到 2.5,太慢转不动头</summary>
        private const float ChargeSpeedStart = 7f;
        private const float ChargeSpeedEnd = 2.5f;
        /// <summary>汇聚电火花离嘴的距离范围与速度</summary>
        private const float ConvergeNear = 150f;
        private const float ConvergeFar = 280f;
        private const float ConvergeSpeed = 9f;
        /// <summary>蓄力期间电流噼啪声的间隔</summary>
        private const int ZapInterval = 15;

        public override SandseaStateIndex StateIndex => SandseaStateIndex.StormOrb;

        public override Vector2 AnchorFor(SandseaStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SandseaDirector.OrbHoldOffset.X, SandseaDirector.OrbHoldOffset.Y);

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            switch (ctx.Combo) {
                case ApproachPhase: {
                    Vector2 anchor = AnchorFor(ctx);
                    Steer(ctx, anchor, SandseaDirector.HubFlySpeed, 0.8f, 160f);
                    DeclareOutline(ctx, SandseaVfx.StormBlue, SandseaDirector.Progress(PhaseTime(ctx), 0, 20));
                    if (IsServer && (Vector2.Distance(npc.Center, anchor) < ApproachReach || PhaseTime(ctx) >= SandseaDirector.OrbApproachMax)) {
                        Shoot<SandseaStormOrb>(ctx, ctx.Owner.SnoutWorld(90f), Vector2.Zero, SandseaDirector.DmgStormOrb, npc.whoAmI, ctx.Target.whoAmI);
                        SetPhase(ctx, ChargePhase);
                    }
                    break;
                }
                case ChargePhase:
                    RunCharge(ctx);
                    break;
                default: {
                    if (FirstSight(ctx)) {
                        npc.velocity = -npc.rotation.ToRotationVector2() * SandseaDirector.OrbRecoilSpeed;
                    }
                    if (CueEnter(ctx)) {
                        ctx.EyeFlash = 1f;
                        ctx.ShakeStrength = 1f;
                        SandseaVfx.Sound(SoundID.Item117 with { Volume = 1f, Pitch = -0.4f, MaxInstances = 2 }, npc.Center);
                        SandseaVfx.Cue("shockBlast", npc.Center, 0.8f, 0.85f, 2);
                        SandseaVfx.Shake(npc.Center, 8f);
                    }
                    npc.velocity *= SandseaDirector.OrbRecoilDrag;
                    ctx.Mode = SandseaMoveMode.Direct;
                    ctx.FreeBrake = true;
                    float k = SandseaDirector.Progress(PhaseTime(ctx), 0, SandseaDirector.OrbRecoil);
                    DeclareOutline(ctx, SandseaVfx.StormBlue, 1f - k);
                    ctx.JawOpen = 1f - k;
                    ctx.HeadTilt = 0.35f * (1f - k);
                    if (IsServer && PhaseTime(ctx) >= SandseaDirector.OrbRecoil) {
                        return EndAttack(ctx);
                    }
                    break;
                }
            }
            return null;
        }

        /// <summary>蓄力:头对着玩家张口,电火花从四周汇进嘴前的电球,轮廓与背鳍越来越亮</summary>
        private void RunCharge(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            int t = PhaseTime(ctx);
            float k = SandseaDirector.Progress(t, 0, SandseaDirector.OrbCharge);
            SteerHeading(ctx, (ctx.Target.Center - npc.Center).ToRotation(), MathHelper.Lerp(ChargeSpeedStart, ChargeSpeedEnd, k), 0.5f);
            DeclareOutline(ctx, SandseaVfx.StormBlue, 1f);
            ctx.JawOpen = Math.Min(1f, k * 2f);
            ctx.GlowBoost = 0.4f + 0.6f * k;
            ctx.Effort = 0.4f;
            ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.3f * k);
            if (CueEnter(ctx)) {
                ctx.EyeFlash = 1f;
                ctx.EyeTint = SandseaVfx.StormBlue;
                SandseaVfx.Cue("lasercharge", npc.Center, 0.7f, 0.75f, 2);
            }
            if (t % ZapInterval == 0) {
                SandseaVfx.Sound(SoundID.DD2_LightningAuraZap with { Volume = 0.5f + 0.4f * k, Pitch = -0.2f + 0.4f * k, MaxInstances = 3 }, npc.Center);
            }
            if (!Main.dedServ && Main.rand.NextFloat() < 0.5f + 0.5f * k) {
                Vector2 mouth = ctx.Owner.SnoutWorld(90f);
                Vector2 from = mouth + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(ConvergeNear, ConvergeFar);
                Vector2 v = (mouth - from).SafeNormalize(Vector2.Zero) * ConvergeSpeed * (0.8f + 0.6f * k);
                PRTLoader.NewParticle<PRT_SparkCal>(from, v, Color.Lerp(SandseaVfx.StormBlue, Color.White, Main.rand.NextFloat(0.5f)), Main.rand.NextFloat(0.5f, 0.9f))
                    .Configure(false, (int)((from - mouth).Length() / v.Length()));
            }
            if (IsServer && t >= SandseaDirector.OrbCharge) {
                SetPhase(ctx, RecoilPhase);
            }
        }
    }
}
