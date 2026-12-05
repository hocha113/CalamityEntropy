using CalamityEntropy.Content.NPCs.SandseaDragon.States;
using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.Core
{
    /// <summary>写入 ai[3],0~9 演出与连接段,10 起是招式</summary>
    public enum SandseaStateIndex
    {
        /// <summary>破沙登场</summary>
        Entrance = 0,
        /// <summary>选招连接段:一阶段沙中巡航,二阶段起空中游弋</summary>
        Hub = 1,
        /// <summary>60% 血转二阶段</summary>
        PhaseShift = 2,
        /// <summary>25% 血转三阶段,放出龙卷风</summary>
        FinaleShift = 3,
        /// <summary>死亡演出</summary>
        Death = 4,
        /// <summary>脱战下潜</summary>
        Despawn = 5,

        /// <summary>一阶段 1:沙下疾游到玩家前方远处,连跳两次大弧,入沙时散射毒牙</summary>
        SandLeap = 10,
        /// <summary>一阶段 2:露头放五对合拢的禁戒旋风</summary>
        TwisterPincer = 11,
        /// <summary>一阶段 3:绕玩家盘旋,三波两排带缺口的沙鲨墙</summary>
        SharkWall = 12,
        /// <summary>一、二阶段 4:雷暴,二阶段追加两道追踪的金色大闪电</summary>
        Thunderstorm = 13,
        /// <summary>二阶段 1:战吼后三次 60 格长冲刺</summary>
        TripleDash = 14,
        /// <summary>二阶段 2:紫色轮廓盘旋,能量球连发沙漠幽魂诅咒后胀爆,本体眼冒金星</summary>
        SpiritCurse = 15,
        /// <summary>二阶段 3:蓝色轮廓蓄力,放出追逐 9 秒的蓝色大电球</summary>
        StormOrb = 16,
    }

    /// <summary>
    /// 拍点都是 Timer 的区间,子阶段用过线的 Combo 与 BeatMark,客户端只靠过线的事实就能重放
    /// 运动助手各端都跑,弹幕、骰点、锁向和换子阶段只在权威端做
    /// </summary>
    public abstract class SandseaStateBase : CEBossStateBase<SandseaStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract SandseaStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();
        public override int TimeoutFrames => SandseaDirector.AttackTimeoutFrames;

        /// <summary>本招起手时头部想待的位置,连接段朝它游并停在那里;一阶段在沙里,二阶段起在空中</summary>
        public virtual Vector2 AnchorFor(SandseaStateContext ctx) {
            if (ctx.Phase >= 2) {
                return ctx.Target.Center + new Vector2(ctx.SideDir * SandseaDirector.AirAnchorOffset.X, SandseaDirector.AirAnchorOffset.Y);
            }
            float x = ctx.Target.Center.X + ctx.SideDir * 420f;
            return new Vector2(x, SurfaceAt(ctx, x) + SandseaDirector.CruiseDepth);
        }

        /// <summary>上一帧的 Timer,拍点按越过判定,客户端收养计时跳帧也不漏拍</summary>
        private int lastTimer = -1;
        /// <summary>本地已经放过一次性表现的子阶段号</summary>
        private int cuedCombo = int.MinValue;
        /// <summary>本地已经做过一次性运动设置的子阶段号</summary>
        private int sightCombo = int.MinValue;

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            lastTimer = -1;
            cuedCombo = int.MinValue;
            sightCombo = int.MinValue;
            //客户端的换态包里已经带着本招的事实,只权威端清
            if (IsServer) {
                ctx.Combo = 0;
                ctx.BeatMark = 0;
            }
        }

        public sealed override IVaultState<SandseaStateContext> OnUpdate(SandseaStateContext ctx) {
            IVaultState<SandseaStateContext> next = Run(ctx);
            lastTimer = Timer;
            return next;
        }

        /// <summary>状态本体,返回非 null 就换态</summary>
        protected abstract IVaultState<SandseaStateContext> Run(SandseaStateContext ctx);

        protected override IVaultState<SandseaStateContext> OnTimeout(SandseaStateContext ctx) {
            if (!IsServer) {
                return null;
            }
            ctx.Npc.velocity *= 0.5f;
            return EndAttack(ctx);
        }

        /// <summary>本帧 Timer 刚越过 beat</summary>
        protected bool At(int beat) => lastTimer < beat && Timer >= beat;

        /// <summary>本帧刚越过子阶段内的第 offset 帧</summary>
        protected bool AtPhase(SandseaStateContext ctx, int offset) => At(ctx.BeatMark + offset);

        /// <summary>子阶段已经过的帧数</summary>
        protected int PhaseTime(SandseaStateContext ctx) => Timer - ctx.BeatMark;

        /// <summary>权威端换子阶段,BeatMark 记本帧,决策点同步</summary>
        protected void SetPhase(SandseaStateContext ctx, int combo) {
            if (!IsServer) {
                return;
            }
            ctx.Combo = combo;
            ctx.BeatMark = Timer;
            MarkNetUpdate(ctx);
        }

        /// <summary>本端第一次看到这个子阶段时返回真,不论是否过了宽限;出手初速这类运动上的一次性设置挂在这里</summary>
        protected bool FirstSight(SandseaStateContext ctx) {
            if (sightCombo == ctx.Combo) {
                return false;
            }
            sightCombo = ctx.Combo;
            return true;
        }

        /// <summary>本端第一次看到这个子阶段时返回真,一次性的音效与粒子挂在这里;中途加入且已过宽限的不补放</summary>
        protected bool CueEnter(SandseaStateContext ctx) {
            if (cuedCombo == ctx.Combo) {
                return false;
            }
            cuedCombo = ctx.Combo;
            return PhaseTime(ctx) <= CueCatchUpGrace;
        }

        protected static IVaultState<SandseaStateContext> EndAttack(SandseaStateContext ctx) => new SandseaHubState();

        /// <summary>服务端生成敌对弹幕,伤害传普通档基值,客户端返回 -1</summary>
        protected static int Shoot<T>(SandseaStateContext ctx, Vector2 pos, Vector2 vel, int normalBase, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
            where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), SandseaDirector.ProjDamage(normalBase), 0f,
                Main.myPlayer, ai0, ai1, ai2);
        }

        #region 地形
        /// <summary>x 处的沙面,从目标所在高度起探</summary>
        protected static float SurfaceAt(SandseaStateContext ctx, float x) => SandseaTerrain.Surface(x, ctx.Target.Center.Y);

        protected static bool InSand(SandseaStateContext ctx) => SandseaTerrain.Buried(ctx.Npc.Center);

        /// <summary>本体在目标的哪一侧,±1</summary>
        protected static int SideOfTarget(SandseaStateContext ctx) => ctx.Npc.Center.X >= ctx.Target.Center.X ? 1 : -1;

        /// <summary>玩家的前进方向,几乎不动时取本体所在的一侧</summary>
        protected static int AheadOfTarget(SandseaStateContext ctx) {
            float vx = ctx.Target.velocity.X;
            return Math.Abs(vx) > SandseaDirector.LeapAheadMinSpeed ? Math.Sign(vx) : ctx.SideDir;
        }
        #endregion

        #region 运动助手
        /// <summary>当前航向:平时取速度方向,几乎静止或上一帧在悬停时取头的朝向</summary>
        protected static float Heading(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            if (ctx.Held) {
                return npc.rotation;
            }
            return npc.velocity.LengthSquared() > 0.04f ? npc.velocity.ToRotation() : npc.rotation;
        }

        /// <summary>按转弯半径限速转向期望航向,速率每帧最多变 accel</summary>
        protected static void SteerHeading(SandseaStateContext ctx, float desiredAngle, float speed, float accel = 0.6f, float radius = SandseaDirector.TurnRadius) {
            NPC npc = ctx.Npc;
            //离开悬停的第一帧,速度里只有沿朝向的分量算数
            float v = ctx.Held ? Math.Max(0f, Vector2.Dot(npc.velocity, npc.rotation.ToRotationVector2())) : npc.velocity.Length();
            float next = v + MathHelper.Clamp(speed - v, -accel, accel);
            //低速时也留一点转向能力,否则起步转不动
            float maxTurn = Math.Max(next, 4f) / radius;
            float heading = Heading(ctx).AngleTowards(desiredAngle, maxTurn);
            npc.velocity = heading.ToRotationVector2() * next;
            ctx.Mode = SandseaMoveMode.Direct;
        }

        /// <summary>空中朝目标点游,临近时收速;转弯半径是看得见的那一档</summary>
        protected static void Steer(SandseaStateContext ctx, Vector2 target, float speed, float accel = 0.6f, float arriveRadius = 140f) {
            Vector2 diff = target - ctx.Npc.Center;
            float dist = diff.Length();
            float k = MathHelper.Clamp(dist / arriveRadius, 0.3f, 1f);
            SteerHeading(ctx, dist > 1f ? diff.ToRotation() : Heading(ctx), speed * k, accel);
        }

        /// <summary>
        /// 沙里朝目标点游:身体被物块挡着,转弯半径收紧,到点后以低速绕着它游,不停死
        /// 离沙面太近时把期望航向连续地压回水平,不在深度门槛上来回抽;人在空中时先落回沙里
        /// </summary>
        protected static void Swim(SandseaStateContext ctx, Vector2 target, float speed, float accel = 0.8f) {
            NPC npc = ctx.Npc;
            if (!InSand(ctx)) {
                DiveIntoSand(ctx);
                return;
            }
            Vector2 diff = target - npc.Center;
            float dist = diff.Length();
            float desired = dist > 1f ? diff.ToRotation() : Heading(ctx);
            float depth = npc.Center.Y - SandseaTerrain.Surface(npc.Center.X, npc.Center.Y);
            float lift = -MathF.Sin(desired);
            if (lift > 0f) {
                //朝上的分量按离门槛的深度线性削掉,越浅越平
                float keep = MathHelper.Clamp((depth - SandseaDirector.MinSwimDepth) / SandseaDirector.SwimDepthBlend, 0f, 1f);
                Vector2 d = desired.ToRotationVector2();
                d.Y = MathHelper.Lerp(0.25f, d.Y, keep);
                desired = d.ToRotation();
            }
            float k = MathHelper.Clamp(dist / 110f, SandseaDirector.SwimMinSpeedRatio, 1f);
            float radius = MathHelper.Clamp(dist * 0.5f, SandseaDirector.SwimMinRadius, SandseaDirector.BuriedTurnRadius);
            SteerHeading(ctx, desired, speed * k, accel, radius);
        }

        /// <summary>
        /// 沿过 stop、方向 dir 的航道驶入:朝航道上前方 look 远的点追,横向偏差收敛后头就顺着 dir
        /// 离 stop 不到 slow 时从 cruise 收到 glide,过了 stop 只沿航道慢慢前滑
        /// </summary>
        protected static void ApproachLane(SandseaStateContext ctx, Vector2 stop, Vector2 dir, float cruise, float glide, out float along, out float lateral,
            float radius = SandseaDirector.TurnRadius, float slow = 260f, float look = 200f) {
            NPC npc = ctx.Npc;
            Vector2 rel = npc.Center - stop;
            along = Vector2.Dot(rel, dir);
            lateral = Math.Abs(rel.X * dir.Y - rel.Y * dir.X);
            Vector2 carrot = stop + dir * (along + look);
            float far = MathHelper.Clamp(-along / slow, 0f, 1f);
            float off = MathHelper.Clamp(lateral / 160f, 0f, 1f);
            float speed = MathHelper.Lerp(glide, cruise, Math.Max(far, off * 0.7f));
            SteerHeading(ctx, (carrot - npc.Center).ToRotation(), speed, 0.6f, radius);
        }

        protected static void ApproachLane(SandseaStateContext ctx, Vector2 stop, Vector2 dir, float cruise, float glide,
            float radius = SandseaDirector.TurnRadius, float slow = 260f, float look = 200f)
            => ApproachLane(ctx, stop, dir, cruise, glide, out _, out _, radius, slow, look);

        /// <summary>
        /// 绕 center 转圈:沿切线走,离圆周太远就往里、太近就往外偏,偏角封顶 1.1 弧度,转向不小于看得见的转弯半径
        /// spin 为 +1 时角度递增(屏幕上顺时针),-1 反之
        /// </summary>
        protected static void Orbit(SandseaStateContext ctx, Vector2 center, float radius, float speed, int spin, float accel = 0.6f) {
            NPC npc = ctx.Npc;
            Vector2 rel = npc.Center - center;
            float r = Math.Max(rel.Length(), 1f);
            float tangent = rel.ToRotation() + spin * MathHelper.PiOver2;
            float correction = spin * MathHelper.Clamp((r - radius) / radius * 2.2f, -1.1f, 1.1f);
            SteerHeading(ctx, tangent + correction, speed, accel, SandseaDirector.TurnRadius);
        }

        /// <summary>
        /// 破沙上浮前的潜行段:先在 x 正下方的深处就位,最后 RiseLeadFrames 帧沿过 x 的竖直线往上游
        /// </summary>
        /// <param name="until">潜行段结束的 Timer</param>
        protected void RiseLine(SandseaStateContext ctx, float x, int until) {
            float surface = SurfaceAt(ctx, x);
            if (Timer < until - SandseaDirector.RiseLeadFrames) {
                Swim(ctx, new Vector2(x, surface + SandseaDirector.RiseDeepDepth), SandseaDirector.SwimSpeed);
                return;
            }
            ApproachLane(ctx, new Vector2(x, surface + SandseaDirector.RiseStartDepth), -Vector2.UnitY, 10f, 6f,
                SandseaDirector.TightTurnRadius, 120f, SandseaDirector.TightLookahead);
        }

        /// <summary>在随玩家平移的参考系里操舵的前一半:把上一帧叠上去的牵连速度扣掉</summary>
        protected static void DropCarry(SandseaStateContext ctx) {
            ctx.Npc.velocity -= ctx.CarryPrev;
        }

        /// <summary>把参考系的速度叠到自身速度上,身体轨迹随参考系一起平移</summary>
        protected static void AddCarry(SandseaStateContext ctx, Vector2 frame) {
            float length = frame.Length();
            if (length > SandseaDirector.CarryMax) {
                frame *= SandseaDirector.CarryMax / length;
            }
            ctx.Npc.velocity += frame;
            ctx.Carry = frame;
            ctx.FrameVelocity = frame;
        }

        /// <summary>只受重力的弹道飞行</summary>
        protected static void Ballistic(SandseaStateContext ctx, float gravity = SandseaDirector.Gravity) {
            NPC npc = ctx.Npc;
            npc.velocity.Y = Math.Min(npc.velocity.Y + gravity, SandseaDirector.MaxFallSpeed);
            ctx.Mode = SandseaMoveMode.Direct;
        }

        /// <summary>朝正下方扎进沙里:空中按弹道落,入沙后转向朝下游</summary>
        protected static void DiveIntoSand(SandseaStateContext ctx, float speed = SandseaDirector.SwimSpeed) {
            NPC npc = ctx.Npc;
            if (InSand(ctx)) {
                SteerHeading(ctx, MathHelper.PiOver2, speed);
                return;
            }
            if (ctx.Held) {
                //刚离开悬停:只留沿身体轴向的速度,横向的跟随速度丢掉
                Vector2 facing = npc.rotation.ToRotationVector2();
                npc.velocity = facing * Vector2.Dot(npc.velocity, facing);
            }
            Ballistic(ctx);
            npc.velocity.X *= 0.985f;
        }

        /// <summary>与目标保持相对静止,整条身体随头部平移</summary>
        protected static void HoldAt(SandseaStateContext ctx, Vector2 offset, float stiffness = 0.12f, float lerp = 0.3f, float maxSpeed = 26f) {
            ctx.Mode = SandseaMoveMode.HoldRelative;
            ctx.HoldOffset = offset;
            ctx.HoldStiffness = stiffness;
            ctx.HoldLerp = lerp;
            ctx.HoldMaxSpeed = maxSpeed;
        }

        /// <summary>从 from 起跳、弧顶高 apex、下落段穿过 through 的弹道初速,横向速度钳在 [minH, maxH]</summary>
        protected static Vector2 LeapVelocity(Vector2 from, Vector2 through, float apex, float gravity, float minHorizontal, float maxHorizontal, int fallbackSign) {
            float rise = Math.Max(0f, from.Y - through.Y);
            float vy = MathF.Sqrt(2f * gravity * apex);
            float tUp = vy / gravity;
            float tDown = MathF.Sqrt(2f * Math.Max(0f, apex - rise) / gravity);
            float dx = through.X - from.X;
            float sign = Math.Abs(dx) > 24f ? Math.Sign(dx) : fallbackSign;
            float vx = MathHelper.Clamp(Math.Abs(dx) / Math.Max(1f, tUp + tDown), minHorizontal, maxHorizontal);
            return new Vector2(sign * vx, -vy);
        }
        #endregion

        #region 预告声明
        /// <summary>破沙预兆:x 处的沙面持续喷涌</summary>
        protected static void DeclareOmen(SandseaStateContext ctx, float x, float strength) {
            ctx.OmenPos = new Vector2(x, SurfaceAt(ctx, x));
            ctx.OmenStrength = strength;
        }

        /// <summary>外描边,颜色与强度每帧声明</summary>
        protected static void DeclareOutline(SandseaStateContext ctx, Color color, float strength) {
            ctx.OutlineColor = color;
            ctx.OutlineStrength = strength;
        }
        #endregion
    }
}
