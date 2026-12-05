using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>
    /// 先知 6 号符文光球:闪到玩家周围,在身周布一圈绕身旋转的符文,符文转 100 帧后锁向射出;二阶段连布三圈,每圈九个
    /// 符文绕着本体转,最后一圈射出之前本招不收,免得下一招的瞬移把还没射出的符文一起带走
    /// </summary>
    [VaultState((int)SageStateIndex.RuneOrb, typeof(SageStateContext))]
    public class SageRuneOrbState : SageKitState
    {
        /// <summary>符文绕身 100 帧后射出,与 ProphetRune 的计数一致</summary>
        private const int RuneOrbitFrames = 100;

        public override SageStateIndex StateIndex => SageStateIndex.RuneOrb;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneOrb);
        protected override int TailFrom(SageStateContext ctx)
            => (ctx.Phase > 1 ? ProphetDirector.OrbRingBeatC : ProphetDirector.OrbRingBeatA) - RuneOrbitFrames;

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int phase = ctx.Phase;

            if (OnCd(ProphetDirector.OrbBlinkBeat)) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2() * ProphetDirector.OrbBlinkRadius);
            }
            if (OnCd(ProphetDirector.OrbRingBeatA)) {
                SpawnRing(ctx);
            }
            if (phase > 1 && (OnCd(ProphetDirector.OrbRingBeatB) || OnCd(ProphetDirector.OrbRingBeatC))) {
                SpawnRing(ctx);
            }

            ctx.Face = SageFaceMode.Velocity;
            ctx.WingSpread = 0.6f;
            npc.velocity += (target.Center - npc.Center).normalize() * ProphetDirector.OrbThrust;
            npc.velocity *= ProphetDirector.OrbDrag;
        }

        /// <summary>一圈锚点:每个锚点两枚星芒加一枚静止符文,符文的贴图变体是掷骰,只在权威端</summary>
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
