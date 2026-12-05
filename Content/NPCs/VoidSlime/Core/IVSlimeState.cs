using CalamityEntropy.Content.NPCs.VoidSlime.States;
using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>写入 ai[3],0~9 演出与连接段,10 起一阶段招,20 起二阶段新招,30 起三阶段招</summary>
    public enum VSlimeStateIndex
    {
        /// <summary>流星坠落登场</summary>
        Entrance = 0,
        /// <summary>招与招之间的 45 帧,绕玩家画弧游动</summary>
        Hub = 1,
        /// <summary>50% 血化作史莱姆归墟,星座全碎后变奇点史莱姆</summary>
        MaelstromShift = 2,
        /// <summary>40% 血坍缩成黑洞,生成死兆星</summary>
        CollapseShift = 3,
        /// <summary>死兆星血量归零后的尾杀,星系散尽才真死</summary>
        Finale = 4,
        /// <summary>脱战离场</summary>
        Despawn = 5,

        /// <summary>重力大跳,一阶段 4 跳,二阶段 5 跳并加追踪蓝辉星</summary>
        GravityJump = 10,
        /// <summary>辉星坠落,传送门悬顶成排放辉星</summary>
        StarRain = 11,
        /// <summary>彩虹激光,8 道射线旋转扫场</summary>
        RainbowLaser = 12,
        /// <summary>星辰射线,一排十字光点预判后射出彩虹射线</summary>
        StarRays = 13,
        /// <summary>星辰利箭,传送连射星云箭矢</summary>
        StarArrows = 14,
        /// <summary>彗星史莱姆,环身十只彗星逐只扔出</summary>
        CometThrow = 15,

        /// <summary>三体运动,化成恒星与两颗伴星互绕逼近</summary>
        ThreeBody = 20,
        /// <summary>辉星爆发,传送门静止向四周放辉星 10 秒</summary>
        StarBurst = 21,

        /// <summary>终极黑洞</summary>
        UltimateHole = 30,
        /// <summary>黑洞对撞</summary>
        HoleCollision = 31,
        /// <summary>彩虹激光 2.0</summary>
        RainbowLaser2 = 32,
        /// <summary>最终闪光</summary>
        FinalFlash = 33,
    }

    /// <summary>
    /// 拍点都是 Timer 的区间,客户端只靠过线的 Timer 就能重放
    /// 弹幕、锁向和骰点只在权威端做,运动各端都跑
    /// </summary>
    public abstract class VSlimeStateBase : CEBossStateBase<VSlimeStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract VSlimeStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();
        public override int TimeoutFrames => VSlimeDirector.AttackTimeoutFrames;

        /// <summary>本招起手时本体想待的位置,连接段画弧游过去,返回前已收进限制圈</summary>
        public virtual Vector2 AnchorFor(VSlimeStateContext ctx) => SideAnchor(ctx);

        /// <summary>上一帧的 Timer,拍点按越过判定,客户端收养计时跳帧也不漏拍</summary>
        private int lastTimer = -1;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            lastTimer = -1;
        }

        public sealed override IVaultState<VSlimeStateContext> OnUpdate(VSlimeStateContext ctx) {
            IVaultState<VSlimeStateContext> next = Run(ctx);
            lastTimer = Timer;
            return next;
        }

        /// <summary>状态本体,返回非 null 就换态</summary>
        protected abstract IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx);

        protected override IVaultState<VSlimeStateContext> OnTimeout(VSlimeStateContext ctx) {
            if (!IsServer) {
                return null;
            }
            ctx.Npc.velocity *= 0.5f;
            return EndAttack(ctx);
        }

        /// <summary>本帧 Timer 刚越过 beat</summary>
        protected bool At(int beat) => lastTimer < beat && Timer >= beat;

        /// <summary>本帧 Timer 越过了 from 之后每 interval 帧的一拍,返回拍序号,没越过返回 -1</summary>
        protected int Every(int from, int interval, int count) {
            for (int k = 0; k < count; k++) {
                if (At(from + k * interval)) {
                    return k;
                }
            }
            return -1;
        }

        /// <summary>收招回到连接段,连接段在权威端选下一招</summary>
        protected static IVaultState<VSlimeStateContext> EndAttack(VSlimeStateContext ctx) => IsServer ? new VSlimeHubState() : null;

        /// <summary>服务端生成敌对弹幕,伤害传基础伤害,客户端返回 -1</summary>
        protected static int Shoot<T>(VSlimeStateContext ctx, Vector2 pos, Vector2 vel, int baseDamage, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
            where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), VoidSlime.ProjDamage(baseDamage), 0f,
                Main.myPlayer, ai0, ai1, ai2);
        }

        /// <summary>本招第 sequence 次骰点用的随机源,种子过线,各端算出同一组数</summary>
        protected static UnifiedRandom Rng(VSlimeStateContext ctx, int sequence)
            => CEBossHost.SeededRandom(ctx.Npc, 0, ctx.RollSeed + sequence * 7919);

        protected static void Hover(VSlimeStateContext ctx, Vector2 dest, float maxSpeed, float accel = 0.1f, float slowRadius = 120f) {
            ctx.Mode = VSlimeMoveMode.HoverTo;
            ctx.MoveTarget = dest;
            ctx.MoveSpeed = maxSpeed;
            ctx.Accel = accel;
            ctx.SlowRadius = slowRadius;
        }

        /// <summary>绕玩家画弧游向 dest:角度与半径都朝 dest 逼近,速度带惯性</summary>
        protected static void Orbit(VSlimeStateContext ctx, Vector2 dest, float maxSpeed) {
            ctx.Mode = VSlimeMoveMode.Orbit;
            ctx.MoveTarget = dest;
            ctx.MoveSpeed = maxSpeed;
        }

        protected static void Direct(VSlimeStateContext ctx) {
            ctx.Mode = VSlimeMoveMode.Direct;
        }

        /// <summary>玩家旁边 30 格,侧向跟 SideDir</summary>
        protected static Vector2 SideAnchor(VSlimeStateContext ctx)
            => VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + new Vector2(ctx.SideDir * VSlimeDirector.OrbitRadius, -80f));

        /// <summary>玩家头顶 height 像素</summary>
        protected static Vector2 OverheadAnchor(VSlimeStateContext ctx, float height)
            => VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + new Vector2(0f, -height), 120f);

        /// <summary>入态时权威端换一个骰点种子并过线</summary>
        protected static void Reseed(VSlimeStateContext ctx) {
            if (IsServer) {
                ctx.RollSeed = Main.rand.Next(1, 1 << 24);
                MarkNetUpdate(ctx);
            }
        }
    }
}
