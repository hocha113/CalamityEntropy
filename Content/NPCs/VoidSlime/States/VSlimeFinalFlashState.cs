using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 最终闪光:逼近至20格后施放6道旋转黑洞射线(期间减伤50%,每18帧天降辉星)
    /// 起始角使玩家居中、转向随机,均由服务端写入弹幕
    /// </summary>
    [VaultState((int)VSlimeStateIndex.FinalFlash, typeof(VSlimeStateContext))]
    public class VSlimeFinalFlashState : VSlimeStateBase
    {
        private const int Approach = VSlimeDirector.FlashApproachFrames;
        private const int Fire = Approach + VSlimeDirector.FlashWarn;
        private const int BeamEnd = Fire + VSlimeDirector.FlashFire;
        private const int End = BeamEnd + 30;
        private const float SkyHeight = 60f * VSlimeDirector.Tile; //天降辉星高度(px)
        private const float SkySpread = 60f * VSlimeDirector.Tile; //左右散布(px)
        private const float SkySpeed = 4f; //初速向下(px/帧)

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.FinalFlash;

        /// <summary>落点取玩家朝本体20格处(各端同算,服务端同步校正)</summary>
        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            NPC npc = ctx.Npc;
            if (ctx.Target == null) {
                return;
            }
            Vector2 away = npc.Center - ctx.Target.Center;
            Vector2 dir = away.LengthSquared() > 1f ? Vector2.Normalize(away) : -Vector2.UnitY;
            ctx.LeapFrom = npc.Center;
            ctx.LockedPoint = VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + dir * VSlimeDirector.FlashApproach, 200f);
            if (IsServer) {
                MarkNetUpdate(ctx);
            }
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            Direct(ctx);
            if (Timer < Approach) {
                float p = VSlimeDirector.Progress(Timer, 0, Approach);
                npc.velocity = Vector2.Lerp(ctx.LeapFrom, ctx.LockedPoint, VSlimeDirector.Smooth(p)) - npc.Center;
                ctx.Squash = -0.25f * MathF.Sin(p * MathHelper.Pi);
            }
            else {
                npc.velocity *= 0.8f;
            }

            float charge = VSlimeDirector.Progress(Timer, Approach, VSlimeDirector.FlashWarn);
            bool beam = Timer >= Fire && Timer < BeamEnd;
            float fade = VSlimeDirector.Progress(Timer, BeamEnd - VSlimeDirector.FlashFadeOut, VSlimeDirector.FlashFadeOut);
            ctx.BodyGlow = Timer < Fire ? 0.8f * charge * charge : 0.9f * (1f - fade);
            ctx.Swell = Timer < Fire ? 0.12f * charge : 0.06f * (1f - fade);
            ctx.RimGlow = 0.5f + 0.5f * Math.Max(charge, 1f - fade);
            ctx.SkyDarkness = 0.6f * Math.Max(charge, beam ? 1f - fade : 0f);
            ctx.SuppressHitSquash = Timer < BeamEnd;
            if (beam) {
                ctx.DamageReduction = VSlimeDirector.FlashDamageReduction;
            }
            if (Timer >= Approach && Timer < Fire) {
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.5f * charge);
                if (Timer % 2 == 0) {
                    VSlimeVfx.Converge(npc.Center, 140f, 520f, Main.rand.NextBool(4) ? DustID.RainbowMk2 : DustID.GemDiamond);
                }
            }

            if (At(Approach)) {
                ctx.Pulse = 0.6f;
                ctx.Owner.KickSpring(0.3f);
                if (IsServer) {
                    float aim = (ctx.Target.Center - npc.Center).ToRotation() + MathHelper.Pi / VSlimeDirector.FlashRays;
                    float spin = Main.rand.NextBool() ? 1f : -1f;
                    Shoot<VSlimeFinalFlash>(ctx, npc.Center, Vector2.Zero, VSlimeDirector.DmgFinalFlash, aim, spin, npc.whoAmI);
                }
            }
            if (At(Fire)) {
                ctx.Pulse = 1f;
                ctx.Owner.KickSpring(-0.5f);
            }
            int drop = Every(Fire, VSlimeDirector.FlashStarInterval, (VSlimeDirector.FlashFire - VSlimeDirector.FlashFadeOut) / VSlimeDirector.FlashStarInterval);
            if (drop >= 0 && IsServer) {
                Vector2 pos = ctx.Target.Center + new Vector2(Main.rand.NextFloat(-SkySpread, SkySpread), -SkyHeight);
                Shoot<VSlimeStar>(ctx, pos, new Vector2(Main.rand.NextFloat(-1f, 1f), SkySpeed), VSlimeDirector.DmgStar, VSlimeStar.ModeSky);
            }
            return Timer >= End ? EndAttack(ctx) : null;
        }
    }
}
