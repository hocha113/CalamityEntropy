using CalamityEntropy.Core.AI;
using System.Collections.Generic;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Acropolis.Core
{
    /// <summary>单发炮击队列项(散布弧度、初速、弹幕 ai0、后坐)</summary>
    public readonly record struct AcropolisCannonShot(float Spread, float Speed, float Ai0, float Recoil);

    /// <summary>卫城机器状态上下文</summary>
    public class AcropolisStateContext : CEBossStateContext
    {
        #region 核心引用
        public AcropolisMachine Owner { get; set; }
        public AcropolisArm Cannon => Owner?.Cannon;
        public AcropolisArm HarpoonArm => Owner?.HarpoonArm;
        #endregion

        #region 同步状态
        public float TeslaCD { get; set; } = AcropolisDirector.TeslaCDInit;  //跨招冷却,出招期照常递减
        public float TeslaUpCD { get; set; }  //连射节拍,跨状态保留
        public float HarpoonCD { get; set; } = AcropolisDirector.HarpoonCDInit;
        public float HarpoonCharge { get; set; }
        public int JumpAndShoot { get; set; } = -1;  //跳射剩余计数,落地清 -1
        public int PullTimer { get; set; }  //鱼叉拽拉倒计时
        public byte ShotCue { get; set; }   //单发电球开火计数(回绕)
        #endregion

        #region 每帧重算
        public float Enrange { get; set; } = 1f;
        public float TargetDistance { get; set; }
        public int LegsOnTile { get; set; }
        public bool Grounded { get; set; }
        public bool HarpoonOnLauncher { get; set; }
        public bool Engaged { get; set; }
        #endregion

        #region 每帧指令
        public Vector2? CannonAim { get; set; }
        public int CannonAimTimes { get; set; } = 1;
        public List<AcropolisCannonShot> PendingShots { get; } = new(2);
        public bool KeepGroundedThisFrame { get; set; }
        #endregion

        #region 本地状态
        public byte LocalShotCue { get; set; }
        public bool ShotCueSynced { get; set; }
        #endregion

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            CannonAim = null;
            CannonAimTimes = 1;
            KeepGroundedThisFrame = false;
            PendingShots.Clear();
        }

        public void AimCannon(Vector2 pos, int times = 1) {
            CannonAim = pos;
            CannonAimTimes = times;
        }

        public void QueueCannonShot(float spread, float speed, float ai0, float recoil)
            => PendingShots.Add(new AcropolisCannonShot(spread, speed, ai0, recoil));

        public Player Player => Target;

        public bool Airborne {
            get => Owner != null && Owner.Jumping;
            set {
                if (Owner != null) {
                    Owner.Jumping = value;
                }
            }
        }

        public int Dir => Owner?.dir ?? 1;
    }
}
