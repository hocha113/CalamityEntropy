using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Projectiles.Prophet;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Prophet.States
{
    /// <summary>大激光(周围250px见方有实心块则中止并压倒计时至30,承伤×0.5、减伤0.50)</summary>
    [VaultState((int)ProphetStateIndex.GrandLaser, typeof(ProphetStateContext))]
    public class ProphetGrandLaserState : ProphetStateBase
    {
        public override ProphetStateIndex StateIndex => ProphetStateIndex.GrandLaser;

        protected override void RunAttack(ProphetStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int cd = ctx.Countdown;

            npc.velocity *= ProphetDirector.LaserDrag;
            npc.rotation = (target.Center - npc.Center).ToRotation();

            if (cd == ProphetDirector.LaserSetupBeat) {
                //清除场上残留符文晶体
                int type = ModContent.ProjectileType<RuneCrystalTop>();
                foreach (Projectile p in Main.ActiveProjectiles) {
                    if (p.type == type) {
                        p.Kill();
                    }
                }
                npc.velocity *= 0;

                if (IsServer) {
                    //存在有效禁忌档案馆坐标时传送至档案馆
                    if (EDownedBosses.ForbiddenArchiveCenter.X >= 0) {
                        Teleport(ctx, EDownedBosses.GetDungeonArchiveCenterPos() + new Vector2(0, ProphetDirector.LaserArchiveOffsetY));
                    }
                    if (CEUtils.getDistance(npc.Center, target.Center) > ProphetDirector.LaserFallbackDistance) {
                        Teleport(ctx, target.Center - target.velocity.SafeNormalize(-Vector2.UnitY) * ProphetDirector.LaserFallbackRadius);
                    }
                }
            }

            Vector2 focus = npc.Center + new Vector2(0, ProphetDirector.LaserFocusOffsetY);

            if (cd > ProphetDirector.LaserPullUntil) {
                npc.velocity *= ProphetDirector.LaserPullDrag;
                foreach (Player plr in Main.ActivePlayers) {
                    if (plr.Distance(npc.Center) >= ProphetDirector.LaserAffectRadius) {
                        continue;
                    }
                    if (plr.Distance(focus) <= ProphetDirector.LaserPullRadius) {
                        continue;
                    }
                    plr.Entropy().immune = ProphetDirector.LaserPullImmune;
                    plr.wingTime = plr.wingTimeMax;
                    plr.velocity = (focus - plr.Center).normalize() * ProphetDirector.LaserPullSpeed;
                    plr.Center += (focus - plr.Center).normalize() * ProphetDirector.LaserPullStep;
                    //拖曳特效粒子
                    for (int i = 0; i < ProphetDirector.LaserPullParticles; i++) {
                        PRTLoader.NewParticle<PRT_RuneParticle>(CEUtils.randomPoint(plr.getRect()), Vector2.Zero, Color.LightBlue, 1)
                            .Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, 40);
                    }
                }
            }

            if (cd > ProphetDirector.LaserWingWindowLow && cd < ProphetDirector.LaserWingWindowHigh) {
                foreach (Player plr in Main.ActivePlayers) {
                    if (plr.Distance(npc.Center) < ProphetDirector.LaserAffectRadius) {
                        //每帧回满翅膀飞行时间
                        plr.wingTime = plr.wingTimeMax;
                    }
                }
            }

            if (cd == ProphetDirector.LaserFireBeat) {
                //图格检测各端一致,遇障时由服务端同步缩短后的倒计时
                if (CEUtils.CheckSolidTile(npc.Center.getRectCentered(ProphetDirector.LaserBlockedCheckSize, ProphetDirector.LaserBlockedCheckSize))) {
                    ctx.Countdown = ProphetDirector.LaserAbortCountdown;
                    MarkNetUpdate(ctx);
                }
                else {
                    Shoot<FableEye>(ctx, focus, (target.Center - focus).normalize() * ProphetDirector.LaserEyeSpeed,
                        npc.damage / ProphetDirector.EyeDamageDivisor, 4);
                }
            }
        }
    }
}
