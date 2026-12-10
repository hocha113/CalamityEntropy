using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 辉星坠落:化无接触伤星门悬顶25格,每60帧在左右80格内排布坠落辉星(6/8排)
    /// 二阶段每150帧附加一道偏水平18度时空裂隙
    /// </summary>
    [VaultState((int)VSlimeStateIndex.StarRain, typeof(VSlimeStateContext))]
    public class VSlimeStarRainState : VSlimeStateBase
    {
        private const int Tail = 70; //末排后收门延时(帧)
        private const int CloseFrames = 20;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.StarRain;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, VSlimeDirector.PortalHeight);

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            Reseed(ctx);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int form = ctx.Phase;
            int rows = VSlimeDirector.RainRows(form);
            int interval = VSlimeDirector.RainInterval;
            int morph = VSlimeDirector.PortalMorph;
            int lastRow = morph + (rows - 1) * interval;
            int end = lastRow + Tail;

            Hover(ctx, AnchorFor(ctx), 24f, 0.2f, 90f);
            PortalForm(ctx, Timer, morph, end, CloseFrames);

            int row = Every(morph, interval, rows);
            if (row >= 0) {
                SpawnRow(ctx, row);
            }
            if (form >= VSlimeForm.Singularity && Timer >= morph && Timer < lastRow) {
                int rift = Every(morph, VSlimeDirector.RainRiftInterval, (lastRow - morph) / VSlimeDirector.RainRiftInterval + 1);
                if (rift >= 0) {
                    WarnRift(ctx, rift);
                }
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>缩进星门与吐出过渡(门开时无接触伤)</summary>
        internal static void PortalForm(VSlimeStateContext ctx, int timer, int morph, int end, int close) {
            float open = VSlimeDirector.EaseOut(VSlimeDirector.Progress(timer, morph / 2, morph - morph / 2));
            float shut = VSlimeDirector.Progress(timer, end - close, close);
            bool portal = timer >= morph / 2 && timer < end - close / 2;
            ctx.Shape = portal ? VSlimeShape.Portal : VSlimeShape.Slime;
            ctx.PortalOpen = open * (1f - VSlimeDirector.EaseIn(shut));
            if (!portal) {
                float squeeze = timer < morph ? VSlimeDirector.Progress(timer, 0, morph / 2) : 1f - VSlimeDirector.Progress(timer, end - close / 2, close / 2);
                ctx.Squash = -0.45f * squeeze;
                ctx.Swell = -0.35f * squeeze;
            }
            ctx.NoContact = portal || timer < morph;
            ctx.SuppressHitSquash = true;
            ctx.RimGlow = 0.6f;
        }

        /// <summary>左右80格内随机间距生成一排辉星</summary>
        private static void SpawnRow(VSlimeStateContext ctx, int row) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 0.5f;
            VSlimeVfx.Cue("soulshine", npc.Center, 1.4f + row * 0.03f, 0.45f, 3);
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, row + 1);
            float x = npc.Center.X - VSlimeDirector.RainHalfWidth + rng.NextFloat(0f, VSlimeDirector.RainSpacingMax);
            float right = npc.Center.X + VSlimeDirector.RainHalfWidth;
            while (x <= right) {
                Vector2 pos = new Vector2(x, npc.Center.Y + rng.NextFloat(-18f, 18f));
                Vector2 vel = new Vector2(0f, rng.NextFloat(VSlimeDirector.RainSpeedMin, VSlimeDirector.RainSpeedMax));
                Shoot<VSlimeStar>(ctx, pos, vel, VSlimeDirector.DmgStar, VSlimeStar.ModeRain);
                x += rng.NextFloat(VSlimeDirector.RainSpacingMin, VSlimeDirector.RainSpacingMax);
            }
        }

        /// <summary>二阶段附加偏水平18度时空裂隙</summary>
        private static void WarnRift(VSlimeStateContext ctx, int rift) {
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, 100 + rift);
            float angle = rng.NextBool() ? VSlimeDirector.RainRiftTilt : -VSlimeDirector.RainRiftTilt;
            Shoot<VSlimeSpacetimeRift>(ctx, ctx.Target.Center, Vector2.Zero, VSlimeDirector.DmgRift, angle, VSlimeDirector.RiftWarn, VSlimeDirector.RiftOpen);
        }
    }
}
