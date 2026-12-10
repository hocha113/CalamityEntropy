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
    /// <summary>写入 ai[3](0-9 过场与连接段,10+ 复用先知招式,30+ 三阶段新招)</summary>
    public enum SageStateIndex
    {
        Entrance = 0, //星门登场
        Hub = 1, //一帧连接段
        PhaseShift = 2, //60%/20%转阶段
        Death = 4, //死亡过场
        Despawn = 5, //脱战离场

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

        SpikeOrbit = 30, //三阶段尖刺回旋
        Shadow = 31, //三阶段影状态
        SuperSoulRay = 32, //三阶段超级灵魂射线
    }

    /// <summary>以 Timer 区间判定阶段帧,弹幕与锁向仅服务端执行,运动各端同算</summary>
    public abstract class SageStateBase : CEBossStateBase<SageStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract SageStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();
        public override int TimeoutFrames => SageDirector.AttackTimeoutFrames;

        private int lastTimer = -1; //上一帧Timer,按越过判定防跳帧漏触发

        public override void OnEnter(SageStateContext ctx) {
            base.OnEnter(ctx);
            lastTimer = -1;
        }

        public sealed override IVaultState<SageStateContext> OnUpdate(SageStateContext ctx) {
            IVaultState<SageStateContext> next = Run(ctx);
            lastTimer = Timer;
            return next;
        }

        /// <summary>状态帧逻辑,返回非 null 切态</summary>
        protected abstract IVaultState<SageStateContext> Run(SageStateContext ctx);

        protected override IVaultState<SageStateContext> OnTimeout(SageStateContext ctx) {
            if (!IsServer) {
                return null;
            }
            ctx.Npc.velocity *= 0.5f;
            return EndAttack(ctx);
        }

        /// <summary>本帧 Timer 越过 beat</summary>
        protected bool At(int beat) => lastTimer < beat && Timer >= beat;

        /// <summary>收招直接切下一招(仅服务端)</summary>
        protected static IVaultState<SageStateContext> EndAttack(SageStateContext ctx) => IsServer ? SageRotation.Next(ctx) : null;

        /// <summary>仅服务端生成敌对弹幕(传普通档基值,客户端返回 -1)</summary>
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

        /// <summary>嘴部世界坐标</summary>
        protected static Vector2 Muzzle(SageStateContext ctx)
            => ctx.Npc.Center + ctx.Npc.rotation.ToRotationVector2() * SageDirector.MuzzleDistance;
    }

    /// <summary>先知同系招式基类(将 Timer 换算回倒计时 Cd,收尾空档按 SwitchSpeedup 缩短,冲刺角存 LockedAngle)</summary>
    public abstract class SageKitState : SageStateBase
    {
        protected abstract int Duration { get; } //帧,招式总时长
        protected abstract int TailFrom(SageStateContext ctx); //帧,末动作倒计时读数
        protected virtual bool Contact => false; //是否开启接触伤害

        /// <summary>招式收招帧</summary>
        protected int End(SageStateContext ctx) {
            int tail = TailFrom(ctx);
            return Duration - tail + (int)MathF.Round(tail / SageDirector.SwitchSpeedup);
        }

        protected int Cd => Duration - Timer; //当前帧倒计时读数
        protected bool OnCd(int cd) => At(Duration - cd); //本帧越过倒计时cd
        protected static float Difficult(SageStateContext ctx) => ProphetDirector.Difficult(ctx.Npc);
        protected virtual bool EndEarly => false; //提前收招标记(仅服务端读)

        /// <summary>求大于 threshold 且对 period 取余为 remainder 的最小倒计时</summary>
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

        protected abstract void Attack(SageStateContext ctx);

        /// <summary>按接触伤害 75% 发射弹幕</summary>
        protected static int Fire<T>(SageStateContext ctx, Vector2 pos, Vector2 vel, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile
            => Shoot<T>(ctx, pos, vel, SageDirector.DmgProj, ai0, ai1, ai2);

        /// <summary>仅服务端瞬移并同步落点与流水号</summary>
        protected static void Teleport(SageStateContext ctx, Vector2 pos) {
            if (IsServer) {
                ctx.Owner.TeleportTo(pos);
            }
        }

        /// <summary>符文结晶起手音</summary>
        protected static void CrystalCue(NPC npc) {
            if (!Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item9 with { Pitch = 0.2f, Volume = 0.85f, MaxInstances = 8 }, npc.Center);
                CEUtils.PlaySound("crystedge_spawn_crystal", Main.rand.NextFloat(0.8f, 1.2f), npc.Center);
            }
        }

        /// <summary>冲刺前星光向嘴前收拢作为起手提示(beatCd 为起冲倒计时)</summary>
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
