using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Cruiser.Core
{
    /// <summary>巡游者状态索引,写入 <c>npc.ai[3]</c> 同步</summary>
    public enum CruiserStateIndex
    {
        TryToClosePlayer = 0,
        StayAwayAndShootVoidStar = 1,
        AroundPlayerAndShootVoidStar = 2,
        EnergyBall = 3,
        VoidResidue = 4,
        PhaseTransing = 5,
        VoidSpike = 6,
        BiteAndDash = 7,
        Cruise = 8,
        SplittingVoidStar = 9,
        QuickDash = 10,
        AroundSpawnVoidBomb = 11,
        VoidLaser = 12,
    }

    /// <summary>巡游者状态基类,按 ChangeCounter 区间推进</summary>
    public abstract class CruiserStateBase : CEBossStateBase<CruiserStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract CruiserStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();

        public override int TimeoutFrames => CruiserDirector.StateTimeoutFrames;

        protected override IVaultState<CruiserStateContext> OnTimeout(CruiserStateContext ctx)
            => NextAttack(ctx);

        /// <summary>仅服务端选招,客户端返回 null 等同步</summary>
        protected IVaultState<CruiserStateContext> NextAttack(CruiserStateContext ctx)
            => IsServer ? CruiserRotation.Pick(ctx, StateIndex) : null;

        /// <summary>仅服务端生成敌对弹幕(owner 传 -1)</summary>
        protected static void Shoot(CruiserStateContext ctx, int type, Vector2 pos, Vector2 velocity,
            float damageMult = 1f, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) {
            if (!IsServer) {
                return;
            }
            NPC npc = ctx.Npc;
            Projectile.NewProjectile(npc.GetSource_FromAI(), pos, velocity, type,
                (int)(CruiserDirector.ScaledProjBase(npc.damage) / CruiserDirector.ProjDamageDivisor * damageMult),
                CruiserDirector.ProjKnockback, -1, ai0, ai1, ai2);
        }
    }
}
