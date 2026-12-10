using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Core.AI
{
    public abstract class CEBossStateContext : INpcStateContext
    {
        public NPC Npc { get; set; }

        public Player Target { get; set; }  //可能已死,先判 TargetValid

        public bool TargetValid { get; set; }

        /// <summary>存在 ai[2],下限 1</summary>
        public int Phase {
            get => Npc == null ? 1 : Math.Max(1, (int)Npc.ai[2]);
            set {
                if (Npc != null) {
                    Npc.ai[2] = value;
                }
            }
        }

        /// <summary>仅服务端写入并同步</summary>
        public int AttackIndex { get; set; }

        /// <summary>同步倒计时(帧),触发判定用递减版;子类须 override 不可 new</summary>
        public virtual int Countdown { get; set; }

        /// <summary>覆写须先调 base</summary>
        public virtual void BeginFrameDefaults() {
        }
    }
}
