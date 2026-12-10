using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Acropolis.Core
{
    /// <summary>状态序号,写入 ai[3]</summary>
    public enum AcropolisStateIndex
    {
        Walk = 0,
        CannonBarrage = 1,
        JumpShoot = 2,
        Leap = 3,
    }

    public abstract class AcropolisStateBase : CEBossStateBase<AcropolisStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract AcropolisStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();

        public override int TimeoutFrames => AcropolisDirector.StateTimeoutFrames;

        protected override IVaultState<AcropolisStateContext> OnTimeout(AcropolisStateContext ctx)
            => BackToWalk(ctx);

        protected static IVaultState<AcropolisStateContext> BackToWalk(AcropolisStateContext ctx)
            => IsServer ? VaultStateRegistry<AcropolisStateContext>.Create((int)AcropolisStateIndex.Walk) : null;

        protected static IVaultState<AcropolisStateContext> Create(AcropolisStateIndex state)
            => VaultStateRegistry<AcropolisStateContext>.Create((int)state);

        //服务端生成敌对弹幕
        protected static void Shoot<T>(AcropolisStateContext ctx, Vector2 pos, Vector2 velocity,
            float damageMult = 1f, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile
            => ctx.Owner.Shoot<T>(pos, velocity, damageMult, ai0, ai1, ai2);
    }
}
