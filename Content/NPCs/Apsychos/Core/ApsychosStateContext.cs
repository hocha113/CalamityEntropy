using CalamityEntropy.Core.AI;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Apsychos.Core
{
    /// <summary>尾巴骨架模式(持久量,跨状态保持)</summary>
    public enum ApsychosTailStyle
    {
        Follow,
        OnePoint,
        TwoPoint,
    }

    /// <summary>Apsychos 状态上下文</summary>
    public class ApsychosStateContext : CEBossStateContext
    {
        #region 核心引用
        public Apsychos Owner { get; set; }
        public NPC Tail => Owner?.tail;
        #endregion

        #region 同步状态
        public float Num1 { get; set; }
        public float Num2 { get; set; }
        public float Num3 { get; set; }
        public int TailDashReps { get; set; }  //甩尾鞭击次数,由 TailDash 自行清零
        #endregion

        #region 每帧重算
        public float Enrange { get; set; } = 1f;
        public float TargetDistance { get; set; }
        #endregion

        #region 每帧指令
        public ApsychosTailStyle TailStyle { get; set; } = ApsychosTailStyle.Follow;
        public bool DecayOutline { get; set; } = true;
        public bool DecayTailSpeed { get; set; } = true;
        public bool DecayTailLight { get; set; } = true;
        public bool DecayHighLight { get; set; } = true;
        #endregion

        #region 本地表现
        public float Outline { get; set; }
        public float TailLight { get; set; }
        public float HighLight { get; set; } = 1f;  //初值 1 触发生成白闪
        public float P2Lerp { get; set; }
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            DecayOutline = true;
            DecayTailSpeed = true;
            DecayTailLight = true;
            DecayHighLight = true;
        }
    }
}
