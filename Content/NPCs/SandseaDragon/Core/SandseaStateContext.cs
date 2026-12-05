using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.Core
{
    /// <summary>状态声明意图,宿主统一落地</summary>
    public enum SandseaMoveMode
    {
        /// <summary>未声明:沙中减速,空中受重力</summary>
        Hold,
        /// <summary>状态自己写速度</summary>
        Direct,
        /// <summary>与目标保持相对静止</summary>
        HoldRelative,
    }

    /// <summary>事实字段要过线,声明每帧清回默认,漏声明就回到无害值</summary>
    public class SandseaStateContext : CEBossStateContext
    {
        public SandseaDragonHead Owner { get; set; }

        #region 事实:过线
        /// <summary>连接段开头选定的下一招,-1 为无</summary>
        public int PendingState { get; set; } = -1;
        /// <summary>本招从玩家的哪一侧出手,±1</summary>
        public int SideDir { get; set; } = 1;
        /// <summary>出手前锁死的点:盘旋圆心、预告起点等,含义见各状态类注释</summary>
        public Vector2 LockedPoint { get; set; }
        /// <summary>第二个锁死的点,含义见各状态类注释</summary>
        public Vector2 LockedPoint2 { get; set; }
        /// <summary>出手前锁死的初速:跳跃的弹道</summary>
        public Vector2 LockedVelocity { get; set; }
        /// <summary>出手前锁死的角度:冲刺航向等</summary>
        public float LockedAngle { get; set; }
        /// <summary>多拍招式的子阶段,权威端推进</summary>
        public int Combo { get; set; }
        /// <summary>当前子阶段开始时的 Timer,子阶段内的拍点都按 Timer - BeatMark 算</summary>
        public int BeatMark { get; set; }
        /// <summary>权威端掷好的种子,表现用的确定性随机从这里派生</summary>
        public int RollSeed { get; set; }
        /// <summary>竞技场中线的世界 X</summary>
        public float ArenaCenterX { get; set; }
        /// <summary>竞技场沙面的世界 Y</summary>
        public float ArenaFloorY { get; set; }
        /// <summary>边界旋风到中线的距离</summary>
        public float ArenaHalfWidth { get; set; } = SandseaDirector.ArenaHalfWidth;
        /// <summary>死亡演出已开始,CheckDead 拦住真死</summary>
        public bool Dying { get; set; }
        public bool DeathFinished { get; set; }
        #endregion

        #region 事实:只权威端用
        public int LeaveDesertTimer { get; set; }
        public int FarTimer { get; set; }
        #endregion

        #region 声明:运动
        public SandseaMoveMode Mode { get; set; }
        public Vector2 HoldOffset { get; set; }
        public float HoldStiffness { get; set; } = 0.12f;
        public float HoldLerp { get; set; } = 0.3f;
        public float HoldMaxSpeed { get; set; } = 26f;
        /// <summary>身体轨迹所在参考系的速度,悬停跟随玩家时让整条身体一起平移</summary>
        public Vector2 FrameVelocity { get; set; }
        /// <summary>本帧叠在自身速度上的牵连速度,下一帧操舵前要先扣掉</summary>
        public Vector2 Carry { get; set; }
        public Vector2 CarryPrev { get; private set; }
        /// <summary>本帧整条身体只是随头平移,速度方向与朝向无关</summary>
        public bool RigidFollow { get; set; }
        /// <summary>上一帧在悬停或平移跟随:这时航向取头的朝向,否则头会倒着轧过自己的脖子</summary>
        public bool Held { get; private set; }
        /// <summary>本帧不受入沙保速约束(死亡、眩晕这类本来就要停下的拍)</summary>
        public bool FreeBrake { get; set; }
        #endregion

        #region 声明:判定
        /// <summary>接触伤害开关,演出态关掉</summary>
        public bool ContactActive { get; set; } = true;
        public bool Invulnerable { get; set; }
        /// <summary>本帧减伤,NaN 时用基础值</summary>
        public float DamageReductionDeclared { get; set; } = float.NaN;
        /// <summary>从尾部数起已经炸掉的节数,死亡演出用</summary>
        public int SegmentsGone { get; set; }
        /// <summary>随冲沙鲨是否还贴在队形位上</summary>
        public bool EscortHold { get; set; }
        #endregion

        #region 声明:表现(纯本地,不过线)
        /// <summary>下颌张开程度 0..1</summary>
        public float JawOpen { get; set; }
        /// <summary>摆尾幅度系数,冲刺时绷直</summary>
        public float Effort { get; set; } = 1f;
        /// <summary>弓身 -1..1,正值朝背侧弯</summary>
        public float Curl { get; set; }
        /// <summary>仰头角,正值朝背侧仰、负值垂头,弧度,只是绘制偏移</summary>
        public float HeadTilt { get; set; }
        /// <summary>叠在阶段常态上的背鳍辉光 0..1</summary>
        public float GlowBoost { get; set; }
        /// <summary>眼部闪光 0..1,自衰减</summary>
        public float EyeFlash { get; set; }
        /// <summary>眼部闪光的颜色,随闪光一起衰减完才复位</summary>
        public Color EyeTint { get; set; } = SandseaVfx.FinGlow;
        /// <summary>整条龙的外描边,强度为 0 不画</summary>
        public Color OutlineColor { get; set; }
        public float OutlineStrength { get; set; }
        /// <summary>眼冒金星</summary>
        public bool Stunned { get; set; }
        /// <summary>透明度声明,NaN 时宿主拉回 1</summary>
        public float AlphaDeclared { get; set; } = float.NaN;
        /// <summary>全身抖动 0..1,只是绘制偏移,自衰减</summary>
        public float ShakeStrength { get; set; }
        /// <summary>白色粒子喷涌强度 0..1</summary>
        public float WhiteBurst { get; set; }
        /// <summary>破沙预兆的沙面喷涌点,OmenStrength 为 0 不喷</summary>
        public Vector2 OmenPos { get; set; }
        public float OmenStrength { get; set; }
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            //先记下上一帧是不是悬停,再清声明
            Held = Mode == SandseaMoveMode.HoldRelative || RigidFollow;
            RigidFollow = false;
            CarryPrev = Carry;
            Carry = Vector2.Zero;
            Mode = SandseaMoveMode.Hold;
            HoldStiffness = 0.12f;
            HoldLerp = 0.3f;
            HoldMaxSpeed = 26f;
            FrameVelocity = Vector2.Zero;
            FreeBrake = false;

            ContactActive = true;
            Invulnerable = false;
            DamageReductionDeclared = float.NaN;
            SegmentsGone = 0;
            EscortHold = false;

            JawOpen = 0f;
            Effort = 1f;
            Curl = 0f;
            HeadTilt = 0f;
            GlowBoost = 0f;
            OutlineStrength = 0f;
            Stunned = false;
            AlphaDeclared = float.NaN;
            WhiteBurst = 0f;
            OmenStrength = 0f;

            //眼光的颜色跟着这一闪走完,闪完才回到背鳍的青蓝
            EyeFlash *= 0.9f;
            if (EyeFlash < 0.02f) {
                EyeFlash = 0f;
                EyeTint = SandseaVfx.FinGlow;
            }
            ShakeStrength *= 0.84f;
            if (ShakeStrength < 0.02f) {
                ShakeStrength = 0f;
            }
        }
    }
}
