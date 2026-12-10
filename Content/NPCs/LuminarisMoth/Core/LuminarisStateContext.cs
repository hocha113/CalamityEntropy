using CalamityEntropy.Core.AI;
using System.Collections.Generic;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.Core
{
    /// <summary>月华之蛾状态上下文</summary>
    public class LuminarisStateContext : CEBossStateContext
    {
        #region 核心引用
        public Luminaris Owner { get; set; }
        #endregion

        #region 同步状态
        public override int Countdown { get; set; } = -1;
        public Vector2 Vec1 { get; set; }  //插值起点
        public Vector2 Vec2 { get; set; }  //目标落点或上帧位置
        public float Num1 { get; set; }    //半径或锁向起始角
        public float Num2 { get; set; }    //绕转角或锁向目标角
        public float Num3 { get; set; }    //绕转方向 ±1
        #endregion

        #region 每帧重算
        public float Enrange { get; set; } = 1f;
        #endregion

        #region 本地表现
        public Vector2 OldPos { get; set; }
        public List<Vector2> Trail { get; } = new List<Vector2>();
        public float MegaTrail { get; set; }  //SmashDown 期间 <=0 关接触伤
        public int AfterImageTime { get; set; }
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
        }
    }
}
