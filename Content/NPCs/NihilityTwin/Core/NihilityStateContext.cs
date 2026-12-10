using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;

namespace CalamityEntropy.Content.NPCs.NihilityTwin.Core
{
    /// <summary>虚无双子状态上下文</summary>
    public class NihilityStateContext : CEBossStateContext
    {
        #region 核心引用
        public NihilityActeriophage Owner { get; set; }
        public NPC Cell => Owner?.cell;
        #endregion

        #region 同步状态
        public int Num1 { get; set; }      //状态帧计时或冲刺次数,选招时清零
        public float Num2 { get; set; }    //环射基准角或冲刺子计时,跨招保留
        public float Num3 { get; set; }    //细胞炮锁存发射角
        public Vector2 Nz { get; set; }    //细胞长矛锁存突进向量
        public float RotSpeed { get; set; }  //自旋角速度

        public float ChaseTimer {
            get => Npc == null ? 0f : Npc.ai[0];
            set {
                if (Npc != null) {
                    Npc.ai[0] = value;
                }
            }
        }

        public int FrameCounter {
            get => Npc == null ? 0 : (int)Npc.ai[1];
            set {
                if (Npc != null) {
                    Npc.ai[1] = value;
                }
            }
        }
        #endregion

        #region 每帧重算
        public float TargetDistance { get; set; }
        #endregion

        #region 每帧指令
        public bool KeepRotSpeed { get; set; }
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            KeepRotSpeed = false;
        }
    }
}
