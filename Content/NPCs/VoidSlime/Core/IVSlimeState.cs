using CalamityEntropy.Content.NPCs.VoidSlime.States;
using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>写入ai[3]:0~9过场与衔接,10起一阶段,20起二阶段,30起三阶段</summary>
    public enum VSlimeStateIndex
    {
        Entrance = 0, //流星坠落登场
        Hub = 1, //45帧衔接绕飞
        MaelstromShift = 2, //50%血转史莱姆归墟,星座全碎变奇点
        CollapseShift = 3, //40%血坍缩生成死兆星
        Finale = 4, //死兆星归零尾杀
        Despawn = 5, //脱战离场

        GravityJump = 10, //重力大跳(一阶段4跳18发,二阶段5跳20发)
        StarRain = 11, //辉星坠落(二阶段附时空裂隙)
        StarArrows = 14, //星辰利箭(5道旋转线连射)
        CometThrow = 15, //彗星史莱姆(环身10只逐只扔出)
        SpacetimeRift = 16, //空间裂隙(侧边彗星凝胶+定时裂隙)

        StarBurst = 21, //辉星爆发(10秒全向辉星)
        GelDash = 22, //凝胶冲刺(裂隙井字网+小黑洞绕转冲撞)

        UltimateHole = 30, //终极黑洞
        HoleCollision = 31, //黑洞对撞
        RainbowLaser2 = 32, //彩虹激光2.0(一/二阶段)
        FinalFlash = 33, //最终闪光(6道旋转黑洞射线)
        DoomsdayDread = 34, //末日恐惧(暗离子球+随机黑日激光)
    }

    /// <summary>阶段帧按Timer区间判定,弹幕/锁向/随机仅服务端执行,运动各端同算</summary>
    public abstract class VSlimeStateBase : CEBossStateBase<VSlimeStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract VSlimeStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();
        public override int TimeoutFrames => VSlimeDirector.AttackTimeoutFrames;

        /// <summary>起手锚点,衔接段绕飞至此(已限入限制圈)</summary>
        public virtual Vector2 AnchorFor(VSlimeStateContext ctx) => SideAnchor(ctx);

        private int lastTimer = -1; //上帧Timer,越界触发防跳帧漏判

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            lastTimer = -1;
        }

        public sealed override IVaultState<VSlimeStateContext> OnUpdate(VSlimeStateContext ctx) {
            IVaultState<VSlimeStateContext> next = Run(ctx);
            lastTimer = Timer;
            return next;
        }

        protected abstract IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx);

        protected override IVaultState<VSlimeStateContext> OnTimeout(VSlimeStateContext ctx) {
            if (!IsServer) {
                return null;
            }
            ctx.Npc.velocity *= 0.5f;
            return EndAttack(ctx);
        }

        /// <summary>Timer本帧越过beat时返回true</summary>
        protected bool At(int beat) => lastTimer < beat && Timer >= beat;

        /// <summary>Timer越过from起每interval帧的节点时返回序号,否则-1</summary>
        protected int Every(int from, int interval, int count) {
            for (int k = 0; k < count; k++) {
                if (At(from + k * interval)) {
                    return k;
                }
            }
            return -1;
        }

        /// <summary>收招回衔接段,由服务端选下一招</summary>
        protected static IVaultState<VSlimeStateContext> EndAttack(VSlimeStateContext ctx) => IsServer ? new VSlimeHubState() : null;

        /// <summary>仅服务端生成敌对弹幕(传基础伤害),客户端返回-1</summary>
        protected static int Shoot<T>(VSlimeStateContext ctx, Vector2 pos, Vector2 vel, int baseDamage, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
            where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), VoidSlime.ProjDamage(baseDamage), 0f,
                Main.myPlayer, ai0, ai1, ai2);
        }

        /// <summary>第sequence次随机源,种子同步保证各端一致</summary>
        protected static UnifiedRandom Rng(VSlimeStateContext ctx, int sequence)
            => CEBossHost.SeededRandom(ctx.Npc, 0, ctx.RollSeed + sequence * 7919);

        protected static void Hover(VSlimeStateContext ctx, Vector2 dest, float maxSpeed, float accel = 0.1f, float slowRadius = 120f) {
            ctx.Mode = VSlimeMoveMode.HoverTo;
            ctx.MoveTarget = dest;
            ctx.MoveSpeed = maxSpeed;
            ctx.Accel = accel;
            ctx.SlowRadius = slowRadius;
        }

        protected static void Orbit(VSlimeStateContext ctx, Vector2 dest, float maxSpeed) {
            ctx.Mode = VSlimeMoveMode.Orbit;
            ctx.MoveTarget = dest;
            ctx.MoveSpeed = maxSpeed;
        }

        protected static void Direct(VSlimeStateContext ctx) {
            ctx.Mode = VSlimeMoveMode.Direct;
        }

        /// <summary>玩家侧方30格锚点(随SideDir翻转)</summary>
        protected static Vector2 SideAnchor(VSlimeStateContext ctx)
            => VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + new Vector2(ctx.SideDir * VSlimeDirector.OrbitRadius, -80f));

        protected static Vector2 OverheadAnchor(VSlimeStateContext ctx, float height)
            => VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + new Vector2(0f, -height), 120f);

        /// <summary>入态时仅服务端重置随机种子并同步</summary>
        protected static void Reseed(VSlimeStateContext ctx) {
            if (IsServer) {
                ctx.RollSeed = Main.rand.Next(1, 1 << 24);
                MarkNetUpdate(ctx);
            }
        }
    }
}
