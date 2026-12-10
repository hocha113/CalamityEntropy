using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>脱战:清场,缩进星门向上游走并淡出,目标回来就回连接段接着打</summary>
    [VaultState((int)VSlimeStateIndex.Despawn, typeof(VSlimeStateContext))]
    public class VSlimeDespawnState : VSlimeStateBase
    {
        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.Despawn;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            VSlimeHostileProjectile.ClearAll();
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            //归墟期间不走这里,它自己数脱战
            if (ctx.TargetValid && IsServer) {
                return new VSlimeHubState();
            }
            ctx.NoContact = true;
            Direct(ctx);
            npc.velocity.Y -= 0.35f;
            npc.velocity *= 0.97f;
            float fade = 1f - VSlimeDirector.Progress(Timer, 30, VSlimeDirector.NoTargetDespawnFrames - 30);
            ctx.AlphaDeclared = fade;
            ctx.SkyIntensity = fade;
            ctx.Squash = -0.2f;
            ctx.SuppressHitSquash = true;
            if (Timer > VSlimeDirector.NoTargetDespawnFrames && IsServer) {
                npc.active = false;
                npc.netUpdate = true;
            }
            return null;
        }
    }
}
