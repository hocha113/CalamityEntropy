using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using CalamityEntropy.Content.Projectiles.LuminarisShoots;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.States
{
    /// <summary>四轮高空砸落:每轮 100 帧先抬升预判再砸落并左右撒弹,仅砸落开大尾迹且具接触伤</summary>
    [VaultState((int)LuminarisStateIndex.SmashDown, typeof(LuminarisStateContext))]
    public class LuminarisSmashDownState : LuminarisStateBase
    {
        public override LuminarisStateIndex StateIndex => LuminarisStateIndex.SmashDown;

        private int launchCuedCycle;

        public override void OnEnter(LuminarisStateContext ctx) {
            base.OnEnter(ctx);
            launchCuedCycle = int.MinValue;
        }

        public override IVaultState<LuminarisStateContext> OnUpdate(LuminarisStateContext ctx) {
            NPC npc = ctx.Npc;
            Player player = ctx.Target;
            float enrange = ctx.Enrange;
            int c = ctx.Countdown;
            int ac = c % LuminarisDirector.SmashDownCycleFrames + 1;
            int cycle = c / LuminarisDirector.SmashDownCycleFrames;

            if (ac == LuminarisDirector.SmashDownCycleFrames) {
                ctx.Vec1 = npc.Center;
                if (IsServer) {
                    ctx.Vec2 = player.Center + player.velocity * LuminarisDirector.SmashDownLeadFrames
                        + new Vector2(0, LuminarisDirector.SmashDownRiseHeight + Main.rand.NextFloat(-LuminarisDirector.SmashDownRiseJitter, LuminarisDirector.SmashDownRiseJitter));
                    MarkNetUpdate(ctx);
                }
            }
            if (ac >= LuminarisDirector.SmashDownRiseEndFrame) {
                npc.velocity *= 0;
                npc.rotation = 0;
                npc.Center = Vector2.Lerp(ctx.Vec1, ctx.Vec2,
                    CEUtils.GetRepeatedCosFromZeroToOne(Utils.Remap(ac, LuminarisDirector.SmashDownCycleFrames, LuminarisDirector.SmashDownRiseEndFrame, 0, 1), 1));
            }
            else {
                npc.velocity.Y += LuminarisDirector.SmashDownGravity;
                if (launchCuedCycle != cycle && ac <= LuminarisDirector.SmashDownLaunchFrame) {
                    launchCuedCycle = cycle;
                    if (!CountdownCuePassed(ac, LuminarisDirector.SmashDownLaunchFrame)) {
                        if (!Main.dedServ) {
                            CalamityEntropy.FlashEffectStrength = LuminarisDirector.SmashDownLaunchFlash;
                        }
                        CEUtils.PlaySound("flamethrower end", 1, npc.Center);
                        ctx.Trail.Clear();
                        ctx.Trail.Add(npc.Center);
                    }
                }
                if (ac < LuminarisDirector.SmashDownShootStartFrame) {
                    if (ac % (int)(LuminarisDirector.SmashDownShootIntervalBase / enrange) == 0) {
                        Shoot<LuminarisAstralShoot>(ctx, npc.Center, new Vector2(LuminarisDirector.SmashDownShotSpeedX, 0) * enrange,
                            1, (-Vector2.UnitY).ToRotation(), enrange * LuminarisDirector.SmashDownShotGravity, LuminarisDirector.SmashDownShotGravityDelayBase / enrange);
                        Shoot<LuminarisAstralShoot>(ctx, npc.Center, new Vector2(-LuminarisDirector.SmashDownShotSpeedX, 0) * enrange,
                            1, (-Vector2.UnitY).ToRotation(), enrange * LuminarisDirector.SmashDownShotGravity, LuminarisDirector.SmashDownShotGravityDelayBase / enrange);
                    }
                }
                if (ac > LuminarisDirector.SmashDownTrailFrame) {
                    ctx.MegaTrail = LuminarisDirector.SmashDownTrailStrength;
                }
            }

            return Tick(ctx, c);
        }
    }
}
