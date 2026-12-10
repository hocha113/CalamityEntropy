using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States;
using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core
{
    /// <summary>写入 ai[3](0-9 过场与连接段,10+ 招式)</summary>
    public enum SunStateIndex
    {
        Entrance = 0, //日出登场
        Hub = 1, //选招连接段
        PhaseShift = 2, //转二阶段(55%)
        Ascend = 3, //转三阶段(20%,展开限制圈)
        Death = 4, //死亡过场
        Despawn = 5, //脱战离场

        Phoenix = 10, //凤凰扇形追击
        Dash = 11, //水平猛冲抛耀斑火球(最大倾角24°)
        SunDance = 12, //太阳舞(三波旋转光柱+火球环)
        Lance = 13, //环绕长枪+收尾16支长枪排
        Rainbow = 14, //永恒彩虹(16道螺旋火带)
        LanceWall = 15, //六排长枪墙
        PhoenixRing = 16, //环形凤凰
        LanceChase = 17, //追身预判长枪
        LanceDash = 19, //水平长枪猛冲(沿途竖直枪对)
        FlareBurst = 20, //三阶段耀斑爆发
        DawnSword = 21, //三阶段晨曦剑影
        Judgment = 22, //三阶段烈日裁决
    }

    /// <summary>以 Timer 区间判定阶段帧,弹幕与锁向仅服务端执行,运动各端同算</summary>
    public abstract class SunStateBase : CEBossStateBase<SunStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract SunStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();
        public override int TimeoutFrames => SunDirector.AttackTimeoutFrames;

        /// <summary>起手目标锚点</summary>
        public virtual Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.DefaultAnchor.X, SunDirector.DefaultAnchor.Y);

        /// <summary>连接段选中当帧仅服务端调用</summary>
        public virtual void OnPicked(SunStateContext ctx) {
        }

        private int lastTimer = -1; //上一帧Timer,按越过判定防跳帧漏触发

        public override void OnEnter(SunStateContext ctx) {
            base.OnEnter(ctx);
            lastTimer = -1;
        }

        public sealed override IVaultState<SunStateContext> OnUpdate(SunStateContext ctx) {
            IVaultState<SunStateContext> next = Run(ctx);
            lastTimer = Timer;
            return next;
        }

        /// <summary>状态帧逻辑,返回非 null 切态</summary>
        protected abstract IVaultState<SunStateContext> Run(SunStateContext ctx);

        protected override IVaultState<SunStateContext> OnTimeout(SunStateContext ctx) {
            if (!IsServer) {
                return null;
            }
            ctx.Npc.velocity *= 0.5f;
            return EndAttack(ctx);
        }

        /// <summary>本帧 Timer 越过 beat</summary>
        protected bool At(int beat) => lastTimer < beat && Timer >= beat;

        /// <summary>本帧越过 [from,to) 内 from+k*interval 时返回 k,否则 -1</summary>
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

        /// <summary>仅服务端生成敌对弹幕(传普通档基值,客户端返回 -1)</summary>
        protected static int Shoot<T>(SunStateContext ctx, Vector2 pos, Vector2 vel, int normalBase, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
            where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), SunGoddess.ProjDamage(normalBase), 0f,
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

        /// <summary>离目标超 FollowGate 时飞向目标偏移点</summary>
        protected static void Follow(SunStateContext ctx, Vector2 offset, float speedMult = 1f, float accelMult = 1f) {
            Direct(ctx);
            NPC npc = ctx.Npc;
            Vector2 dest = ctx.Target.Center + offset;
            if (npc.Distance(dest) > SunDirector.FollowGate) {
                npc.SimpleFlyMovement(npc.DirectionTo(dest).SafeNormalize(Vector2.Zero) * SunDirector.FollowSpeed * speedMult,
                    SunDirector.FollowAccel * accelMult);
            }
        }

        /// <summary>施法手臂帧(起收各5帧过渡,中段平举)</summary>
        protected static int ArmCast(int timer, int start, int end) {
            if (timer < start || timer >= end) {
                return 0;
            }
            return timer < start + 5 || timer >= end - 5 ? 2 : 3;
        }

        /// <summary>平举施法手掌世界坐标(side:-1左/+1右)</summary>
        protected static Vector2 Hand(SunStateContext ctx, int side)
            => ctx.Npc.Center + new Vector2(side * SunDirector.HandCastOffset.X, SunDirector.HandCastOffset.Y);
    }
}
