using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 终极黑洞:逼近30格后45帧长成半径25格黑洞,成形后以20格/秒缓慢追击玩家持续5秒,强吸玩家并吸入减速彩虹星弹
    /// 成形前抬升留安全距且无伤害(吸力上限8.4px/帧);死于视界触发中微子死亡文本
    /// </summary>
    [VaultState((int)VSlimeStateIndex.UltimateHole, typeof(VSlimeStateContext))]
    public class VSlimeUltimateHoleState : VSlimeStateBase
    {
        private const int Approach = VSlimeDirector.HoleApproachFrames;
        private const int Formed = Approach + VSlimeDirector.HoleGrow;
        private const int CloseFrom = Formed + VSlimeDirector.HoleDuration;
        private const int Closed = CloseFrom + VSlimeDirector.HoleClose;
        private const int End = Closed + 12;
        private const int FeedEnd = CloseFrom - VSlimeDirector.HoleFeedStop;
        private const float SeedRadius = 60f; //起始可见半径(px)
        private const float ApproachCone = 1f; //逼近点正上方左右57度(弧度)

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.UltimateHole;

        /// <summary>定逼近点(正上方57度内30格,各端同算服务端同步校正)</summary>
        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            NPC npc = ctx.Npc;
            if (ctx.Target == null) {
                return;
            }
            Vector2 away = npc.Center - ctx.Target.Center;
            float tilt = MathHelper.Clamp(MathHelper.WrapAngle(away.ToRotation() + MathHelper.PiOver2), -ApproachCone, ApproachCone);
            ctx.LeapFrom = npc.Center;
            ctx.LockedPoint = VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + (tilt - MathHelper.PiOver2).ToRotationVector2() * VSlimeDirector.HoleApproach);
            if (IsServer) {
                MarkNetUpdate(ctx);
            }
        }

        /// <summary>悬停点(下沿距玩家随时间收紧)</summary>
        private static Vector2 HoverPoint(VSlimeStateContext ctx, int timer) {
            float gap = VSlimeDirector.HoleHoverGap - VSlimeDirector.HoleCreep * Math.Max(0, timer - Formed);
            return ctx.Target.Center - new Vector2(0f, VSlimeDirector.HoleRadius + gap);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            float grow = VSlimeDirector.EaseOut(VSlimeDirector.Progress(Timer, Approach, VSlimeDirector.HoleGrow));
            float close = VSlimeDirector.Progress(Timer, CloseFrom, VSlimeDirector.HoleClose);
            float radius = MathHelper.Lerp(SeedRadius, VSlimeDirector.HoleRadius, grow * (1f - VSlimeDirector.EaseIn(close)));
            bool formed = Timer >= Formed && Timer < CloseFrom;
            bool asHole = Timer >= Approach && close < 0.75f;

            if (Timer < Approach) {
                //逼近
                float p = VSlimeDirector.Progress(Timer, 0, Approach);
                Direct(ctx);
                npc.velocity = Vector2.Lerp(ctx.LeapFrom, ctx.LockedPoint, VSlimeDirector.EaseOut(p)) - npc.Center;
                ctx.BodyGlow = 0.6f * p;
                ctx.RimGlow = 0.5f + 0.5f * p;
            }
            else if (Timer < Formed) {
                //成形抬升
                Direct(ctx);
                Vector2 to = HoverPoint(ctx, Timer) - npc.Center;
                float dist = to.Length();
                npc.velocity = dist > 1f ? to / dist * Math.Min(dist, VSlimeDirector.HoleRiseSpeed) : Vector2.Zero;
            }
            else if (Timer < CloseFrom) {
                //成形后以20格/秒直接缓慢追击玩家(不再只悬停头顶)
                Hover(ctx, ctx.Target.Center, VSlimeDirector.HoleChaseSpeed, 0.08f, 40f);
            }
            else {
                Direct(ctx);
                npc.velocity *= 0.88f;
            }

            ctx.Shape = asHole ? VSlimeShape.Hole : VSlimeShape.Slime;
            ctx.FormRadius = radius;
            ctx.SuppressHitSquash = true;
            ctx.SkyDarkness = 0.45f * grow * (1f - close);
            ctx.NoContact = !formed;
            if (formed) {
                ctx.ContactBase = VSlimeDirector.DmgUltimateHole;
                ctx.HazardRadius = radius * VSlimeDirector.HoleHitShrink;
            }
            //成形半程起吸力渐增
            float pull = VSlimeDirector.Progress(Timer, Approach + VSlimeDirector.HoleGrow / 2, VSlimeDirector.HoleGrow / 2) * (1f - close);
            if (pull > 0f) {
                ctx.PullStrength = VSlimeDirector.HolePull * pull;
                ctx.PullRange = VSlimeDirector.HolePullRange;
            }

            float presence = grow * (1f - close);
            if (presence > 0.01f && !Main.dedServ) {
                VDScreenFx.ReportLens(npc.Center, VSlimeDirector.HoleLens * presence, VSlimeDirector.HoleLensRadius * Math.Max(0.3f, radius / VSlimeDirector.HoleRadius));
                VSlimeScreenFx.ReportRipple(npc.Center, radius, presence);
                if (Timer % 2 == 0) {
                    VSlimeVfx.Converge(npc.Center, radius * 1.05f, radius * 1.7f, Main.rand.NextBool(3) ? DustID.GemAmethyst : DustID.GemDiamond);
                }
                if (Timer % VSlimeDirector.HoleShakeInterval == 0) {
                    VSlimeVfx.Shake(npc.Center, VSlimeDirector.HoleShake * presence);
                }
            }

            if (At(Approach)) {
                ctx.Pulse = 1f;
                ctx.Owner.KickSpring(-0.4f);
                VSlimeVfx.Burst(npc.Center, 3.5f, Color.White, Color.White);
                VSlimeVfx.Flash(npc.Center, 0.35f);
                VSlimeVfx.SkyFlash(0.8f);
                VSlimeVfx.Shake(npc.Center, 10f);
                VSlimeVfx.Cue("truemoonlighthit", npc.Center, 0.8f, 0.8f, 2);
                VSlimeVfx.Cue("BlackholeSpawn", npc.Center, 0.45f, 1f, 2);
            }
            if (At(Formed)) {
                VSlimeVfx.Cue("VortexSpawn", npc.Center, 0.6f, 0.9f, 2);
                VSlimeVfx.Shake(npc.Center, 8f);
            }
            if (At(CloseFrom)) {
                VSlimeVfx.Cue("blackholeEnd", npc.Center, 0.7f, 1f, 2);
            }
            if (At(Closed)) {
                ctx.Pulse = 0.7f;
                ctx.Owner.KickSpring(0.4f);
                VSlimeVfx.Burst(npc.Center, 2.4f, VSlimeVfx.Lavender, Color.White);
            }

            int beat = Every(Formed, VSlimeDirector.HoleFeedInterval, (FeedEnd - Formed) / VSlimeDirector.HoleFeedInterval);
            if (beat >= 0) {
                Feed(ctx, beat, radius);
            }
            return Timer >= End ? EndAttack(ctx) : null;
        }

        /// <summary>玩家侧左右55度120格外交叉吸入星弹(仅服务端随机并同步)</summary>
        private static void Feed(VSlimeStateContext ctx, int beat, float radius) {
            if (!IsServer) {
                return;
            }
            NPC npc = ctx.Npc;
            float toward = (ctx.Target.Center - npc.Center).ToRotation();
            for (int i = 0; i < VSlimeDirector.HoleFeedCount; i++) {
                Vector2 dir = (toward + Main.rand.NextFloat(-VSlimeDirector.HoleFeedSpread, VSlimeDirector.HoleFeedSpread)).ToRotationVector2();
                float sign = (beat + i) % 2 == 0 ? 1f : -1f;
                Vector2 tangent = dir.RotatedBy(MathHelper.PiOver2) * sign;
                float jitter = Main.rand.NextFloat(0.85f, 1.15f);
                Vector2 vel = (-dir * VSlimeDirector.HoleFeedRadial + tangent * VSlimeDirector.HoleFeedTangent) * jitter;
                Shoot<VSlimeStar>(ctx, npc.Center + dir * VSlimeDirector.HoleFeedRadius, vel, VSlimeDirector.DmgStar, VSlimeStar.ModeFeed, npc.whoAmI, radius);
            }
        }
    }
}
