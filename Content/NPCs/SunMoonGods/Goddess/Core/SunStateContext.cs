using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core
{
    /// <summary>运动控制模式</summary>
    public enum SunMoveMode
    {
        Hold, //指数刹停
        HoverTo, //带减速飞向目标
        HoldRelative, //相对目标静止
        Direct, //状态自写速度
    }

    /// <summary>太阳女神状态上下文(同步字段走 SendExtraAI,声明每帧归零)</summary>
    public class SunStateContext : CEBossStateContext
    {
        public SunGoddess Owner { get; set; }

        #region 同步状态
        public int PendingState { get; set; } = -1; //连接段选定的下一招,-1无
        public int SideDir { get; set; } = 1; //侧向±1,每手翻转
        public Vector2 AnchorPos { get; set; } //闪现落点
        public Vector2 LockedPoint { get; set; } //出手前锁定点
        public float LockedAngle { get; set; } //出手前锁定角(rad)
        public int BlinkTimer { get; set; } //帧,>0正在闪现
        public int NoContactTimer { get; set; } //帧,无接触伤害宽限
        public bool Dying { get; set; } //死亡过场中,CheckDead拦真死
        public bool DeathFinished { get; set; }
        public bool ArenaActive { get; set; } //三阶段限制圈激活
        public Vector2 ArenaCenter { get; set; } //限制圈圆心(转三阶段锁定)
        #endregion

        #region 声明:运动
        public SunMoveMode Mode { get; set; }
        public Vector2 MoveTarget { get; set; }
        public float MoveSpeed { get; set; }
        public float Accel { get; set; } = 0.1f;
        public float SlowRadius { get; set; } = 120f;
        public Vector2 HoldOffset { get; set; }
        public float Stiffness { get; set; } = 0.12f;
        public float TiltOverride { get; set; } = float.NaN; //rad,NaN跟横向速度
        #endregion

        #region 声明:判定
        public bool Invulnerable { get; set; } //本帧无敌
        public bool NoContact { get; set; } //本帧无接触伤害
        #endregion

        #region 本地表现
        public int ArmLeft { get; set; } //手臂帧0..6(右臂镜像)
        public int ArmRight { get; set; }
        public float HaloGlow { get; set; } //日轮亮度0..1
        public float HaloPulse { get; set; } //日轮爆闪脉冲0..1(自衰减)
        public float WingPose { get; set; } //翼姿(+1收拢,0常态,-1高扬)
        public float BodyGlow { get; set; } //白热叠层0..1
        public float AlphaDeclared { get; set; } = float.NaN; //透明度,NaN由宿主拉回1
        public float ShakeStrength { get; set; } //绘制抖动0..1(自衰减)
        public float CastLeft { get; set; } //左手光印0..1
        public float CastRight { get; set; } //右手光印0..1
        public float DashSpin { get; set; } //冲刺蓄势环绕残影0..1
        public int DashSpinClock { get; set; } //环绕残影相位帧
        public float DashTrail { get; set; } //冲刺尾随残影0..1
        public float Shroud { get; set; } //三阶段金光遮蔽0..1
        public float DeathRays { get; set; } //死亡光柱强度0..1
        public float SkyIntensity { get; set; } = 1f; //天幕强度0..1
        public float ArenaGrow { get; set; } = float.NaN; //限制圈展开0..1,NaN跟ArenaActive
        public float CameraPull { get; set; } //镜头偏移权重0..1(烈日裁决)
        public float JudgmentCharge { get; set; } //烈日裁决蓄力0..1
        public float Shockwave { get; set; } //太阳舞冲击波进度0..1
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            Mode = SunMoveMode.Hold;
            MoveSpeed = 0f;
            Accel = 0.1f;
            SlowRadius = 120f;
            Stiffness = 0.12f;
            TiltOverride = float.NaN;

            Invulnerable = false;
            NoContact = false;

            ArmLeft = 0;
            ArmRight = 0;
            HaloGlow = SunDirector.HaloIdle(Phase);
            WingPose = 0f;
            BodyGlow = 0f;
            AlphaDeclared = float.NaN;
            CastLeft = 0f;
            CastRight = 0f;
            DashSpin = 0f;
            DashTrail = 0f;
            Shroud = Phase >= 3 ? SunDirector.ShroudStrength : 0f;
            DeathRays = 0f;
            SkyIntensity = 1f;
            ArenaGrow = float.NaN;
            CameraPull = 0f;
            JudgmentCharge = 0f;
            Shockwave = 0f;

            HaloPulse *= 0.9f;
            if (HaloPulse < 0.02f) {
                HaloPulse = 0f;
            }
            ShakeStrength *= 0.84f;
            if (ShakeStrength < 0.02f) {
                ShakeStrength = 0f;
            }
        }
    }
}
