using InnoVault;
using InnoVault.StateMachines;

namespace CalamityEntropy.Core.AI
{
    /// <summary>Timer(状态帧)与 Counter(总龄)均同步,Timer++ 在子类 OnUpdate 之后</summary>
    public abstract class CEBossStateBase<TCtx> : VaultState<TCtx>, ICEBossNetTiming
        where TCtx : CEBossStateContext
    {
        public const int CueCatchUpGrace = CEBossCue.CatchUpGrace;

        public virtual int TimeoutFrames => int.MaxValue;  //超时帧数

        /// <summary>无目标时跳过 OnUpdate,过场状态覆写为 false</summary>
        public virtual bool RequiresTarget => true;

        /// <summary>覆写须先调 base</summary>
        public virtual void OnEnter(TCtx ctx) {
            Timer = 0;
            Counter = 0;
        }

        public abstract IVaultState<TCtx> OnUpdate(TCtx ctx);

        public virtual void OnExit(TCtx ctx) {
        }

        protected virtual IVaultState<TCtx> OnTimeout(TCtx ctx) => null;

        public sealed override void OnEnter(VaultStateMachine<TCtx> machine, TCtx ctx) {
            OnEnter(ctx);
        }

        public sealed override IVaultState<TCtx> OnUpdate(VaultStateMachine<TCtx> machine, TCtx ctx) {
            Counter++;
            IVaultState<TCtx> next = null;
            if (!RequiresTarget || ctx.TargetValid) {
                next = OnUpdate(ctx);
            }
            if (next == null && Counter > TimeoutFrames) {
                next = OnTimeout(ctx);
            }
            Timer++;
            return next;
        }

        public sealed override void OnExit(VaultStateMachine<TCtx> machine, TCtx ctx) {
            OnExit(ctx);
        }

        /// <summary>容差内保留本地 Timer 防跳帧</summary>
        public void AdoptNetTiming(int timer, int counter) {
            CEBossNetDiag.TimingAdopted(StateName, StateId, Timer, timer);
            Timer = CEBossNetMotion.AdoptTimer(Timer, timer);
            Counter = counter;
        }

        protected bool CuePassed(int beat) => CEBossCue.Passed(Timer, beat);

        protected static bool CuePassed(float counterValue, int beat) => CEBossCue.Passed(counterValue, beat);

        protected static bool CuePassedDescending(float countdown, int beat)
            => CEBossCue.PassedDescending(countdown, beat);

        /// <summary>仅服务端执行随机、生成与世界写入</summary>
        protected static bool IsServer => !VaultUtils.isClient;

        protected static Vector2 PredictTarget(TCtx ctx, float leadFrames)
            => ctx.Target.Center + ctx.Target.velocity * leadFrames;

        /// <summary>触发额外同步(换态已由 AiSlotNetSync 自动同步)</summary>
        protected static void MarkNetUpdate(TCtx ctx) {
            if (IsServer && ctx.Npc != null) {
                ctx.Npc.netUpdate = true;
            }
        }

        public void ResetTiming() {
            Timer = 0;
            Counter = 0;
        }
    }
}
