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
    /// 终极黑洞:死兆星冲到玩家斜上方 30 格,原地闪白光,45 帧内长成半径 25 格的黑洞,边长边升到玩家头顶,下沿离玩家 20 格
    /// 成形后悬停 5 秒:吸住玩家、慢慢压下来,同时从玩家那一侧 120 格外吸入成串的彩虹星弹;视界外有折射水波与强透镜
    /// 公平阀:成形前没有伤害,吸力从成形前半程才开始爬;吸力每帧最多 4.2 像素,远小于玩家飞行速度;跟玩家的限速只有 6,横着飞能甩开
    /// 黑洞就是本体,死于视界用「中微子」那条死亡文本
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
        /// <summary>死兆星本体的可见半径,黑洞从它长出来、最后缩回它</summary>
        private const float SeedRadius = 60f;
        /// <summary>逼近点在玩家正上方左右各 57 度以内</summary>
        private const float ApproachCone = 1f;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.UltimateHole;

        /// <summary>逼近点:玩家正上方左右 57 度以内、离玩家 30 格;各端拿同步过的位置各算一遍,权威端再过线校正</summary>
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

        /// <summary>悬停点:黑洞下沿在玩家头顶,间距随时间收紧</summary>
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
                //冲刺:减速带的缓出,死兆星白光越聚越亮
                float p = VSlimeDirector.Progress(Timer, 0, Approach);
                Direct(ctx);
                npc.velocity = Vector2.Lerp(ctx.LeapFrom, ctx.LockedPoint, VSlimeDirector.EaseOut(p)) - npc.Center;
                ctx.BodyGlow = 0.6f * p;
                ctx.RimGlow = 0.5f + 0.5f * p;
            }
            else if (Timer < Formed) {
                //长大的同时升到悬停点,限速 18
                Direct(ctx);
                Vector2 to = HoverPoint(ctx, Timer) - npc.Center;
                float dist = to.Length();
                npc.velocity = dist > 1f ? to / dist * Math.Min(dist, VSlimeDirector.HoleRiseSpeed) : Vector2.Zero;
            }
            else if (Timer < CloseFrom) {
                Hover(ctx, HoverPoint(ctx, Timer), VSlimeDirector.HoleFollowSpeed, 0.06f, 160f);
            }
            else {
                Direct(ctx);
                npc.velocity *= 0.88f;
            }

            ctx.Shape = asHole ? VSlimeShape.Hole : VSlimeShape.Slime;
            ctx.FormRadius = radius;
            ctx.SkyDarkness = 0.45f * grow * (1f - close);
            ctx.NoContact = !formed;
            if (formed) {
                ctx.ContactBase = VSlimeDirector.DmgUltimateHole;
                ctx.HazardRadius = radius * VSlimeDirector.HoleHitShrink;
            }
            //吸力从成形前半程开始爬,收拢时一起退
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
                if (formed && Timer % 30 == 0) {
                    VSlimeVfx.Shake(npc.Center, 2.5f);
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

        /// <summary>
        /// 一拍吸入几发星弹:出生在黑洞指向玩家的方向左右 55 度内、离圆心 120 格处,带径向与切向初速
        /// 切向一拍顺一拍逆,两股星流交叉着拐进视界;出生方位只在权威端掷,位置和初速随出生包过线
        /// </summary>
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
