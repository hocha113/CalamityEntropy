using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.Core
{
    /// <summary>灵泉状态上下文</summary>
    public class SpiritFountainStateContext : CEBossStateContext
    {
        #region 核心引用
        public SpiritFountain Owner { get; set; }
        #endregion

        #region 同步状态
        public float GlobalCounter { get; set; }
        public float Num1 { get; set; }      //回旋脱柱进度,魂环按 Index 比大小
        public float MCounter { get; set; }  //横扫摇摆相位
        public float MAmp { get; set; }      //横扫摇摆幅度
        public int GatheringAnimation { get; set; } = SpiritFountainDirector.GatheringFrames;
        public bool SpawnSpirits { get; set; } = true;
        public bool SpawnSpirits2 { get; set; } = true;
        #endregion

        #region 每帧重算
        public float Enrage { get; set; } = 1f;
        #endregion

        #region 跨帧状态
        public bool DontTakeDmg { get; set; }
        public bool SetPos { get; set; }
        #endregion

        #region 每帧指令
        public float EyeAlphaTarget { get; set; } = SpiritFountainDirector.EyeAlphaIdle;
        public bool StareAtLocalPlayer { get; set; } = true;
        public bool KeepMovingSway { get; set; }
        public bool HaltFrame { get; set; }
        #endregion

        #region 本地表现
        public float EyeAlpha { get; set; }
        public float FountainSpeed { get; set; } = 20f;
        public Vector2 StarePoint { get; set; }
        public float C1LastPos { get; set; }
        public int CenterRing { get; set; }
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            EyeAlphaTarget = SpiritFountainDirector.EyeAlphaIdle;
            StareAtLocalPlayer = true;
            KeepMovingSway = false;
            HaltFrame = false;
        }
    }
}
