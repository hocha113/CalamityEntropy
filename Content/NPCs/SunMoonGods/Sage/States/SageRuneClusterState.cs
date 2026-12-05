using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>先知 2 号符文晶簇:每 60 帧闪到玩家前进方向、朝玩家起跑,半拍后沿速度方向吐出高速晶体,二阶段左右再各一根;最后一段只做回收运动</summary>
    [VaultState((int)SageStateIndex.RuneCluster, typeof(SageStateContext))]
    public class SageRuneClusterState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.RuneCluster;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneCluster);
        /// <summary>最后一次闪现在倒计时 120</summary>
        protected override int TailFrom(SageStateContext ctx) => ProphetDirector.ClusterHomeBelow;

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = Difficult(ctx);
            int phase = ctx.Phase;
            int cd = Cd;

            npc.velocity *= ProphetDirector.ClusterDrag;
            if (cd < ProphetDirector.ClusterHomeBelow) {
                //照搬先知原式,方向是从悬停点指向本体
                npc.velocity += (npc.Center - (target.Center + (npc.Center - target.Center).normalize()
                    .RotatedBy(ProphetDirector.ClusterHomeAngle) * ProphetDirector.ClusterHomeRadius)).normalize() * ProphetDirector.ClusterHomeAccel;
            }
            ctx.Face = SageFaceMode.Velocity;

            if (cd >= ProphetDirector.ClusterActiveAbove && cd % ProphetDirector.ClusterPeriod == ProphetDirector.ClusterBlinkPhase) {
                Teleport(ctx, target.Center + target.velocity.SafeNormalize(CEUtils.randomRot().ToRotationVector2())
                    * ProphetDirector.ClusterBlinkRadius / difficult);
                //起跑速度是运动,各端都写;客户端此刻还没收到落点,下一包会把位置与速度一起纠回来
                npc.velocity = (target.Center - npc.Center).normalize() * ProphetDirector.ClusterLaunchSpeed;
            }

            if (cd >= ProphetDirector.ClusterActiveAbove && cd % ProphetDirector.ClusterPeriod == ProphetDirector.ClusterFirePhase) {
                ctx.CrestPulse = 0.6f;
                Vector2 aim = npc.velocity.SafeNormalize((target.Center - npc.Center).normalize());
                int shots = phase == 1 ? ProphetDirector.ClusterShotsP1 : ProphetDirector.ClusterShotsP2;
                for (int i = 0; i < shots; i++) {
                    if (i == 0) {
                        Fire<SageRuneCrystal>(ctx, npc.Center, aim * ProphetDirector.ClusterSpeed);
                        continue;
                    }
                    Fire<SageRuneCrystal>(ctx, npc.Center, aim.RotatedBy(ProphetDirector.ClusterSpread * i) * ProphetDirector.ClusterSpeed);
                    Fire<SageRuneCrystal>(ctx, npc.Center, aim.RotatedBy(-ProphetDirector.ClusterSpread * i) * ProphetDirector.ClusterSpeed);
                }
            }
        }
    }
}
