using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.NihilityTwin.Core
{
    /// <summary>状态序号,写入 ai[3],覆盖整备与两阶段共 15 个状态</summary>
    public enum NihilityStateIndex
    {
        Regroup = 0,
        P1Rush = 1,
        P1SpinSnipe = 2,
        P1CellLance = 3,
        P1HoverBurst = 4,
        P1WideSpin = 5,
        P1Orbit = 6,
        P1Circle = 7,
        P2DashVolley = 8,
        P2CellCannon = 9,
        P2DashSpiral = 10,
        P2Merge = 11,
        P2Split = 12,
        P2Laser = 13,
        P2EnergyBall = 14,
    }

    public abstract class NihilityStateBase : CEBossStateBase<NihilityStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract NihilityStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();

        public override int TimeoutFrames => NihilityDirector.StateTimeoutFrames;

        protected override IVaultState<NihilityStateContext> OnTimeout(NihilityStateContext ctx)
            => EndAttack(ctx);

        //仅服务端切态,客户端返回 null 等待同步
        protected static IVaultState<NihilityStateContext> EndAttack(NihilityStateContext ctx)
            => IsServer ? NihilityRotation.Regroup(ctx) : null;

        protected static IVaultState<NihilityStateContext> NextAttack(NihilityStateContext ctx)
            => IsServer ? NihilityRotation.Pick(ctx) : null;

        protected static int BulletDamage(NihilityStateContext ctx)
            => ctx.Npc.damage / NihilityDirector.ProjDamageDivisor;

        //沿本帧位移均分撒 10 组尾迹尘
        protected static void TrailBurst(NihilityStateContext ctx) {
            NPC npc = ctx.Npc;
            for (int i = 0; i < NihilityDirector.TrailSamples; i++) {
                ctx.Owner.SpawnParticle(npc.Center + npc.velocity * ((float)i / NihilityDirector.TrailSamples));
            }
        }

        //服务端生成敌对弹幕,保留调用方传入的 source(区分本体与细胞)
        protected static void Shoot<T>(IEntitySource source, Vector2 pos, Vector2 velocity,
            int damage, float knockback, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                return;
            }
            Projectile.NewProjectile(source, pos, velocity, ModContent.ProjectileType<T>(), damage, knockback, -1, ai0, ai1, ai2);
        }
    }
}
