using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.Prophet.Core
{
    /// <summary>先知状态上下文(状态直接写 velocity 和 rotation)</summary>
    public class ProphetStateContext : CEBossStateContext
    {
        public ProphetStateContext() {
            //初值-1,首次选招自增落0号槽
            AttackIndex = ProphetDirector.AttackIndexStart;
        }

        #region 核心引用
        public TheProphet Owner { get; set; }
        #endregion

        #region 同步状态
        public override int Countdown { get; set; } //招式倒计时(帧),帧末自减,联机同步
        public int SpawnAnim { get; set; } = ProphetDirector.SpawnAnimFrames; //出生演出倒计时(帧),>0免伤不出招,联机同步
        public float DrRamp { get; set; } = ProphetDirector.DrRampInitial; //逐帧衰减附加减伤,联机同步
        public int TeleportSeq { get; set; } //瞬移流水号(服务端递增),客户端据此补特效
        public Vector2 TeleportPos { get; set; } //服务端瞬移落点,随流水号同步
        #endregion

        #region 每帧推导
        public float Difficult { get; set; } = 1f; //宿主每帧重算的难度系数
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
        }
    }
}
