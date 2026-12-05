using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>先知 9 号符文飞匕:闪到玩家周围中距离,保持进招惯性,每 5 帧向四周撒一把飞剑,飞剑散开 80 帧后转向玩家突刺</summary>
    [VaultState((int)SageStateIndex.RuneDagger, typeof(SageStateContext))]
    public class SageRuneDaggerState : SageKitState
    {
        public override SageStateIndex StateIndex => SageStateIndex.RuneDagger;
        protected override int Duration => ProphetDirector.DurationFor(ProphetStateIndex.RuneDagger);
        /// <summary>最后一把在倒计时 65</summary>
        protected override int TailFrom(SageStateContext ctx) => FirstAbove(ProphetDirector.DaggerActiveAbove, ProphetDirector.DaggerPeriod, 0);

        protected override void Attack(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            FaceTo(ctx, (target.Center - npc.Center).ToRotation());

            if (OnCd(ProphetDirector.DaggerBlinkBeat)) {
                Teleport(ctx, target.Center + CEUtils.randomRot().ToRotationVector2()
                    * Main.rand.NextFloat(ProphetDirector.DaggerBlinkRadiusMin, ProphetDirector.DaggerBlinkRadiusMax));
            }
            if (Cd > ProphetDirector.DaggerActiveAbove) {
                ctx.CastGlow = 0.7f;
                ctx.WingSpread = 0.8f;
                if (Cd % ProphetDirector.DaggerPeriod == 0 && IsServer) {
                    Fire<SageRuneSword>(ctx, npc.Center, CEUtils.randomPointInCircle(ProphetDirector.DaggerScatter));
                }
            }
        }
    }
}
