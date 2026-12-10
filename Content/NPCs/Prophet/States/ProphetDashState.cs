using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Projectiles;
using CalamityEntropy.Content.Projectiles.Prophet;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Prophet.States
{
    /// <summary>三段冲刺(锁向后不追瞄,接触伤害仅本招与11号开启)</summary>
    [VaultState((int)ProphetStateIndex.Dash, typeof(ProphetStateContext))]
    public class ProphetDashState : ProphetStateBase
    {
        public override ProphetStateIndex StateIndex => ProphetStateIndex.Dash;

        protected override void RunAttack(ProphetStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            float difficult = ctx.Difficult;
            int phase = ctx.Phase;
            int cd = ctx.Countdown;

            if (cd == ProphetDirector.DashBeatA || cd == ProphetDirector.DashBeatB || cd == ProphetDirector.DashBeatC) {
                bool heavy = cd == ProphetDirector.DashBeatC;
                //锁向反冲并设推进窗
                npc.rotation = (PredictTarget(ctx, ProphetDirector.DashLeadFrames) - npc.Center).ToRotation();
                npc.velocity += npc.rotation.ToRotationVector2()
                    * -(heavy ? ProphetDirector.DashBackstepHeavy : ProphetDirector.DashBackstepNormal);
                npc.ai[1] = heavy ? ProphetDirector.DashThrustFramesHeavy : ProphetDirector.DashThrustFramesNormal;

                if (phase > 1) {
                    CrystalCue(npc);

                    int damage = ProjDamage(ctx);
                    Vector2 aim = (target.Center - npc.Center).normalize();
                    int layers = heavy ? ProphetDirector.DashVolleyLayersHeavy : ProphetDirector.DashVolleyLayersNormal;
                    for (int i = 0; i <= layers; i++) {
                        if (i == 0) {
                            Shoot<RuneTorrent>(ctx, npc.Center, aim * difficult * ProphetDirector.DashVolleySpeedMult,
                                damage, 4, ProphetDirector.VolleyTorrentMaxSpeed * difficult, ProphetDirector.VolleyTorrentAi1);
                        }
                        else {
                            Shoot<RuneTorrent>(ctx, npc.Center,
                                aim.RotatedBy(i * ProphetDirector.DashVolleySpread) * difficult * ProphetDirector.DashVolleySpeedMult,
                                damage, 4, ProphetDirector.VolleyTorrentMaxSpeed * difficult, ProphetDirector.VolleyTorrentAi1);
                            Shoot<RuneTorrent>(ctx, npc.Center,
                                aim.RotatedBy(i * -ProphetDirector.DashVolleySpread) * difficult * ProphetDirector.DashVolleySpeedMult,
                                damage, 4, ProphetDirector.VolleyTorrentMaxSpeed * difficult, ProphetDirector.VolleyTorrentAi1);
                        }
                    }
                }

                //单实例尾焰,冲刺期每帧续命13帧
                if (ctx.Owner.trail == null || ctx.Owner.trail.Lifetime < 1) {
                    ctx.Owner.trail = PRTLoader.NewParticle<PRT_ProminenceTrail>(npc.Center, Vector2.Zero, Color.White,
                        ProphetDirector.TrailSpawnScale);
                    ctx.Owner.trail.color1 = Color.DeepSkyBlue;
                    ctx.Owner.trail.color2 = Color.White;
                    ctx.Owner.trail.maxLength = ProphetDirector.TrailMaxLength;
                    ctx.Owner.trail.Configure(1, true, PRTDrawModeEnum.AlphaBlend, 0, -1);
                }

                //朝向变更立即同步
                MarkNetUpdate(ctx);
            }

            if (npc.ai[1] > 0) {
                npc.ai[1]--;
                npc.velocity += npc.rotation.ToRotationVector2() * difficult
                    * (cd <= ProphetDirector.DashBeatC ? ProphetDirector.DashThrustHeavyMult : ProphetDirector.DashThrust)
                    * (phase == 1 ? 1 : ProphetDirector.DashThrustPhase2Mult);
                npc.velocity *= ProphetDirector.DashDrag;
                if (ctx.Owner.trail != null) {
                    ctx.Owner.trail.Lifetime = ProphetDirector.TrailKeepAlive;
                }
                if (cd < ProphetDirector.DashBeatC) {
                    //撒弹周期=(int)(10或8/难度系数)
                    int period = (int)((phase == 1 ? ProphetDirector.DashSideBulletPeriodP1 : ProphetDirector.DashSideBulletPeriodP2) / difficult);
                    if (npc.ai[1] < ProphetDirector.DashSideBulletWindow && cd % period == 0) {
                        CEUtils.PlaySound("crystalsound" + Main.rand.Next(1, 3), Main.rand.NextFloat(0.7f, 1.3f), npc.Center);
                        int damage = ProjDamage(ctx);
                        Shoot<RuneBulletHostile>(ctx, npc.Center,
                            npc.velocity.RotatedBy(MathHelper.PiOver2) * ProphetDirector.DashSideBulletSpeedFactor * difficult,
                            damage, 2, ProphetDirector.DashSideBulletMaxSpeed * difficult);
                        Shoot<RuneBulletHostile>(ctx, npc.Center,
                            npc.velocity.RotatedBy(-MathHelper.PiOver2) * ProphetDirector.DashSideBulletSpeedFactor * difficult,
                            damage, 2, ProphetDirector.DashSideBulletMaxSpeed * difficult);
                    }
                }
            }
            else {
                npc.velocity *= ProphetDirector.DashBrakeDrag;
            }

            if (cd == ProphetDirector.DashExitBeat && IsServer) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2() * ProphetDirector.DashExitRadius);
            }
        }
    }
}
