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
    /// 辉星坠落:史莱姆缩进星门,星门跟在玩家头顶 20 格;门左右各 80 格(含正下方)每隔一段放一排彩色辉星,原地凝出后加速坠落
    /// 一排里相邻辉星的间距与初速都随机;一阶段每 50 帧一排共 6 排,二阶段每 40 帧一排共 8 排,并且每秒从屏幕外拉一道瞄准玩家的预警线,0.3 秒后沿线射一发星云箭矢
    /// 星门形态没有接触伤害
    /// </summary>
    [VaultState((int)VSlimeStateIndex.StarRain, typeof(VSlimeStateContext))]
    public class VSlimeStarRainState : VSlimeStateBase
    {
        /// <summary>最后一排放出后再等这么久收门,让它落完</summary>
        private const int Tail = 70;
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
            int interval = VSlimeDirector.RainInterval(form);
            int morph = VSlimeDirector.PortalMorph;
            int lastRow = morph + (rows - 1) * interval;
            int end = lastRow + Tail;

            Hover(ctx, AnchorFor(ctx), 24f, 0.2f, 90f);
            PortalForm(ctx, Timer, morph, end, CloseFrames);

            int row = Every(morph, interval, rows);
            if (row >= 0) {
                SpawnRow(ctx, row);
            }
            if (form >= VSlimeForm.Singularity && Timer >= morph && Timer < lastRow + interval) {
                int shot = Every(morph, VSlimeDirector.RainArrowInterval, (lastRow + interval - morph) / VSlimeDirector.RainArrowInterval + 1);
                if (shot >= 0) {
                    WarnArrow(ctx, shot);
                }
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>
        /// 缩进星门与吐出来:前半段身体收窄拉长、整体缩小,后半段换成星门张开;收门时倒着来
        /// 其余招式也走这一套,门开着时没有接触伤害
        /// </summary>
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
            ctx.RimGlow = 0.6f;
        }

        /// <summary>一排辉星:从门的左边 80 格一路排到右边 80 格,间距与初速随机;整排闪一下作预告</summary>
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

        /// <summary>二阶段:从屏幕外随机方向拉一道对准玩家的预警线,0.3 秒后射出星云箭矢</summary>
        private static void WarnArrow(VSlimeStateContext ctx, int shot) {
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, 100 + shot);
            Vector2 target = ctx.Target.Center;
            Vector2 from = target + rng.NextFloat(MathHelper.TwoPi).ToRotationVector2() * VSlimeDirector.RainArrowDistance;
            Vector2 vel = (target - from).SafeNormalize(Vector2.UnitY) * VSlimeDirector.RainArrowSpeed;
            Shoot<VSlimeNebulaArrow>(ctx, from, vel, VSlimeDirector.DmgNebulaArrow, VSlimeDirector.RainArrowWarn);
        }
    }
}
