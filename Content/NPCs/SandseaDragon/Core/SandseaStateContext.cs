using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.Core
{
    /// <summary>沙海冥龙移动模式</summary>
    public enum SandseaMoveMode
    {
        Hold,  //默认:沙中减速,空中受重力
        Direct,  //状态自写速度
        HoldRelative,  //相对目标静止
    }

    /// <summary>沙海冥龙状态上下文:同步状态经 ExtraAI 传输,指令与本地表现每帧重置</summary>
    public class SandseaStateContext : CEBossStateContext
    {
        public SandseaDragonHead Owner { get; set; }

        #region 同步状态
        public int PendingState { get; set; } = -1;  //下一招(-1 无)
        public int SideDir { get; set; } = 1;  //起手侧向(±1)
        public Vector2 LockedPoint { get; set; }  //锁定点1
        public Vector2 LockedPoint2 { get; set; }  //锁定点2
        public Vector2 LockedVelocity { get; set; }  //锁定初速
        public float LockedAngle { get; set; }  //锁定角度
        public int Combo { get; set; }  //子阶段(仅服务端推进)
        public int BeatMark { get; set; }  //子阶段起始 Timer
        public int RollSeed { get; set; }  //服务端同步随机种子
        public float ArenaCenterX { get; set; }  //竞技场中线 X
        public float ArenaFloorY { get; set; }  //竞技场沙面 Y
        public float ArenaHalfWidth { get; set; } = SandseaDirector.ArenaHalfWidth;
        public bool Dying { get; set; }  //死亡过场中
        public bool DeathFinished { get; set; }
        #endregion

        #region 服务端计时
        public int OutsideArenaTimer { get; set; }  //全部玩家出界连续帧数
        #endregion

        #region 运动指令
        public SandseaMoveMode Mode { get; set; }
        public Vector2 HoldOffset { get; set; }
        public float HoldStiffness { get; set; } = 0.12f;
        public float HoldLerp { get; set; } = 0.3f;
        public float HoldMaxSpeed { get; set; } = 26f;
        public Vector2 FrameVelocity { get; set; }  //身体参考系平移速度
        public Vector2 Carry { get; set; }  //本帧牵连速度
        public Vector2 CarryPrev { get; private set; }
        public bool RigidFollow { get; set; }  //整身随头刚性平移
        public bool Held { get; private set; }  //上帧处于悬停/平移跟随
        public bool FreeBrake { get; set; }  //本帧豁免入沙保速
        #endregion

        #region 判定指令
        public bool ContactActive { get; set; } = true;  //接触伤害开关
        public bool Invulnerable { get; set; }
        public float DamageReductionDeclared { get; set; } = float.NaN;  //NaN 取基础值
        public int SegmentsGone { get; set; }  //死亡过场已爆散体节数
        #endregion

        #region 本地表现
        public float JawOpen { get; set; }  //0..1
        public float Effort { get; set; } = 1f;  //摆尾幅度系数
        public float Curl { get; set; }  //弓身 -1..1
        public float HeadTilt { get; set; }  //仰头绘制角(弧度)
        public float GlowBoost { get; set; }  //0..1
        public float EyeFlash { get; set; }  //0..1,自衰减
        public Color EyeTint { get; set; } = SandseaVfx.FinGlow;
        public Color OutlineColor { get; set; }
        public float OutlineStrength { get; set; }
        public bool Stunned { get; set; }
        public float AlphaDeclared { get; set; } = float.NaN;
        public float ShakeStrength { get; set; }  //0..1,自衰减
        public float WhiteBurst { get; set; }  //0..1
        public Vector2 OmenPos { get; set; }  //破沙预兆点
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
