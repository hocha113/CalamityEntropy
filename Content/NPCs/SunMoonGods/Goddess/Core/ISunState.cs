using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States;
using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core
{
    /// <summary>写入 ai[3],0~9 演出与连接段,10 起是招式,招式对应原版光之女皇的 ai[0]</summary>
    public enum SunStateIndex
    {
        /// <summary>日出登场</summary>
        Entrance = 0,
        /// <summary>选招连接段,原版 case 1</summary>
        Hub = 1,
        /// <summary>转二阶段,55%</summary>
        PhaseShift = 2,
        /// <summary>转三阶段,15%:静止、金光遮蔽、限制圈展开</summary>
        Ascend = 3,
        /// <summary>死亡演出</summary>
        Death = 4,
        /// <summary>脱战离场</summary>
        Despawn = 5,

        /// <summary>凤凰:替原版七彩矢 case 2,扇形放出后回头追击</summary>
        Phoenix = 10,
        /// <summary>猛冲:原版 case 8 / 9,无预警线,偏离水平线不超过 24°</summary>
        Dash = 11,
        /// <summary>太阳舞:原版 case 6,三波旋转光柱,大小 ×1.3</summary>
        SunDance = 12,
        /// <summary>空灵长枪一:原版 case 4,环绕玩家逐支预判</summary>
        Lance = 13,
        /// <summary>永恒彩虹:原版 case 5,19 道螺旋火带</summary>
        Rainbow = 14,
        /// <summary>空灵长枪二:原版 case 7,六排长枪墙</summary>
        LanceWall = 15,
        /// <summary>凤凰环:替原版二阶段七彩矢螺旋 case 12</summary>
        PhoenixRing = 16,
        /// <summary>追身长枪:原版二阶段 case 11,从玩家身后按速度预判</summary>
        LanceChase = 17,
        /// <summary>超速长枪:三阶段起手与每 10 手一次,18 排金雾长枪墙</summary>
        Overdrive = 18,
    }

    /// <summary>
    /// 拍点都是 Timer 的区间,不设会清零 Timer 的拍子枚举,客户端只靠过线的 Timer 就能重放
    /// 弹幕和锁向只在权威端做,运动各端都跑
    /// </summary>
    public abstract class SunStateBase : CEBossStateBase<SunStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract SunStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();
        public override int TimeoutFrames => SunDirector.AttackTimeoutFrames;

        /// <summary>本招起手时本体想待的位置,连接段飞向它</summary>
        public virtual Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.DefaultAnchor.X, SunDirector.DefaultAnchor.Y);

        /// <summary>连接段选中本招那一帧在权威端调一次,要按当前站位定侧向的招覆写它</summary>
        public virtual void OnPicked(SunStateContext ctx) {
        }

        /// <summary>上一帧的 Timer,拍点按越过判定,客户端收养计时跳帧也不漏拍</summary>
        private int lastTimer = -1;

        public override void OnEnter(SunStateContext ctx) {
            base.OnEnter(ctx);
            lastTimer = -1;
        }

        public sealed override IVaultState<SunStateContext> OnUpdate(SunStateContext ctx) {
            IVaultState<SunStateContext> next = Run(ctx);
            lastTimer = Timer;
            return next;
        }

        /// <summary>状态本体,返回非 null 就换态</summary>
        protected abstract IVaultState<SunStateContext> Run(SunStateContext ctx);

        protected override IVaultState<SunStateContext> OnTimeout(SunStateContext ctx) {
            if (!IsServer) {
                return null;
            }
            ctx.Npc.velocity *= 0.5f;
            return EndAttack(ctx);
        }

        /// <summary>本帧 Timer 刚越过 beat</summary>
        protected bool At(int beat) => lastTimer < beat && Timer >= beat;

        /// <summary>本帧越过了 [from, to) 里某个 from + k × interval 的拍,返回 k,没有返回 -1</summary>
        protected int Every(int from, int to, int interval) {
            if (interval <= 0) {
                return -1;
            }
            for (int beat = from; beat < to; beat += interval) {
                if (lastTimer < beat && Timer >= beat) {
                    return (beat - from) / interval;
                }
            }
            return -1;
        }

        protected static IVaultState<SunStateContext> EndAttack(SunStateContext ctx) => new SunHubState();

        /// <summary>服务端生成敌对弹幕,伤害传普通档基值,客户端返回 -1</summary>
        protected static int Shoot<T>(SunStateContext ctx, Vector2 pos, Vector2 vel, int normalBase, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
            where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), ctx.Owner.ProjDamage(normalBase), 0f,
                Main.myPlayer, ai0, ai1, ai2);
        }

        protected static void Hover(SunStateContext ctx, Vector2 dest, float maxSpeed, float accel = 0.1f, float slowRadius = 120f) {
            ctx.Mode = SunMoveMode.HoverTo;
            ctx.MoveTarget = dest;
            ctx.MoveSpeed = maxSpeed;
            ctx.Accel = accel;
            ctx.SlowRadius = slowRadius;
        }

        protected static void Direct(SunStateContext ctx) {
            ctx.Mode = SunMoveMode.Direct;
        }

        /// <summary>原版招内跟随:离目标点超过 40 才按 SimpleFlyMovement 追,倍率照原版各招</summary>
        protected static void Follow(SunStateContext ctx, Vector2 offset, float speedMult = 1f, float accelMult = 1f) {
            Direct(ctx);
            NPC npc = ctx.Npc;
            Vector2 dest = ctx.Target.Center + offset;
            if (npc.Distance(dest) > SunDirector.FollowGate) {
                npc.SimpleFlyMovement(npc.DirectionTo(dest).SafeNormalize(Vector2.Zero) * SunDirector.FollowSpeed * speedMult,
                    SunDirector.FollowAccel * accelMult);
            }
        }

        /// <summary>施法手臂帧:起收各 5 帧过渡帧,中间是平举帧,区间外垂手</summary>
        protected static int ArmCast(int timer, int start, int end) {
            if (timer < start || timer >= end) {
                return 0;
            }
            return timer < start + 5 || timer >= end - 5 ? 2 : 3;
        }

        /// <summary>平举施法时手掌的世界坐标,side 为 -1 左手 +1 右手</summary>
        protected static Vector2 Hand(SunStateContext ctx, int side)
            => ctx.Npc.Center + new Vector2(side * SunDirector.HandCastOffset.X, SunDirector.HandCastOffset.Y);
    }
}
