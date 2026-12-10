using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core
{
    /// <summary>运动控制模式</summary>
    public enum SageMoveMode
    {
        Hold, //指数刹停
        HoverTo, //带减速飞向目标
        Direct, //状态自写速度
    }

    /// <summary>头部朝向模式</summary>
    public enum SageFaceMode
    {
        Target, //朝玩家
        Velocity, //朝速度方向
        Angle, //朝FaceAngle
    }

    /// <summary>星月贤者状态上下文(同步字段走 SendExtraAI,声明每帧归零)</summary>
    public class SageStateContext : CEBossStateContext
    {
        public SageStateContext() {
            //初值-1,首次选招自增落0号槽
            AttackIndex = ProphetDirector.AttackIndexStart;
        }

        public StarmoonSage Owner { get; set; }

        #region 同步状态
        public float LockedAngle { get; set; } //冲刺锁定角(rad),变更同步
        public int TeleportSeq { get; set; } //瞬移流水号(服务端递增)
        public Vector2 TeleportPos { get; set; } //瞬移落点
        public Vector2 OrbitCenter { get; set; } //尖刺回旋锁定圆心
        public bool Dying { get; set; } //死亡过场中,CheckDead拦真死
        public bool DeathFinished { get; set; }
        #endregion

        #region 声明:运动
        public SageMoveMode Mode { get; set; }
        public Vector2 MoveTarget { get; set; }
        public float MoveSpeed { get; set; }
        public float Accel { get; set; } = 0.1f;
        public float SlowRadius { get; set; } = 120f;
        public SageFaceMode Face { get; set; }
        public float FaceAngle { get; set; }
        #endregion

        #region 声明:判定
        public bool ContactWindow { get; set; }
        public bool Invulnerable { get; set; } //本帧无敌
        #endregion

        #region 本地表现
        public float WingSpread { get; set; } //翼姿(+1大展,0常态,-1后掠)
        public float CrestGlow { get; set; } //月轮亮度0..1
        public float CrestPulse { get; set; } //月轮爆闪脉冲0..1(自衰减)
        public float BodyGlow { get; set; } //全身星辉0..1
        public float CastGlow { get; set; } //嘴前星印0..1
        public float AlphaDeclared { get; set; } = float.NaN; //透明度,NaN由宿主拉回1
        public float ShakeStrength { get; set; } //绘制抖动0..1(自衰减)
        public float DeathStars { get; set; } //死亡星芒强度0..1
        public float SkyIntensity { get; set; } = 1f; //天幕强度0..1
        public float OrbitRing { get; set; } //尖刺回旋限制圈显形0..1
        public float RayWarn { get; set; } //超级灵魂射线预警线0..1
        public float Darkness { get; set; } //影状态黑暗浓度0..1
        public bool ShadowsDismiss { get; set; } //影状态散场标记
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            Mode = SageMoveMode.Hold;
            MoveSpeed = 0f;
            Accel = 0.1f;
            SlowRadius = 120f;
            Face = SageFaceMode.Target;

            ContactWindow = false;
            Invulnerable = false;

            WingSpread = 0f;
            CrestGlow = SageDirector.CrestIdle(Phase);
            BodyGlow = 0f;
            CastGlow = 0f;
            AlphaDeclared = float.NaN;
            DeathStars = 0f;
            SkyIntensity = 1f;
            OrbitRing = 0f;
            RayWarn = 0f;
            Darkness = 0f;
            ShadowsDismiss = false;

            CrestPulse *= 0.9f;
            if (CrestPulse < 0.02f) {
                CrestPulse = 0f;
            }
            ShakeStrength *= 0.84f;
            if (ShakeStrength < 0.02f) {
                ShakeStrength = 0f;
            }
        }
    }
}
