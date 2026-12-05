using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States;
using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core
{
    /// <summary>写入 ai[3],0~9 演出与连接段,10 起是照搬先知的招式,序号 = 10 + 先知的状态号</summary>
    public enum SageStateIndex
    {
        /// <summary>星门登场</summary>
        Entrance = 0,
        /// <summary>演出之后的一帧连接段,直接选下一招</summary>
        Hub = 1,
        /// <summary>50% 血转二阶段</summary>
        PhaseShift = 2,
        /// <summary>死亡演出</summary>
        Death = 4,
        /// <summary>脱战离场</summary>
        Despawn = 5,
        /// <summary>尾杀:白雾可见区,坠星、简影、十字爆炸</summary>
        Finale = 6,

        RuneVolley = 10 + (int)ProphetStateIndex.RuneVolley,
        Dash = 10 + (int)ProphetStateIndex.Dash,
        RuneCluster = 10 + (int)ProphetStateIndex.RuneCluster,
        RuneTorrentFan = 10 + (int)ProphetStateIndex.RuneTorrentFan,
        RapidTorrent = 10 + (int)ProphetStateIndex.RapidTorrent,
        RuneOrb = 10 + (int)ProphetStateIndex.RuneOrb,
        RuneImpact = 10 + (int)ProphetStateIndex.RuneImpact,
        GrandLaser = 10 + (int)ProphetStateIndex.GrandLaser,
        RuneDagger = 10 + (int)ProphetStateIndex.RuneDagger,
        VoidSpike = 10 + (int)ProphetStateIndex.VoidSpike,
        AltRuneCharge = 10 + (int)ProphetStateIndex.AltRuneCharge,
    }

    /// <summary>
    /// 拍点都是 Timer 的区间,客户端只靠过线的 Timer 就能重放
    /// 弹幕和锁向只在权威端做,运动各端都跑
    /// </summary>
    public abstract class SageStateBase : CEBossStateBase<SageStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract SageStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();
        public override int TimeoutFrames => SageDirector.AttackTimeoutFrames;

        /// <summary>上一帧的 Timer,拍点按越过判定,客户端收养计时跳帧也不漏拍</summary>
        private int lastTimer = -1;

        public override void OnEnter(SageStateContext ctx) {
            base.OnEnter(ctx);
            lastTimer = -1;
        }

        public sealed override IVaultState<SageStateContext> OnUpdate(SageStateContext ctx) {
            IVaultState<SageStateContext> next = Run(ctx);
            lastTimer = Timer;
            return next;
        }

        /// <summary>状态本体,返回非 null 就换态</summary>
        protected abstract IVaultState<SageStateContext> Run(SageStateContext ctx);

        protected override IVaultState<SageStateContext> OnTimeout(SageStateContext ctx) {
            if (!IsServer) {
                return null;
            }
            ctx.Npc.velocity *= 0.5f;
            return EndAttack(ctx);
        }

        /// <summary>本帧 Timer 刚越过 beat</summary>
        protected bool At(int beat) => lastTimer < beat && Timer >= beat;

        /// <summary>收招直接接下一招,先知没有连接段;客户端等换态包</summary>
        protected static IVaultState<SageStateContext> EndAttack(SageStateContext ctx) => IsServer ? SageRotation.Next(ctx) : null;

        /// <summary>服务端生成敌对弹幕,伤害传普通档基值,客户端返回 -1</summary>
        protected static int Shoot<T>(SageStateContext ctx, Vector2 pos, Vector2 vel, int normalBase, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
            where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), ctx.Owner.ProjDamage(normalBase), 0f,
                Main.myPlayer, ai0, ai1, ai2);
        }

        protected static void Hover(SageStateContext ctx, Vector2 dest, float maxSpeed, float accel = 0.1f, float slowRadius = 120f) {
            ctx.Mode = SageMoveMode.HoverTo;
            ctx.MoveTarget = dest;
            ctx.MoveSpeed = maxSpeed;
            ctx.Accel = accel;
            ctx.SlowRadius = slowRadius;
        }

        protected static void Direct(SageStateContext ctx) {
            ctx.Mode = SageMoveMode.Direct;
        }

        protected static void FaceTo(SageStateContext ctx, float angle) {
            ctx.Face = SageFaceMode.Angle;
            ctx.FaceAngle = angle;
        }

        /// <summary>嘴部的世界坐标,弹幕从这里出</summary>
        protected static Vector2 Muzzle(SageStateContext ctx)
            => ctx.Npc.Center + ctx.Npc.rotation.ToRotationVector2() * SageDirector.MuzzleDistance;
    }

    /// <summary>
    /// 照搬先知招式的基类:先知用倒计时 Countdown 打拍,这里把 Timer 换算回同一个读数,招内节拍与先知逐帧一致
    /// 只有收尾的空档按 SwitchSpeedup 缩短;招式本体与参数读 ProphetDirector,速度与半径照样乘先知的难度系数
    /// 状态每帧声明 Direct,自己写速度;朝向走宿主的平滑转头,冲刺方向另存在过线的 LockedAngle 里
    /// </summary>
    public abstract class SageKitState : SageStateBase
    {
        /// <summary>先知原招的总时长,也就是倒计时的初值</summary>
        protected abstract int Duration { get; }

        /// <summary>最后一个与本体相关的动作发生时的倒计时读数,它之后只剩空档</summary>
        protected abstract int TailFrom(SageStateContext ctx);

        /// <summary>先知只在冲刺类招里开接触伤害</summary>
        protected virtual bool Contact => false;

        /// <summary>本招在 Timer 到这里时收招</summary>
        protected int End(SageStateContext ctx) {
            int tail = TailFrom(ctx);
            return Duration - tail + (int)MathF.Round(tail / SageDirector.SwitchSpeedup);
        }

        /// <summary>先知倒计时在本帧的读数,选招当帧是满值</summary>
        protected int Cd => Duration - Timer;

        /// <summary>本帧刚走到先知倒计时的 cd 拍</summary>
        protected bool OnCd(int cd) => At(Duration - cd);

        protected static float Difficult(SageStateContext ctx) => ProphetDirector.Difficult(ctx.Npc);

        /// <summary>招式自己判定提前收招,只在权威端读</summary>
        protected virtual bool EndEarly => false;

        /// <summary>大于 threshold、且对 period 取余等于 remainder 的最小倒计时读数,用来求周期招最后一拍</summary>
        protected static int FirstAbove(int threshold, int period, int remainder) {
            int cd = threshold + 1;
            int r = ((cd % period) + period) % period;
            return cd + ((remainder - r) % period + period) % period;
        }

        protected sealed override IVaultState<SageStateContext> Run(SageStateContext ctx) {
            Direct(ctx);
            ctx.ContactWindow = Contact;
            Attack(ctx);
            return Timer >= End(ctx) || (IsServer && EndEarly) ? EndAttack(ctx) : null;
        }

        /// <summary>倒计时仍为正时每帧调用一次,对应先知的 RunAttack</summary>
        protected abstract void Attack(SageStateContext ctx);

        /// <summary>弹幕伤害一律取接触的 75%</summary>
        protected static int Fire<T>(SageStateContext ctx, Vector2 pos, Vector2 vel, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile
            => Shoot<T>(ctx, pos, vel, SageDirector.DmgProj, ai0, ai1, ai2);

        /// <summary>只有权威端掷骰并落位,落点和流水号随包过线,客户端据此补两端星爆</summary>
        protected static void Teleport(SageStateContext ctx, Vector2 pos) {
            if (IsServer) {
                ctx.Owner.TeleportTo(pos);
            }
        }

        /// <summary>符文结晶起手音,与先知同一组</summary>
        protected static void CrystalCue(NPC npc) {
            if (!Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item9 with { Pitch = 0.2f, Volume = 0.85f, MaxInstances = 8 }, npc.Center);
                CEUtils.PlaySound("crystedge_spawn_crystal", Main.rand.NextFloat(0.8f, 1.2f), npc.Center);
            }
        }

        /// <summary>冲刺前星光向嘴前收拢,代替预警线的读招信号;beatCd 是起冲那一拍的倒计时读数</summary>
        protected void GatherBefore(SageStateContext ctx, int beatCd) {
            int left = Cd - beatCd;
            if (left <= 0 || left > SageDirector.DashGatherFrames) {
                return;
            }
            float k = 1f - left / (float)SageDirector.DashGatherFrames;
            ctx.CastGlow = Math.Max(ctx.CastGlow, k);
            ctx.WingSpread = Math.Min(ctx.WingSpread, -0.6f * k);
            SageVfx.Converge(Muzzle(ctx), 60f, 180f);
        }
    }
}
