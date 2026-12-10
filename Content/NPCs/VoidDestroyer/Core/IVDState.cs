using CalamityEntropy.Core.AI;
using InnoVault;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer.Core
{
    /// <summary>虚空驱逐舰状态索引,写入 npc.ai[3] 同步</summary>
    public enum VDStateIndex
    {
        Entrance = 0,
        Hub = 1,
        Transform = 2,
        ShieldUp = 3,
        Death = 4,
        Despawn = 5,

        ArcFireball = 10,
        HomingMissiles = 11,
        PhantomDash = 12,
        VoidFlame = 13,
        PhaseLaser = 14,
        TeleportFire = 15,
        Reinforcement = 16,
        RedHell = 17,
        GreenJungle = 18,
        BlueSky = 19,

        RiftCut = 20,
        OrbitalStrike = 21,
        Singularity = 22,
        PhantomFleet = 23,
        AnnihilationCannon = 24,
        ClosingGates = 25,
        BombingRun = 26,
    }

    /// <summary>招式家族(轮换防同类相邻)</summary>
    public enum VDAttackFamily : byte
    {
        None = 0,
        Dash,
        Barrage,
        Zone,
        Gravity,
        Hologram,
        Summon,
        Finale,
    }

    /// <summary>描边风格,按招式家族分派(<see cref="VDDirector.RimStyleFor"/>)</summary>
    public enum VDRimStyle : byte
    {
        Dissipate,
        Collapse,
        Streak,
        Overheat,
    }

    public interface IVDState : IVaultState<VDStateContext>
    {
        VDStateIndex StateIndex { get; }
        void OnEnter(VDStateContext context);
        IVDState OnUpdate(VDStateContext context);
        void OnExit(VDStateContext context);
    }

    /// <summary>虚空驱逐舰状态基类:Timer 为子段计时(切段归零),Counter 为状态总龄,均同步</summary>
    public abstract class VDStateBase : VaultState<VDStateContext>, IVDState, ICEBossNetTiming
    {
        public override int StateId => (int)StateIndex;
        public abstract override string StateName { get; }
        public abstract VDStateIndex StateIndex { get; }

        public virtual bool ContactByDefault => true;
        public virtual bool NeedsRepositionBlink => false;
        public virtual Vector2 AnchorFor(VDStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * VDDirector.ConnectorDefaultAnchor.X, VDDirector.ConnectorDefaultAnchor.Y);
        public virtual bool RunsDuringBlink => false;
        public virtual int TimeoutFrames => VDDirector.AttackTimeoutFrames;  //过场状态返回 int.MaxValue
        public virtual float StartDepth(VDStateContext ctx) => 0f;

        public virtual void OnEnter(VDStateContext context) {
            Timer = 0;
            Counter = 0;
        }

        public abstract IVDState OnUpdate(VDStateContext context);

        public virtual void OnExit(VDStateContext context) {
        }

        public sealed override void OnEnter(VaultStateMachine<VDStateContext> machine, VDStateContext ctx) {
            OnEnter(ctx);
        }

        public sealed override IVaultState<VDStateContext> OnUpdate(VaultStateMachine<VDStateContext> machine, VDStateContext ctx) {
            //闪现期间暂停状态计时(过场与 hub 除外)
            if (ctx.BlinkTimer > 0 && !RunsDuringBlink) {
                return null;
            }
            if (ContactByDefault) {
                ctx.ContactWindow = true;
            }
            Counter++;
            IVDState next = OnUpdate(ctx);
            if (next == null && Counter > TimeoutFrames) {
                ctx.Npc.velocity *= 0.6f;
                next = EndAttack(ctx);
            }
            return next;
        }

        public sealed override void OnExit(VaultStateMachine<VDStateContext> machine, VDStateContext ctx) {
            OnExit(ctx);
        }

        /// <summary>带容差采纳同步计时,避免跳过等值触发帧</summary>
        public void AdoptNetTiming(int timer, int counter) {
            Timer = CEBossNetMotion.AdoptTimer(Timer, timer);
            Counter = counter;
        }

        protected void ResetTimer() {
            Timer = 0;
        }

        #region 公共辅助
        protected static bool IsServer => !VaultUtils.isClient;

        protected static IVDState EndAttack(VDStateContext ctx) => new States.VDHubState();

        /// <summary>统计当前 Boss 存活敌对弹幕数</summary>
        protected static int CountHostileProjectiles() {
            int n = 0;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.hostile && p.ModProjectile is Projectiles.VoidDestroyer.IVoidDestroyerProjectile) {
                    n++;
                }
            }
            return n;
        }

        protected static Vector2 PredictTarget(VDStateContext ctx, float leadFrames)
            => ctx.Target.Center + ctx.Target.velocity * leadFrames;

        /// <summary>服务端生成敌对弹幕,伤害传普通档基值(经 ProjDamage);客户端返回 -1</summary>
        protected static int Shoot<T>(VDStateContext ctx, Vector2 pos, Vector2 vel, int normalBase, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), ctx.Owner.ProjDamage(normalBase), 0f, Main.myPlayer, ai0, ai1, ai2);
        }

        /// <summary>纯演出弹幕(传送门/无人机装饰/预警),伤害 0;客户端返回 -1</summary>
        protected static int SpawnVisual<T>(VDStateContext ctx, Vector2 pos, Vector2 vel, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            if (!IsServer) {
                return -1;
            }
            return Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<T>(), 0, 0f, Main.myPlayer, ai0, ai1, ai2);
        }

        #region 纵深小件
        /// <summary>深度锚点:相对目标玩家的表观偏移 + Z → 世界坐标(服务端以目标玩家中心做相机代理)</summary>
        protected static Vector2 DepthAnchor(VDStateContext ctx, Vector2 apparentOffset, float z)
            => VDDepth.WorldFromApparent(ctx.Target.Center, apparentOffset, z);

        /// <summary>声明:与目标保持相对静止,偏移按深度换算成世界偏移(表观上就是 apparentOffset)</summary>
        protected static void DeclareHoldRelativeDepth(VDStateContext ctx, Vector2 apparentOffset, float z, float stiffness = 0.12f, float lerp = 0.35f, float maxSpeed = 40f) {
            DeclareHoldRelative(ctx, VDDepth.WorldOffset(apparentOffset, z), stiffness, lerp, maxSpeed);
        }

        /// <summary>
        /// 直写位置:Z 处的本体从代理相机看正好压在平面点 planePoint 上,即沿视线退远 / 逼近,原地缩放不滑向屏幕中心。
        /// 只用于带外(Z 改变中)的演出拍,写完速度归零
        /// </summary>
        protected static void PlaceOverPlanePoint(VDStateContext ctx, Vector2 planePoint, float z, Vector2 proxyCamera) {
            DeclareDirect(ctx);
            ctx.Npc.velocity = Vector2.Zero;
            ctx.Npc.Center = proxyCamera + (planePoint - proxyCamera) / VDDepth.Scale(z);
        }

        protected static void PlaceOverPlanePoint(VDStateContext ctx, Vector2 planePoint, float z)
            => PlaceOverPlanePoint(ctx, planePoint, z, ctx.Target.Center);

        /// <summary>本体此刻(在深度 z 上)从目标视角看压着的平面点</summary>
        protected static Vector2 PlanePointOf(VDStateContext ctx, float z) {
            Vector2 proxy = ctx.Target.Center;
            return proxy + (ctx.Npc.Center - proxy) * VDDepth.Scale(z);
        }

        /// <summary>演出起手时记下本体的深度与它压着的平面点;已在平面上返回 0 深度</summary>
        protected static (float depth, Vector2 point) CaptureSurface(VDStateContext ctx) {
            float z = ctx.Owner.Depth;
            return z > 0.05f ? (z, PlanePointOf(ctx, z)) : (0f, ctx.Npc.Center);
        }

        /// <summary>前 SurfaceFrames 帧沿视线浮回平面(被打断的轨道轰炸接演出);返回 true 表示这一帧还在浮</summary>
        protected static bool SurfaceBeat(VDStateContext ctx, float fromDepth, Vector2 point, int timer) {
            if (fromDepth <= 0f || timer > VDDirector.SurfaceFrames) {
                return false;
            }
            float z = fromDepth * (1f - VDVfx.EaseOut(timer / (float)VDDirector.SurfaceFrames));
            ctx.Depth = z;
            PlaceOverPlanePoint(ctx, point, z);
            return true;
        }

        /// <summary>深度按立方缓入归零,落地前 2 帧到落地后 DiveContactFrames 开接触窗,返回是否在接触窗</summary>
        protected static bool DeclareDive(VDStateContext ctx, float fromDepth, int timer, int frames, Vector2 landing) {
            float p = MathHelper.Clamp(timer / (float)frames, 0f, 1f);
            ctx.Depth = fromDepth * (1f - VDDepth.DiveCurve(p));
            ctx.DiveMarkerPos = landing;
            ctx.DiveMarkerProgress = timer <= frames ? p : 0f;
            ctx.CoreGlow = Math.Max(ctx.CoreGlow, 0.4f + 0.6f * p);
            if (timer >= frames - 2 && timer <= frames + VDDirector.DiveContactFrames) {
                ctx.ContactWindow = true;
            }
            if (timer == frames) {
                VDVfx.DiveShock(ctx.Npc.Center);
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.7f);
                ctx.RimFlash = 1f;
                ctx.WingPulse = 1f;
                ctx.CoreGlow = 1f;
            }
            return timer >= frames;
        }
        #endregion

        /// <summary>核心出手的通用演出:后坐、能量翼张开、核心亮起、描边爆闪、火花、音效</summary>
        protected static void MuzzleCue(VDStateContext ctx, Vector2 dir, float recoil, string sound, float pitch = 1f, float volume = 1f) {
            ctx.Npc.velocity -= dir * recoil;
            ctx.WingPulse = Math.Max(ctx.WingPulse, 1f);
            ctx.CoreGlow = 1f;
            ctx.RimFlash = 1f;
            if (Main.dedServ) {
                return;
            }
            //粒子系统不分层,一律放在投影后的核心位置(本体在平面时投影 = 世界坐标)
            Vector2 core = ctx.Owner.ProjectedCorePos;
            float depthScale = VDDepth.Scale(ctx.Owner.Depth);
            if (sound != null) {
                CEUtils.PlaySound(sound, pitch, core, 6, volume);
            }
            for (int i = 0; i < 8; i++) {
                Vector2 v = dir.RotatedBy(Main.rand.NextFloat(-0.6f, 0.6f)) * Main.rand.NextFloat(4f, 10f) * depthScale;
                VDVfx.Spark(core, v, VDVfx.VoidPurple, Main.rand.NextFloat(0.5f, 1f) * depthScale, 1f, 20, gravity: true);
            }
        }

        /// <summary>声明:朝目标点平滑飞行(速度上限 + 进入减速带按距离比例减速)</summary>
        protected static void DeclareHoverTo(VDStateContext ctx, Vector2 dest, float maxSpeed, float accel = 0.1f, float slowRadius = 120f) {
            ctx.Mode = VDMoveMode.HoverTo;
            ctx.MoveTarget = dest;
            ctx.MoveSpeed = maxSpeed;
            ctx.Accel = accel;
            ctx.SlowRadius = slowRadius;
        }

        /// <summary>声明:与目标保持相对静止(前馈目标速度 + 偏差回位)</summary>
        protected static void DeclareHoldRelative(VDStateContext ctx, Vector2 offset, float stiffness = 0.12f, float lerp = 0.35f, float maxSpeed = 40f) {
            ctx.Mode = VDMoveMode.HoldRelative;
            ctx.HoldOffset = offset;
            ctx.Stiffness = stiffness;
            ctx.Accel = lerp;
            ctx.MoveSpeed = maxSpeed;
        }

        /// <summary>声明:状态自管速度(冲刺/演出),宿主不再碰 velocity</summary>
        protected static void DeclareDirect(VDStateContext ctx) {
            ctx.Mode = VDMoveMode.Direct;
        }

        /// <summary>声明本帧的冲刺航道预告(宿主画在平面层,本体隐身时照画)</summary>
        protected static void DeclareLane(VDStateContext ctx, Vector2 start, Vector2 dir, float length, float width, float strength, Color color) {
            ctx.LaneStart = start;
            ctx.LaneDir = dir;
            ctx.LaneLength = length;
            ctx.LaneWidth = width;
            ctx.LaneStrength = MathHelper.Clamp(strength, 0f, 1f);
            ctx.LaneColor = color;
        }

        /// <summary>声明本帧透明度与绘制缩放(不声明则宿主自动拉回 1)</summary>
        protected static void DeclareAlpha(VDStateContext ctx, float alpha, float scale = 1f) {
            ctx.AlphaDeclared = alpha;
            ctx.DrawScaleDeclared = scale;
        }

        /// <summary>汇聚粒子:从四周向核心收束(蓄力语法的第一层);位置与半径按本体投影与深度缩放</summary>
        protected static void ConvergeSparks(VDStateContext ctx, Color color, float minDist = 80f, float maxDist = 160f, float pull = 0.09f) {
            if (Main.dedServ) {
                return;
            }
            float depthScale = VDDepth.Scale(ctx.Owner.Depth);
            Vector2 core = ctx.Owner.ProjectedCorePos;
            Vector2 from = core + CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(minDist, maxDist) * depthScale;
            Vector2 v = (core - from) * pull;
            VDVfx.Spark(from, v, VDDepth.Fog(color, ctx.Owner.Depth), Main.rand.NextFloat(0.5f, 0.9f) * Math.Max(depthScale, 0.4f), 1f, 12);
        }

        /// <summary>仅服务端标记同步</summary>
        protected static void MarkNetUpdate(VDStateContext ctx) {
            if (IsServer) {
                ctx.Npc.netUpdate = true;
            }
        }
        #endregion
    }
}
