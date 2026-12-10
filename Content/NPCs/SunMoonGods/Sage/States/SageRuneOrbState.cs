using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>预判符文弹(一阶段3圈各6个、二阶段4圈各9个,绕身100帧后预判射出)</summary>
    [VaultState((int)SageStateIndex.RuneOrb, typeof(SageStateContext))]
    public class SageRuneOrbState : SageKitState
    {
        private const int RuneOrbitFrames = 100; //帧,绕身时长
        private static readonly int[] RingBeats = { ProphetDirector.OrbRingBeatA, ProphetDirector.OrbRingBeatB, ProphetDirector.OrbRingBeatC, SageDirector.OrbRingBeatD };

        public override SageStateIndex StateIndex => SageStateIndex.RuneOrb;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneOrb);
        private static int Rings(int phase) => phase > 1 ? SageDirector.OrbRingsP2 : SageDirector.OrbRingsP1;
        protected override int TailFrom(SageStateContext ctx) => RingBeats[Rings(ctx.Phase) - 1] - RuneOrbitFrames;

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int phase = ctx.Phase;

            if (OnCd(ProphetDirector.OrbBlinkBeat)) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2() * ProphetDirector.OrbBlinkRadius);
            }
            int rings = Rings(phase);
            for (int i = 0; i < rings; i++) {
                if (OnCd(RingBeats[i])) {
                    SpawnRing(ctx);
                }
            }

            ctx.Face = SageFaceMode.Velocity;
            ctx.WingSpread = 0.6f;
            npc.velocity += (target.Center - npc.Center).normalize() * ProphetDirector.OrbThrust;
            npc.velocity *= ProphetDirector.OrbDrag;
        }

        /// <summary>生成一圈火花与静止符文(仅服务端随机变体)</summary>
        private static void SpawnRing(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            CrystalCue(npc);
            ctx.CrestPulse = 0.8f;
            float step = ctx.Phase == 1 ? ProphetDirector.OrbAngleStepP1 : ProphetDirector.OrbAngleStepP2;
            for (float i = 0; i < 360; i += step) {
                float rot = MathHelper.ToRadians(i);
                Vector2 anchor = npc.Center + rot.ToRotationVector2() * ProphetDirector.OrbRingRadius;
                if (!Main.dedServ) {
                    PRTLoader.NewParticle<PRT_SparkleCal>(anchor, Vector2.Zero, SageVfx.RuneCore, ProphetDirector.OrbSparkleScale * 1.2f)
                        .Configure(SageVfx.RuneBlue, 12, 0, 4.5f);
                    PRTLoader.NewParticle<PRT_SparkleCal>(anchor, Vector2.Zero, SageVfx.RuneLight, ProphetDirector.OrbSparkleScale)
                        .Configure(SageVfx.RuneBlue, 10, 0, 3f);
                }
                if (IsServer) {
                    Fire<SageRune>(ctx, anchor, Vector2.Zero, npc.whoAmI, rot, Main.rand.Next(ProphetDirector.OrbRuneVariantMin, ProphetDirector.OrbRuneVariantMax));
                }
            }
        }
    }
}
