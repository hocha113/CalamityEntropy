using CalamityEntropy.Core.CalamityRef;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Apsychos.Core
{
    /// <summary>Apsychos 数值配置</summary>
    internal static class ApsychosDirector
    {
        //难度系数(先加后乘,顺序不可调换)
        public static float Enrange() {
            float enrange = 1f;
            if (Main.expertMode) {
                enrange += 0.1f;
            }
            if (Main.masterMode) {
                enrange += 0.1f;
            }
            if (CECal.IsRevengeance) {
                enrange += 0.15f;
            }
            if (CECal.IsDeathMode) {
                enrange += 0.15f;
            }
            if (CalamityEntropy.EntropyMode) {
                enrange *= 1.4f;
            }
            if (Main.getGoodWorld) {
                enrange *= 1.1f;
            }
            if (Main.zenithWorld) {
                enrange *= 0.85f;
            }
            return enrange;
        }

        //全局
        public const int StateTimeoutFrames = 1800;
        public const float ForceApproachDistance = 2500f;
        public const float DisengageDistance = 5000f;
        public const int DeactiveFrames = 160;
        public const float DisengageRotateRate = 0.07f;
        public const float DisengageSpeed = 15f;
        public const float Phase2LifeRatio = 0.5f;
        public const int LowLifeDivisor = 4;  //整数除法 lifeMax / 4 低血线

        //通道默认衰减率
        public const float OutlineDecay = 0.9f;
        public const float TailLightDecay = 0.96f;
        public const float TailSpeedDecay = 0.96f;
        public const float HighLightDecay = 0.94f;
        public const float DisengageGlowDecay = 0.9f;

        //弹幕伤害与骨架节数
        public const float ProjDamageDivisorPhase1 = 6.5f;
        public const float ProjDamageDivisorPhase2 = 5.4f;
        public const float ProjKnockback = 4f;
        public const int TailSegCount = 12;

        //MoveToTarget:接近
        public const float ApproachRotateFixed = 0.02f;
        public const float ApproachRotateLerp = 0.06f;
        public const float ApproachDrag = 0.9f;
        public const float ApproachNearDistance = 200f;
        public const float ApproachFarDistance = 900f;
        public const float ApproachThrustNear = 0.4f;
        public const float ApproachThrustFar = 1f;
        public const float ApproachCloseDistance = 400f;
        public const float ApproachDurationBase = 280f;

        //Dash:冲刺
        public const int DashWindupFrames = 30;
        public const float DashWindupDrag = 0.9f;
        public const float DashWindupRotate = 0.1f;
        public const float DashOutlineRise = 1f / 25f;
        public const float DashOutlineFall = 1f / 20f;
        public const float DashIgniteBase = 60f;
        public const int DashThrustFrames = 20;
        public const int DashRecoverFrames = 40;
        public const float DashThrustDrag = 0.9f;
        public const float DashThrust = 5f;
        public const float DashRecoverDrag = 0.94f;
        public const int DashPlumeFrames = 16;
        public const float DashFlash = 0.32f;
        public const float DashFlashUnderworld = 0.55f;
        public const float DashTrailStep = 0.05f;
        public const float DashNozzleBack = -40f;
        public const float DashNozzleSide = 134f;
        public const float DashDustScale = 1.6f;
        public const float DashDustVelFactor = 0.16f;
        public const float DashDustScatter = 4f;
        public const float DashSmokeScale = 0.45f;
        public const float DashSmokeScaleStart = 0.6f;
        public const int DashSmokeLife = 32;

        //FireballShooting:三连火球
        public const float FireballDragA = 0.94f;
        public const float FireballDragB = 0.92f;
        public const float FireballRotate = 0.1f;
        public const float FireballThrust = 0.2f;
        public const float FireballTailReach = 180f;
        public const float FireballTailLerp = 0.08f;
        public const float FireballWindupBase = 80f;
        public const float FireballIntervalBase = 40f;
        public const int FireballVolleys = 5;  //判定 <=5,实际 6 轮
        public const float FireballTailoffBase = 60f;
        public const float FireballMuzzleOffset = 32f;
        public const float FireballSpeedCenterP1 = 3.8f;
        public const float FireballSpeedSideP1 = 3f;
        public const float FireballSpreadP1 = 0.44f;
        public const float FireballSpeedP2 = 4f;
        public const float FireballSpreadP2 = 0.3f;
        public const float FireballRecoil = 18f;
        public const float FireballTailDrag = 0.98f;
        public const float FireballTailLightRise = 0.04f;
        public const float FireballDamageMult = 1f;

        //FlameThrow:喷火
        public const float FlameTailSwayReach = 180f;
        public const float FlameSwayFreq = 0.06f;
        public const float FlameSwayAmp = 100f;
        public const float FlameTailLerp = 0.24f;
        public const float FlameTailAimRate = 0.08f;
        public const float FlameTailLightRise = 0.08f;
        public const float FlameRotate = 0.1f;
        public const float FlameDrag = 0.96f;
        public const float FlameThrust = 0.16f;
        public const float FlameTailReach = 160f;
        public const float FlameTailHomeLerp = 0.08f;
        public const int FlameStartFrame = 60;
        public const int FlameEndFrame = 140;
        public const int FlameRampFrame = 100;
        public const float FlameRampSpan = 40f;
        public const int FlameFadeFrame = 150;
        public const float FlameTailRecoilPerFrame = -0.8f;
        public const float FlameMuzzleOffset = 60f;
        public const float FlameSpeed = 52f;
        public const float FlameDamageMult = 1.2f;
        public const float FlameLifeBase = 40f;
        public const float FlameLifePerPhase = 24f;
        public const int FlameDuration = 190;

        //FireballBig:巨型火球
        public const float BigRotate = 0.1f;
        public const float BigDrag = 0.9f;
        public const float BigThrust = 0.16f;
        public const float BigChargeBase = 65f;  //蓄力帧 65 - phase*15
        public const float BigChargePerPhase = 15f;
        public const float BigTailReach = 180f;
        public const float BigTailLerp = 0.08f;
        public const float BigTailLightRise = 0.08f;
        public const float BigRecoil = 26f;
        public const float BigSpeedBase = 6f;
        public const float BigSpeedPerPhase = 2f;
        public const float BigDamageMult = 1.2f;
        public const int BigShotCount = 3;  //>3 收招(4 发)

        //PhaseTrans:转阶段
        public const float TransDrag = 0.98f;
        public const int TransRampFrames = 80;
        public const int TransDuration = 120;

        //TailDash:甩尾
        public const int TailDashWindupFrames = 60;
        public const int TailDashRetractStartFrame = 4;
        public const float TailDashRetractTarget = -180f;
        public const float TailDashRetractLerp = 0.04f;
        public const int TailDashAimStartFrame = 12;
        public const float TailDashRotateFixed = 0.02f;
        public const float TailDashRotateLerp = 0.08f;
        public const float TailDashWindupDrag = 0.9f;
        public const float TailDashThrustNear = 0.2f;
        public const float TailDashThrustFar = 0.4f;
        public const float TailDashLaunchSpeed = 32f;
        public const float TailDashLungeDrag = 0.9f;
        public const float TailDashExtendDamp = 0.997f;
        public const float TailDashExtendAccel = 12f;
        public const float TailDashStrikeDistance = 180f;
        public const float TailDashProjSpeed = 5f;
        public const float TailDashDamageMult = 1.2f;
        public static int TailDashReps(NPC npc) => npc.life < npc.lifeMax / LowLifeDivisor ? 5 : 2;  //>上限收招(3/6 次)

        //Laser:激光
        public const float LaserTailSwayReach = 140f;
        public const float LaserSwayFreq = 0.04f;
        public const float LaserSwayAmp = 200f;
        public const float LaserTailLerp = 0.24f;
        public const float LaserAimReach = 800f;
        public const float LaserTailLightRise = 0.1f;
        public const int LaserTrackFrames = 30;
        public const float LaserTrackRotate = 0.1f;
        public const float LaserTrackDrag = 0.96f;
        public const float LaserTrackThrust = 0.2f;
        public const int LaserSlowTrackFrame = 80;
        public const float LaserSlowRotateLerp = 0.02f;
        public const float LaserSlowRotateFixed = 0.008f;
        public const float LaserDrag = 0.96f;
        public const float LaserBackThrust = -0.04f;
        public const float LaserTailReach = 160f;
        public const float LaserTailHomeLerp = 0.08f;
        public const float LaserRecoil = -0.8f;
        public const float LaserMuzzleOffset = 60f;
        public const float LaserSpeed = 36f;
        public const float LaserDamageMult = 1.2f;
        public const int LaserDuration = 350;

        //出招轮换表(确定性序列)
        public static readonly ApsychosStateIndex[] Phase1 =
        {
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.FireballShooting,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.FlameThrow,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.FireballBig,
        };

        public static readonly ApsychosStateIndex[] Phase2 =
        {
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.FireballShooting,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.FlameThrow,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.FireballBig,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.TailDash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Laser,
        };

        //低血换表沿用当前序号,越界时归零
        public static readonly ApsychosStateIndex[] Phase2Low =
        {
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.FireballBig,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.TailDash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Laser,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.MoveToTarget,
            ApsychosStateIndex.Laser,
            ApsychosStateIndex.Dash,
            ApsychosStateIndex.Dash,
        };

        public static ApsychosStateIndex[] TableFor(int phase, NPC npc) {
            if (phase == 1) {
                return Phase1;
            }
            return npc.life > npc.lifeMax / LowLifeDivisor ? Phase2 : Phase2Low;
        }
    }
}
