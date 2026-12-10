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
    /// <summary>大激光(清晶体、超距闪近、拖人后第80帧放预言之眼激光,遇实心块30帧后中止,激光存在期减伤70%)</summary>
    [VaultState((int)SageStateIndex.GrandLaser, typeof(SageStateContext))]
    public class SageGrandLaserState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.GrandLaser;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.GrandLaser);
        protected override int TailFrom(SageStateContext ctx) => 0;

        private int abortedAt = -1; //仅服务端记录中止帧,-1未中止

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

        protected override bool EndEarly => abortedAt >= 0 && Timer >= abortedAt + ProphetDirector.LaserAbortCountdown; //中止后30帧收招
    }
}
