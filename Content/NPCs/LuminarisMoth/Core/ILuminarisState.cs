using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.Core
{
    /// <summary>状态序号,写入 ai[3]</summary>
    public enum LuminarisStateIndex
    {
        RoundShooting = 0,
        AstralSpike = 1,
        AboveMovingShooting = 2,
        Waiting1Sec = 3,
        Subduction = 4,
        StayAboveAndShooting = 5,
        Dashing = 6,
        Shoot360 = 7,
        RoundAndDash = 8,
        SmashDown = 9,
        ShootTriangle = 10,
    }

    public abstract class LuminarisStateBase : CEBossStateBase<LuminarisStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract LuminarisStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();

        public override int TimeoutFrames => LuminarisDirector.StateTimeoutFrames;

        protected override IVaultState<LuminarisStateContext> OnTimeout(LuminarisStateContext ctx)
            => NextAttack(ctx);

        //递减 Countdown,归零前切下一招;客户端返回 null 等待同步
        protected IVaultState<LuminarisStateContext> Tick(LuminarisStateContext ctx, int countdown) {
            ctx.Countdown--;
            return countdown < 0 ? NextAttack(ctx) : null;
        }

        //仅服务端选招
        protected IVaultState<LuminarisStateContext> NextAttack(LuminarisStateContext ctx)
            => IsServer ? LuminarisRotation.Pick(ctx, StateIndex) : null;

        //倒计时跌破触发帧超过宽限视作已跳过
        protected static bool CountdownCuePassed(int countdown, int beat)
            => countdown < beat - CueCatchUpGrace;

        protected static void Shoot<T>(LuminarisStateContext ctx, Vector2 pos, Vector2 velocity,
            float damageMult = 1f, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                return;
            }
            NPC npc = ctx.Npc;
            int baseDamage = (int)(npc.damage / LuminarisDirector.ProjDamageDivisor);
            Projectile.NewProjectile(npc.GetSource_FromAI(), pos, velocity, ModContent.ProjectileType<T>(),
                (int)(baseDamage * damageMult), LuminarisDirector.ProjKnockback, -1, ai0, ai1, ai2);
        }
    }
}
