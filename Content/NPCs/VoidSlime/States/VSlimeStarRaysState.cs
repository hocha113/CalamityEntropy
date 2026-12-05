using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 星辰射线:史莱姆缩进星门停在玩家头顶 20 格;在玩家上方或下方一条 40 格长的水平线上排 20 个十字彩虹光点,各亮一道追着玩家预判点转的彩虹预警线
    /// 一阶段蓄 1.75 秒射出,射出后 0.25 秒在玩家另一侧再起一排,共 4 轮;二阶段蓄 1.5 秒,射出当帧就起下一排,共 6 轮
    /// 一排里每个光点的预判系数不同(0.6 到 1.4),线铺成一道扇;射出前 20 帧锁死,预告即承诺
    /// </summary>
    [VaultState((int)VSlimeStateIndex.StarRays, typeof(VSlimeStateContext))]
    public class VSlimeStarRaysState : VSlimeStateBase
    {
        private const int CloseFrames = 20;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.StarRays;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => OverheadAnchor(ctx, VSlimeDirector.PortalHeight);

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            Reseed(ctx);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            int form = ctx.Phase;
            int rounds = VSlimeDirector.RayRounds(form);
            int charge = VSlimeDirector.RayCharge(form);
            int step = charge + VSlimeDirector.RayNextDelay(form);
            int morph = VSlimeDirector.PortalMorph;
            int end = morph + (rounds - 1) * step + charge + VSlimeDirector.RayLife / 2 + CloseFrames;

            Hover(ctx, AnchorFor(ctx), 22f, 0.18f, 90f);
            VSlimeStarRainState.PortalForm(ctx, Timer, morph, end, CloseFrames);

            int round = Every(morph, step, rounds);
            if (round >= 0) {
                SpawnRow(ctx, round, charge);
            }
            for (int r = 0; r < rounds; r++) {
                if (At(morph + r * step + charge)) {
                    ctx.Pulse = 0.6f;
                    VSlimeVfx.Cue("lasershoot", ctx.Npc.Center, 1.3f, 0.7f, 3);
                }
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }

        /// <summary>第一排在上还是在下由种子定,之后上下交替;光点排在以玩家为中心的那一条水平线上</summary>
        private static void SpawnRow(VSlimeStateContext ctx, int round, int charge) {
            ctx.Pulse = 0.4f;
            VSlimeVfx.Cue("soulshine", ctx.Npc.Center, 1.6f, 0.5f, 3);
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, 0);
            int first = rng.NextBool() ? 1 : -1;
            int side = round % 2 == 0 ? first : -first;
            Vector2 center = ctx.Target.Center + new Vector2(0f, side * VSlimeDirector.RayLineOffset);
            int n = VSlimeDirector.RayPoints;
            for (int k = 0; k < n; k++) {
                float t = k / (float)(n - 1);
                Vector2 pos = center + new Vector2((t - 0.5f) * VSlimeDirector.RayLineLength, 0f);
                //扇的方向逐排翻转,有时左边预判得远,有时右边
                float lead = 0.6f + 0.8f * (round % 2 == 0 ? t : 1f - t);
                Shoot<VSlimeRayPoint>(ctx, pos, Vector2.Zero, VSlimeDirector.DmgStarRay, lead, 0f, charge);
            }
        }
    }
}
