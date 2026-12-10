using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>招间45帧衔接:服务端先选下一招并翻侧向,各端绕玩家飞向起手锚点(末24帧亮描边)</summary>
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

        private VSlimeStateBase next; //缓存下一招实例以查锚点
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
            ctx.Outline = VSlimeDirector.Smooth(VSlimeDirector.Progress(Timer, VSlimeDirector.AttackGap - VSlimeDirector.OutlineLead, VSlimeDirector.OutlineLead));

            if (Timer < VSlimeDirector.AttackGap || !IsServer) {
                return null;
            }
            return next ?? VSlimeRotation.Create(VSlimeRotation.Pick(ctx));
        }
    }
}
