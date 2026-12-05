using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 最终闪光:死兆星 50 帧内逼到玩家 20 格处静止,放出 VSlimeFinalFlash;预警扇、蓄力、爆发与扫掠都在弹幕里
    /// 这里交代死兆星的姿态:蓄力时越聚越亮,射线期间白热;射线期间每 12 帧从玩家头顶 60 格的天上掉一颗彩虹辉星
    /// 蓄力 150 帧,射线 180 + 60 + 180 + 50 帧,收尾 30 帧
    /// </summary>
    [VaultState((int)VSlimeStateIndex.FinalFlash, typeof(VSlimeStateContext))]
    public class VSlimeFinalFlashState : VSlimeStateBase
    {
        private const int Approach = VSlimeDirector.FlashApproachFrames;
        private const int Fire = Approach + VSlimeDirector.FlashCharge;
        private const int BeamFrames = VSlimeDirector.FlashSpinA + VSlimeDirector.FlashTurn + VSlimeDirector.FlashSpinB + VSlimeDirector.FlashFadeOut;
        private const int End = Fire + BeamFrames + 30;
        /// <summary>天降辉星的出生高度与左右散布,初速向下 4 像素每帧</summary>
        private const float SkyHeight = 60f * VSlimeDirector.Tile;
        private const float SkySpread = 60f * VSlimeDirector.Tile;
        private const float SkySpeed = 4f;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.FinalFlash;

        /// <summary>落点在玩家朝本体方向 20 格处;各端拿同步过的位置各算一遍,权威端再过线校正</summary>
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

            float charge = VSlimeDirector.Progress(Timer, Approach, VSlimeDirector.FlashCharge);
            bool beam = Timer >= Fire && Timer < Fire + BeamFrames;
            float fade = VSlimeDirector.Progress(Timer, Fire + BeamFrames - VSlimeDirector.FlashFadeOut, VSlimeDirector.FlashFadeOut);
            ctx.BodyGlow = Timer < Fire ? 0.8f * charge * charge : 0.9f * (1f - fade);
            ctx.Swell = Timer < Fire ? 0.12f * charge : 0.06f * (1f - fade);
            ctx.RimGlow = 0.5f + 0.5f * Math.Max(charge, 1f - fade);
            ctx.SkyDarkness = 0.6f * Math.Max(charge, beam ? 1f - fade : 0f);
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
                    Shoot<VSlimeFinalFlash>(ctx, npc.Center, Vector2.Zero, VSlimeDirector.DmgFinalFlash, VSlimeDirector.FlashCharge, 0f, npc.whoAmI);
                }
            }
            if (At(Fire)) {
                ctx.Pulse = 1f;
                ctx.Owner.KickSpring(-0.5f);
            }
            int drop = Every(Fire, VSlimeDirector.FlashStarInterval, (BeamFrames - VSlimeDirector.FlashFadeOut) / VSlimeDirector.FlashStarInterval);
            if (drop >= 0 && IsServer) {
                Vector2 pos = ctx.Target.Center + new Vector2(Main.rand.NextFloat(-SkySpread, SkySpread), -SkyHeight);
                Shoot<VSlimeStar>(ctx, pos, new Vector2(Main.rand.NextFloat(-1f, 1f), SkySpeed), VSlimeDirector.DmgStar, VSlimeStar.ModeSky);
            }
            return Timer >= End ? EndAttack(ctx) : null;
        }
    }
}
