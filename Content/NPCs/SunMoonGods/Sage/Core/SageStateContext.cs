using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core
{
    /// <summary>状态声明意图,宿主统一落地</summary>
    public enum SageMoveMode
    {
        /// <summary>未声明,指数刹停</summary>
        Hold,
        /// <summary>朝目标点飞,带减速带</summary>
        HoverTo,
        /// <summary>状态自己写速度</summary>
        Direct,
    }

    /// <summary>本体头朝哪边</summary>
    public enum SageFaceMode
    {
        /// <summary>朝玩家</summary>
        Target,
        /// <summary>朝运动方向,速度太小时保持原样</summary>
        Velocity,
        /// <summary>朝 FaceAngle</summary>
        Angle,
    }

    /// <summary>事实字段要过线,声明每帧清回默认,漏声明就回到无害值</summary>
    public class SageStateContext : CEBossStateContext
    {
        public SageStateContext() {
            //照搬先知:序号初值 -1,第一次选招自增后落在 0 号槽
            AttackIndex = ProphetDirector.AttackIndexStart;
        }

        public StarmoonSage Owner { get; set; }

        #region 事实:过线
        /// <summary>冲刺类招式锁定的航向,锁向那一拍当场过线</summary>
        public float LockedAngle { get; set; }
        /// <summary>权威端每次瞬移加一,客户端据此认成瞬移而不是失步</summary>
        public int TeleportSeq { get; set; }
        public Vector2 TeleportPos { get; set; }
        /// <summary>尾杀已开始,CheckDead 拦住真死,随后的死亡演出才真正结算</summary>
        public bool InFinale { get; set; }
        /// <summary>尾杀可见区的圆心,涌雾期间跟着玩家,涌满后钉死</summary>
        public Vector2 FinaleCenter { get; set; }
        /// <summary>死亡演出已开始</summary>
        public bool Dying { get; set; }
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
        /// <summary>演出态声明,本帧不可受伤</summary>
        public bool Invulnerable { get; set; }
        #endregion

        #region 声明:表现(纯本地,不过线)
        /// <summary>翼姿:+1 大展,0 常态,-1 后掠收拢</summary>
        public float WingSpread { get; set; }
        /// <summary>月轮亮度目标 0..1,不声明回到阶段常态值</summary>
        public float CrestGlow { get; set; }
        /// <summary>月轮爆闪脉冲 0..1,自衰减</summary>
        public float CrestPulse { get; set; }
        /// <summary>全身星辉叠层 0..1</summary>
        public float BodyGlow { get; set; }
        /// <summary>嘴前的施法星印强度 0..1</summary>
        public float CastGlow { get; set; }
        /// <summary>透明度声明,NaN 时宿主拉回 1</summary>
        public float AlphaDeclared { get; set; } = float.NaN;
        /// <summary>全身抖动 0..1,只是绘制偏移,自衰减</summary>
        public float ShakeStrength { get; set; }
        /// <summary>死亡演出从体内迸出的星芒强度 0..1</summary>
        public float DeathStars { get; set; }
        /// <summary>天幕存在强度 0..1,出场和退场由状态编排</summary>
        public float SkyIntensity { get; set; } = 1f;
        /// <summary>尾杀白雾浓度 0..1,由尾杀状态按 Timer 推出,各端一致</summary>
        public float FogStrength { get; set; }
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
            FogStrength = 0f;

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
