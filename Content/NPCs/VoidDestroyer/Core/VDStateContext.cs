using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer.Core
{
    /// <summary>虚空驱逐舰移动模式</summary>
    public enum VDMoveMode
    {
        Hold,  //默认指数刹停
        HoverTo,  //平滑飞向目标点
        HoldRelative,  //相对目标悬停
        Direct,  //状态自管速度
    }

    /// <summary>虚空驱逐舰状态上下文:同步状态经 ExtraAI 传输,指令与本地表现每帧重置</summary>
    public class VDStateContext : INpcStateContext
    {
        #region 核心引用
        public NPC Npc { get; set; }
        public Player Target { get; set; }
        public VoidDestroyer Owner { get; set; }
        public bool TargetValid { get; set; }
        #endregion

        #region 同步状态
        public int Phase {
            get => Math.Max(1, (int)Npc.ai[2]);  //阶段 1~3,映射 ai[2]
            set => Npc.ai[2] = value;
        }
        public int AttackIndex { get; set; }
        public int PendingState { get; set; } = -1;  //hub 预选的下一招(-1 无)
        public int ForcedNextState { get; set; } = -1;  //阶段首招覆盖(-1 无)
        public int[] RecentHistory { get; } = { -1, -1, -1 };  //最近出招环,新在 0
        public VDAttackFamily LastFamily { get; set; }
        public bool Dying { get; set; }
        public bool DeathPerformanceFinished { get; set; }
        public bool ImpactFrameUsed { get; set; }  //全战单次冲击帧标志
        #endregion

        #region 服务端随机结果(同步)
        public Vector2 AnchorPos { get; set; }
        public int CornerIndex { get; set; }  //0左上 1右上 2左下 3右下
        public int SideDir { get; set; } = 1;  //±1
        public int RandCount { get; set; }
        public float[] RolledAngles { get; } = new float[4];
        public Vector2[] RolledPoints { get; } = new Vector2[6];
        public int BlinkTimer { get; set; }  //>0 闪现中(前半淡出/过半换位/后半淡入)
        public int NoContactTimer { get; set; }  //传送后无接触保护(帧)
        public float DamageReduction { get; set; } = VDDirector.DRPhase12;
        #endregion

        #region 运动指令
        public VDMoveMode Mode { get; set; }
        public Vector2 MoveTarget { get; set; }
        public float MoveSpeed { get; set; }
        public float Accel { get; set; } = 0.1f;
        public float SlowRadius { get; set; } = 120f;
        public Vector2 HoldOffset { get; set; }
        public float Stiffness { get; set; } = 0.12f;
        public float TiltOverride { get; set; } = float.NaN;  //倾斜覆盖(弧度,NaN 跟横速)
        #endregion

        #region 判定指令
        public bool ContactWindow { get; set; }
        public bool Vulnerable { get; set; }  //破绽窗(减伤清零)
        #endregion

        #region 本地表现
        public float CoreGlow { get; set; }  //0..1,自衰减
        public float WingPulse { get; set; }  //0..1,自衰减
        public float ShakeStrength { get; set; }  //0..1,自衰减
        public float AlphaDeclared { get; set; } = float.NaN;
        public float DrawScaleDeclared { get; set; } = 1f;
        public float Depth { get; set; }  //Z 深度,每帧回落 0
        public Vector2 DiveMarkerPos { get; set; }
        public float DiveMarkerProgress { get; set; }  //0..1
        public Color CoreColorTarget { get; set; } = VDVfx.VoidPurple;
        public float HoloCharge { get; set; }  //0..1
        public bool HoloWrapUp { get; set; }
        public bool ShieldVisible { get; set; }
        public bool WingsVisible { get; set; }
        public float PortalOpenness { get; set; }  //0..1
        public Vector2 LaneStart { get; set; }
        public Vector2 LaneDir { get; set; }
        public float LaneLength { get; set; }
        public float LaneWidth { get; set; }
        public float LaneStrength { get; set; }  //0..1
        public Color LaneColor { get; set; } = VDVfx.VoidWhite;
        public int TransformFrame { get; set; } = -1;  //-1 不在变形
        public Vector2 AimLineDir { get; set; }
        public float AimLineStrength { get; set; }
        public Color AimLineColor { get; set; } = VDVfx.CannonCore;
        public float RimCharge { get; set; }  //0..1
        public float RimFlash { get; set; }  //单帧爆闪脉冲
        public Color RimColorTarget { get; set; } = VDVfx.VoidPurple;
        public float RimSuppress { get; set; }  //0..1
        public bool ArenaActive { get; set; }
        public Vector2 CameraFocus { get; set; } = new Vector2(float.NaN);
        public float CameraShift { get; set; }
        #endregion

        /// <summary>每帧默认值:运动回 Hold、判定关窗、表现量自然衰减</summary>
        public void BeginFrameDefaults() {
            Mode = VDMoveMode.Hold;
            MoveSpeed = 0f;
            Accel = 0.1f;
            SlowRadius = 120f;
            Stiffness = 0.12f;
            TiltOverride = float.NaN;

            ContactWindow = false;
            Vulnerable = false;

            AlphaDeclared = float.NaN;
            DrawScaleDeclared = 1f;
            Depth = 0f;
            DiveMarkerProgress = 0f;
            HoloCharge = 0f;
            HoloWrapUp = false;
            CoreColorTarget = VDVfx.VoidPurple;
            ShieldVisible = Phase >= 3 && !Dying;
            WingsVisible = Phase >= 2 && !Dying;
            PortalOpenness = 0f;
            LaneStrength = 0f;
            LaneColor = VDVfx.VoidWhite;
            TransformFrame = -1;
            AimLineDir = Vector2.Zero;
            AimLineStrength = 0f;
            AimLineColor = VDVfx.CannonCore;
            RimCharge = 0f;
            RimFlash = 0f;
            RimSuppress = 0f;
            RimColorTarget = VDDirector.RimColorFor((VDStateIndex)(int)Npc.ai[3], Phase);
            ArenaActive = true;
            CameraFocus = new Vector2(float.NaN);
            CameraShift = 0f;

            CoreGlow = MathHelper.Lerp(CoreGlow, 0f, 0.08f);
            if (CoreGlow < 0.01f) {
                CoreGlow = 0f;
            }
            WingPulse *= 0.94f;
            if (WingPulse < 0.02f) {
                WingPulse = 0f;
            }
            ShakeStrength *= 0.82f;
            if (ShakeStrength < 0.02f) {
                ShakeStrength = 0f;
            }
        }

        /// <summary>把一手招写进历史环(新在 0)</summary>
        public void PushHistory(VDStateIndex state) {
            for (int i = RecentHistory.Length - 1; i > 0; i--) {
                RecentHistory[i] = RecentHistory[i - 1];
            }
            RecentHistory[0] = (int)state;
        }

        public bool InHistory(VDStateIndex state) {
            int id = (int)state;
            for (int i = 0; i < RecentHistory.Length; i++) {
                if (RecentHistory[i] == id) {
                    return true;
                }
            }
            return false;
        }
    }
}
