using CalamityEntropy.Content.NPCs.Apsychos.Core;
using CalamityEntropy.Content.Projectiles.ApsychosProjs;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Apsychos.States
{
    /// <summary>甩尾:蓄力 60 帧后沿同步朝向突进弹出尾刺,按血量循环 3 或 6 次</summary>
    [VaultState((int)ApsychosStateIndex.TailDash, typeof(ApsychosStateContext))]
    public class ApsychosTailDashState : ApsychosStateBase
    {
        public override ApsychosStateIndex StateIndex => ApsychosStateIndex.TailDash;

        private bool launched;

        public override void OnEnter(ApsychosStateContext ctx) {
            base.OnEnter(ctx);
            launched = false;
        }

        public override IVaultState<ApsychosStateContext> OnUpdate(ApsychosStateContext ctx) {
            NPC npc = ctx.Npc;
            NPC tail = ctx.Tail;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;

            ctx.TailStyle = ApsychosTailStyle.OnePoint;
            ctx.Num1++;
            if (ctx.Num1 < ApsychosDirector.TailDashWindupFrames) {
                launched = false;
                float targetRot = (player.Center - npc.Center).ToRotation();
                if (ctx.Num1 > ApsychosDirector.TailDashRetractStartFrame) {
                    ctx.Num3 = float.Lerp(ctx.Num3, ApsychosDirector.TailDashRetractTarget, ApsychosDirector.TailDashRetractLerp);
                }
                tail.Center = npc.Center + npc.rotation.ToRotationVector2() * ctx.Num3;
                if (ctx.Num1 > ApsychosDirector.TailDashAimStartFrame) {
                    npc.rotation = CEUtils.RotateTowardsAngle(npc.rotation, targetRot, ApsychosDirector.TailDashRotateFixed, true);
                    npc.rotation = CEUtils.RotateTowardsAngle(npc.rotation, targetRot, ApsychosDirector.TailDashRotateLerp, false);
                }
                npc.velocity *= ApsychosDirector.TailDashWindupDrag;
                float spd = Utils.Remap(ctx.TargetDistance,
                    ApsychosDirector.ApproachNearDistance, ApsychosDirector.ApproachFarDistance,
                    ApsychosDirector.TailDashThrustNear, ApsychosDirector.TailDashThrustFar);
                npc.velocity += npc.rotation.ToRotationVector2() * spd * enrange;
            }
            if (ctx.Num1 >= ApsychosDirector.TailDashWindupFrames && !launched) {
                launched = true;
                if (!CuePassed(ctx.Num1, ApsychosDirector.TailDashWindupFrames)) {
                    npc.velocity = npc.rotation.ToRotationVector2() * ApsychosDirector.TailDashLaunchSpeed * enrange;
                    MarkNetUpdate(ctx);
                }
            }
            if (ctx.Num1 >= ApsychosDirector.TailDashWindupFrames) {
                npc.velocity *= ApsychosDirector.TailDashLungeDrag;
                ctx.Num2 *= ApsychosDirector.TailDashExtendDamp;
                ctx.Num2 += ApsychosDirector.TailDashExtendAccel;
                ctx.Num3 += ctx.Num2;
                tail.Center = npc.Center + npc.rotation.ToRotationVector2() * ctx.Num3;
                if (ctx.Num3 > ApsychosDirector.TailDashStrikeDistance) {
                    CEUtils.PlaySound("scatter", 1.6f, npc.Center, volume: 0.9f);
                    Shoot<ApsychosTailShoot>(ctx, tail.Center, tail.rotation.ToRotationVector2() * ApsychosDirector.TailDashProjSpeed * enrange,
                        ApsychosDirector.TailDashDamageMult, npc.scale);
                    ctx.TailDashReps++;
                    ctx.Num1 = 0f;
                    ctx.Num2 = 0f;
                    MarkNetUpdate(ctx);
                }
            }
            if (ctx.TailDashReps > ApsychosDirector.TailDashReps(npc)) {
                ctx.TailDashReps = 0;
                return NextAttack(ctx);
            }
            return null;
        }
    }
}
