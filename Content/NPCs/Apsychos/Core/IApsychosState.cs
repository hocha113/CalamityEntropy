using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Apsychos.Core
{
    /// <summary>状态序号,写入 ai[3]</summary>
    public enum ApsychosStateIndex
    {
        MoveToTarget = 0,
        Dash = 1,
        FireballShooting = 2,
        FlameThrow = 3,
        FireballBig = 4,
        PhaseTrans = 5,
        TailDash = 6,
        Laser = 7,
    }

    public abstract class ApsychosStateBase : CEBossStateBase<ApsychosStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract ApsychosStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();

        public override int TimeoutFrames => ApsychosDirector.StateTimeoutFrames;

        protected override IVaultState<ApsychosStateContext> OnTimeout(ApsychosStateContext ctx)
            => NextAttack(ctx);

        //仅服务端切招,客户端返回 null 等待同步
        protected static IVaultState<ApsychosStateContext> NextAttack(ApsychosStateContext ctx)
            => IsServer ? ApsychosRotation.Pick(ctx) : null;

        //一阶段 damage/6.5,二阶段 damage/5.4,仅服务端生成
        protected static void Shoot<T>(ApsychosStateContext ctx, Vector2 pos, Vector2 velocity,
            float damageMult = 1f, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                return;
            }
            NPC npc = ctx.Npc;
            float divisor = ctx.Phase == 1 ? ApsychosDirector.ProjDamageDivisorPhase1 : ApsychosDirector.ProjDamageDivisorPhase2;
            int baseDamage = (int)(npc.damage / divisor);
            Projectile.NewProjectile(npc.GetSource_FromAI(), pos, velocity, ModContent.ProjectileType<T>(),
                (int)(baseDamage * damageMult), ApsychosDirector.ProjKnockback, -1, ai0, ai1, ai2);
        }
    }
}
