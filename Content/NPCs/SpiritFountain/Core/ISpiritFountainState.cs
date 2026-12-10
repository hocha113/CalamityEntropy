using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.Core
{
    /// <summary>状态序号,写入 ai[3]</summary>
    public enum SpiritFountainStateIndex
    {
        SpawnAnimation = 0,
        Moving = 1,
        Boomerang = 2,
        Lasers = 3,
        RingFountains = 4,
        PhaseTranse1 = 5,
        SpiritSlicing = 6,
    }

    public abstract class SpiritFountainStateBase : CEBossStateBase<SpiritFountainStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract SpiritFountainStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();

        public override bool RequiresTarget => false;
        public override int TimeoutFrames => SpiritFountainDirector.StateTimeoutFrames;

        /// <summary>状态体本帧看到的计时值(基类 Timer++ 之前)</summary>
        public int BodyTimer { get; private set; }

        public override void OnEnter(SpiritFountainStateContext ctx) {
            base.OnEnter(ctx);
            BodyTimer = 0;
        }

        public sealed override IVaultState<SpiritFountainStateContext> OnUpdate(SpiritFountainStateContext ctx) {
            IVaultState<SpiritFountainStateContext> next = RunBody(ctx);
            BodyTimer = Timer;
            return next;
        }

        protected abstract IVaultState<SpiritFountainStateContext> RunBody(SpiritFountainStateContext ctx);

        protected override IVaultState<SpiritFountainStateContext> OnTimeout(SpiritFountainStateContext ctx)
            => Advance(ctx, StateIndex);

        public void AdoptDeferredEntry() {
            Timer++;
        }

        //仅服务端切态,客户端等 ai[3] 同步
        protected static IVaultState<SpiritFountainStateContext> Advance(SpiritFountainStateContext ctx, SpiritFountainStateIndex from)
            => IsServer ? SpiritFountainRotation.Pick(ctx, from) : null;

        protected static void Shoot<T>(SpiritFountainStateContext ctx, Vector2 pos, Vector2 velocity,
            float damageMult = 1f, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            ctx.Owner?.Shoot(ModContent.ProjectileType<T>(), pos, velocity, damageMult, ai0, ai1, ai2);
        }

        protected static bool IsLocal => !Main.dedServ;
    }
}
