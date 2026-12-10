using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.Cruiser.Core
{
    /// <summary>巡游者状态上下文:核心状态同步,指令每帧重置,纯绘制量本地维护</summary>
    public class CruiserStateContext : CEBossStateContext
    {
        #region 核心引用
        public CruiserHead Owner { get; set; }
        public CruiserStateIndex StateIndex => Npc == null ? CruiserStateIndex.TryToClosePlayer : (CruiserStateIndex)(int)Npc.ai[3];  //读已同步 ai[3]
        #endregion

        #region 同步状态
        public int ChangeCounter { get; set; }  //跨状态计时,仅选招时清零
        public int LaserAim { get; set; }  //激光瞄准计时,随包同步
        #endregion

        #region 每帧重算
        public float TargetDistance { get; set; }
        #endregion

        #region 每帧指令
        public bool TailWhipCue { get; set; }  //本帧请求一次尾鞭
        #endregion

        #region 本地表现
        public float MouthRot { get; set; }  //嘴部张角(纯绘制),下限 MouthMin
        public bool Biting { get; set; }  //咬合状态(纯绘制)
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            TailWhipCue = false;
        }
    }
}
