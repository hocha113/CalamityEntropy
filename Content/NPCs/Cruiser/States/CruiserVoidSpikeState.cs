using CalamityEntropy.Content.NPCs.Cruiser.Core;
using CalamityEntropy.Content.Projectiles.Cruiser;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Cruiser.States
{
    /// <summary>虚空尖刺:盘旋四轮齐射;转阶段进入时沿用残余 ChangeCounter</summary>
    [VaultState((int)CruiserStateIndex.VoidSpike, typeof(CruiserStateContext))]
    public class CruiserVoidSpikeState : CruiserStateBase
    {
        public override CruiserStateIndex StateIndex => CruiserStateIndex.VoidSpike;

        public override IVaultState<CruiserStateContext> OnUpdate(CruiserStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;

            npc.velocity = npc.velocity.normalize()
                * (npc.velocity.Length() + (CruiserDirector.SpikeSpeedTarget - npc.velocity.Length()) * CruiserDirector.SpikeSpeedLerp);
            npc.velocity = CEUtils.RotateTowardsAngle(npc.velocity.ToRotation(),
                (player.Center - npc.Center).ToRotation(), CruiserDirector.SpikeTurnRate, false).ToRotationVector2()
                * npc.velocity.Length();

            ctx.ChangeCounter++;
            //仅服务端在指定帧齐射
            if (ctx.ChangeCounter == CruiserDirector.SpikeRingFrameA
                || ctx.ChangeCounter == CruiserDirector.SpikeRingFrameB
                || ctx.ChangeCounter == CruiserDirector.SpikeRingFrameC
                || ctx.ChangeCounter == CruiserDirector.SpikeRingFrameD) {
                if (IsServer) {
                    for (float i = 0; i < 360; i += CruiserDirector.SpikeRingAngleStep) {
                        Shoot(ctx, ModContent.ProjectileType<VoidSpike>(), npc.Center,
                            MathHelper.ToRadians(i).ToRotationVector2() * CruiserDirector.SpikeRingSpeed);
                    }
                    MarkNetUpdate(ctx);
                }
            }
            if (ctx.ChangeCounter > CruiserDirector.SpikeDuration) {
                return NextAttack(ctx);
            }
            return null;
        }
    }
}
