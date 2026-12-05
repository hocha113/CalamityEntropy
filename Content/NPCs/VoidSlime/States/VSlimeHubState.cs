using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 招与招之间固定 45 帧:开头权威端从出招表取下一招并翻转侧向,随后各端按下一招的锚点绕玩家画弧游过去
    /// 游动时果冻顺着速度略微拉长;45 帧到了就切进下一招,不额外等
    /// </summary>
    [VaultState((int)VSlimeStateIndex.Hub, typeof(VSlimeStateContext))]
    public class VSlimeHubState : VSlimeStateBase
    {
        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.Hub;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            if (IsServer) {
                ctx.SideDir = -ctx.SideDir;
                ctx.PendingState = (int)VSlimeRotation.Pick(ctx);
                MarkNetUpdate(ctx);
            }
        }

        /// <summary>下一招的实例,只用来问锚点,到点直接交给状态机</summary>
        private VSlimeStateBase next;
        private int nextId = -1;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            if (ctx.PendingState != nextId) {
                nextId = ctx.PendingState;
                next = nextId >= 0 ? VSlimeRotation.Create((VSlimeStateIndex)nextId) : null;
            }
            Vector2 anchor = next != null ? next.AnchorFor(ctx) : SideAnchor(ctx);
            Orbit(ctx, anchor, VSlimeDirector.OrbitSpeed);
            float speed = npc.velocity.Length();
            ctx.Squash = -MathHelper.Clamp(speed / VSlimeDirector.OrbitSpeed, 0f, 1f) * 0.18f;
            ctx.RimGlow = 0.25f;

            if (Timer < VSlimeDirector.AttackGap || !IsServer) {
                return null;
            }
            return next ?? VSlimeRotation.Create(VSlimeRotation.Pick(ctx));
        }
    }
}
