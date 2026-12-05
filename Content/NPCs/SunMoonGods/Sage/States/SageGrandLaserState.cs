using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>
    /// 先知 8 号大激光:清掉场上的晶体,离玩家太远就闪到玩家身边,把范围内的玩家拖到炮口前,第 80 帧放出预言之眼激光
    /// 炮口四周有实心物块就作废,30 帧后收招;拖人各端都写,只有玩家自己那端算数;激光伤害取接触的 100%
    /// 先知原招会先瞬移到禁忌档案馆,那个坐标只属于先知,这里不照搬
    /// 激光本身就是整招,收尾空档不缩
    /// </summary>
    [VaultState((int)SageStateIndex.GrandLaser, typeof(SageStateContext))]
    public class SageGrandLaserState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.GrandLaser;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.GrandLaser);
        protected override int TailFrom(SageStateContext ctx) => 0;

        /// <summary>作废那一帧的 Timer,只权威端用,-1 为没作废</summary>
        private int abortedAt = -1;

        public override void OnEnter(SageStateContext ctx) {
            base.OnEnter(ctx);
            abortedAt = -1;
        }

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int cd = Cd;

            npc.velocity *= ProphetDirector.LaserDrag;
            FaceTo(ctx, (target.Center - npc.Center).ToRotation());
            ctx.CastGlow = cd > ProphetDirector.LaserFireBeat ? SageDirector.Progress(Timer, 0, Duration - ProphetDirector.LaserFireBeat) : 0.5f;
            ctx.WingSpread = cd > ProphetDirector.LaserFireBeat ? 1f : -0.3f;

            if (OnCd(ProphetDirector.LaserSetupBeat)) {
                int crystal = ModContent.ProjectileType<SageRuneCrystal>();
                foreach (Projectile p in Main.ActiveProjectiles) {
                    if (p.type == crystal) {
                        p.Kill();
                    }
                }
                npc.velocity = Vector2.Zero;
                if (CEUtils.getDistance(npc.Center, target.Center) > ProphetDirector.LaserFallbackDistance) {
                    Teleport(ctx, target.Center - target.velocity.SafeNormalize(-Vector2.UnitY) * ProphetDirector.LaserFallbackRadius);
                }
            }

            Vector2 focus = npc.Center + new Vector2(0f, ProphetDirector.LaserFocusOffsetY);
            if (cd > ProphetDirector.LaserPullUntil) {
                npc.velocity *= ProphetDirector.LaserPullDrag;
                foreach (Player plr in Main.ActivePlayers) {
                    if (plr.Distance(npc.Center) >= ProphetDirector.LaserAffectRadius || plr.Distance(focus) <= ProphetDirector.LaserPullRadius) {
                        continue;
                    }
                    plr.Entropy().immune = ProphetDirector.LaserPullImmune;
                    plr.wingTime = plr.wingTimeMax;
                    plr.velocity = (focus - plr.Center).normalize() * ProphetDirector.LaserPullSpeed;
                    plr.Center += (focus - plr.Center).normalize() * ProphetDirector.LaserPullStep;
                    if (!Main.dedServ) {
                        for (int i = 0; i < ProphetDirector.LaserPullParticles; i++) {
                            PRTLoader.NewParticle<PRT_RuneParticle>(CEUtils.randomPoint(plr.getRect()), Vector2.Zero, SageVfx.RuneLight, 1)
                                .Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, 40);
                        }
                    }
                }
            }
            if (cd > ProphetDirector.LaserWingWindowLow && cd < ProphetDirector.LaserWingWindowHigh) {
                foreach (Player plr in Main.ActivePlayers) {
                    if (plr.Distance(npc.Center) < ProphetDirector.LaserAffectRadius) {
                        plr.wingTime = plr.wingTimeMax;
                    }
                }
            }

            if (OnCd(ProphetDirector.LaserFireBeat) && IsServer) {
                if (CEUtils.CheckSolidTile(npc.Center.getRectCentered(ProphetDirector.LaserBlockedCheckSize, ProphetDirector.LaserBlockedCheckSize))) {
                    abortedAt = Timer;
                }
                else {
                    Shoot<SageFableEye>(ctx, focus, (target.Center - focus).normalize() * ProphetDirector.LaserEyeSpeed, SageDirector.DmgLaser);
                }
            }
        }

        /// <summary>作废后照先知把倒计时压到 30:再等 30 帧收招</summary>
        protected override bool EndEarly => abortedAt >= 0 && Timer >= abortedAt + ProphetDirector.LaserAbortCountdown;
    }
}
