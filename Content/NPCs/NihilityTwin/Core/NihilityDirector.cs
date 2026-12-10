using Terraria;

namespace CalamityEntropy.Content.NPCs.NihilityTwin.Core
{
    /// <summary>虚无双子数值配置</summary>
    internal static class NihilityDirector
    {
        //全局
        public const int StateTimeoutFrames = 5400;
        public const int SpawnAnimFrames = 150;
        public const float SpawnShakeRise = 5f / 120f;
        public const float SpawnShakeAmplitude = 3.2f;
        public const int CellRespawnPollFrames = 5;  //服务端细胞丢失重生轮询间隔(帧)
        public const int NetSpamClamp = 10;
        public const int NetSpamClampTo = 9;
        public const float ZenithCloneScatter = 500f;
        public const int NihSkyRefresh = 20;
        public const float GlobalDrag = 0.996f;
        public const float RopeAnchorOffset = 64f;
        public const float TentacleSpreadFactor = 0.12f;
        public const float TentacleMidSpreadMul = 5f;
        public const float EscapeRiseAccel = 1.26f;
        public const float EscapeDrag = 0.98f;
        public const float EscapeCellPull = 0.0022f;
        public const int EscapeDespawnFrames = 180;
        public const int Phase2LifeDivisor = 2;  //整数除法 life < lifeMax / 2 转二阶段
        public const int Phase2GraceFrames = 120;

        //弹幕伤害折算
        public const int ProjDamageDivisor = 6;
        public const int ProjDamageDivisorCenter = 7;  //一阶段扇形中路除数
        public const float LaserDamageDivisor = 5f;
        public const float BulletKnockback = 4f;
        public const float SpikeKnockback = 2f;
        public const float LaserKnockback = 0f;

        //整备
        public const float RegroupDrag = 0.98f;
        public const float RegroupCellLeash = 120f;
        public const float RegroupCellPullP1 = 0.6f;
        public const float RegroupCellPushP2 = 0.5f;
        public const float RegroupThrust = 0.6f;
        public const int RegroupFrames = 80;

        //一阶段 0:突进环射
        public const float RushChaseFrames = 36f;
        public const float RushLeashDistance = 1400f;
        public const float RushChaseThrust = 1.2f;
        public const float RushChaseDrag = 0.98f;
        public const float RushFireThrust = 0.1f;
        public const float RushSpeedCap = 30f;
        public const float RushAccel = 1.076f;
        public const int RushRingInterval = 24;
        public const float RushRingSpeed = 16f;
        public const int RushRingStepDeg = 40;
        public const int RushSpikeInterval = 15;
        public const float RushSpikeSpeed = 20f;
        public const int TrailSamples = 10;
        public const float RushCellPull = 0.0022f;
        public const int RushDuration = 360;

        //一阶段 1:自旋狙击
        public const float SpinDrag = 0.98f;
        public const float SpinFollow = 0.007f;
        public const float SpinRotAccel = 0.134f;
        public const float SpinRotDamp = 0.62f;
        public const float SpinCellDrag = 0.98f;
        public const float SpinCellOffset = -120f;
        public const float SpinCellLerp = 0.14f;
        public const int SpinWindup = 60;
        public const float SpinFireRange = 720f;
        public const float SpinBulletSpeed = -14f;
        public const int SpinDuration = 200;

        //一阶段 2:细胞长矛
        public const float LanceApproachDistance = 1200f;
        public const float LanceApproachFollow = 0.08f;
        public const int LanceWindupFrames = 30;
        public const float LanceWindupDrag = 0.86f;
        public const float LanceCellReach = 260f;
        public const float LanceCellLerp = 0.1f;
        public const float LanceAimSpeed = 10f;
        public const int LanceThrustFrames = 140;
        public const float LanceCellAccel = 0.44f;
        public const float LanceBodyRecoil = 0.01f;
        public const int LanceFireInterval = 6;
        public const float LanceBulletSpeed = 12f;
        public const float LanceRecoverDrag = 0.9f;
        public const float LanceRecoverFollow = 0.006f;
        public const float LanceCellRecall = 0.05f;
        public const int LanceDuration = 220;

        //一阶段 3:悬停爆发
        public const float HoverApproachDistance = 800f;
        public const float HoverApproachSpeedCap = 30f;
        public const float HoverApproachFollow = 0.08f;
        public const float HoverApproachHeight = 200f;
        public const float HoverApproachBrake = 0.36f;
        public const int HoverDuration = 200;
        public const float HoverDrag = 0.995f;
        public const float HoverThrust = 0.2f;
        public const float HoverCellReach = 200f;
        public const float HoverCellLerp = 0.1f;
        public const int HoverRingInterval = 30;
        public const int HoverRingStepDeg = 60;
        public const float HoverRingSpeed = 12f;

        //一阶段 4:广角自旋
        public const float WideDrag = 0.98f;
        public const float WideFollow = 0.007f;
        public const float WideRotScale = 0.26f;
        public const float WideRotAccel = 0.134f;
        public const float WideRotDamp = 0.62f;
        public const float WideCellDrag = 0.98f;
        public const float WideCellOffset = -520f;
        public const float WideCellLerp = 0.14f;
        public const int WideWindup = 60;
        public const int WideFireInterval = 30;
        public const int WideFanLayers = 6;
        public const float WideFanBackStep = -30f;
        public const float WideFanSideStep = 14f;
        public const float WideFanSpeed = 14f;
        public const int WideRingStepDeg = 60;
        public const float WideRingSpeed = 10f;
        public const int WideDuration = 220;

        //一阶段 5:对拉旋转
        public const int OrbitGraceFrames = 60;
        public const float OrbitRadius = 840f;
        public const float OrbitFollow = 0.04f;
        public const int OrbitReleaseFrame = 460;  //达此帧后双端上浮
        public const float OrbitRiseAccel = 1.2f;
        public const int OrbitFireStart = 80;
        public const int OrbitFireChance = 3;
        public const int OrbitSplitChance = 2;
        public const float OrbitBulletSpin = 0.09f;
        public const float OrbitBulletSpeed = 10f;
        public const float OrbitFireSpin = -0.09f;
        public const float OrbitFireSpeed = -14f;
        public const float OrbitSelfSpinDeg = 1.6f;
        public const int OrbitDuration = 500;

        //一阶段 6:绕细胞盘旋
        public const float CircleCellDrag = 0.98f;
        public const float CircleCellThrust = 0.36f;
        public const int CircleCellGlow = 4;
        public const float CircleSpeed = 18f;
        public const float CircleTurnRate = 0.07f;
        public const float CircleRingSpinDeg = 0.5f;
        public const int CircleRingRollFrame = 1;
        public const int CircleSpikeInterval = 40;
        public const float CircleSpikeSpeed = 16f;
        public const int CircleRingInterval = 10;
        public const int CircleRingStepDeg = 72;
        public const float CircleRingSpeed = 16f;
        public const int CircleBurstFrame = 160;
        public const int CircleBurstChance = 3;
        public const int CircleBurstScatter = 44;
        public const float CircleBurstSpeed = 26f;
        public const int CircleDuration = 360;

        //二阶段 0:冲刺齐射
        public const int DashVolleyReps = 5;  //超 5 次收招(共 6 冲)
        public const float DashSubTimerReset = 20f;
        public const float DashSubTimerFloor = -30f;
        public const float DashThrust = 5f;
        public const float DashTurnRate = 0.09f;
        public const float DashCellThrust = 0.36f;
        public const float DashDrag = 0.96f;
        public const int DashRingInterval = 30;
        public const int DashRingStepDeg = 90;
        public const float DashRingSpeed = 18f;
        public const int DashSpikeInterval = 10;
        public const float DashSpikeScatter = 16f;
        public const float DashSpikeSpeed = 20f;

        //二阶段 1:细胞炮
        public const float CannonDockDistance = 90f;
        public const float CannonDockPull = 2f;
        public const float CannonDockDrag = 0.9f;
        public const int CannonChargeFrames = 100;
        public const float CannonDrag = 0.98f;
        public const float CannonFollow = 0.007f;
        public const float CannonRotAccel = 0.03f;
        public const float CannonRotDamp = 0.94f;
        public const float CannonCellOffset = -100f;
        public const int CannonDoubleTickInterval = 2;
        public const float CannonLaunchSpeed = 60f;
        public const int CannonRecoilEndFrame = 130;
        public const float CannonRecoilRotDamp = 0.96f;
        public const float CannonTrailSpeed = -60f;
        public const int CannonFireInterval = 4;
        public const float CannonBulletSpeed = 18f;
        public const int CannonRecallFrame = 150;
        public const float CannonCellDrag = 0.98f;
        public const float CannonCellThrust = 0.6f;
        public const int CannonDuration = 160;

        //二阶段 2:螺旋冲刺
        public const int SpiralReps = 2;  //超 2 次收招(共 3 冲)
        public const int SpiralRingInterval = 6;
        public const int SpiralRingStepDeg = 72;
        public const float SpiralRingSpeed = 6f;
        public const int SpiralAngleScale = 19;
        public const int SpiralSpikeInterval = 40;
        public const float SpiralSpikeSpeed = 20f;

        //二阶段 3:对撞合体
        public const int MergeWindupFrames = 40;
        public const float MergeSpreadForce = 1f;
        public const float MergeClosingForce = 3.4f;
        public const float MergeContactPadding = 6f;
        public const float MergeSplitOffset = 20f;
        public const int MergeBurstStepDeg = 10;
        public const float MergeBurstSpeed = 16f;
        public const int MergeAngleScale = 73;
        public const int MergeRepeatChance = 2;  //1/2 概率再来一次

        //二阶段 4:分裂增殖
        public const int SpawnCueFrame = 2;
        public const int SpawnCellCount = 3;
        public const int SpawnCellCap = 8;  //场上超 8 只则重掷
        public const float SplitCellThrust = 0.5f;
        public const float SplitDrag = 0.98f;
        public const int SplitRingInterval = 30;
        public const int SplitRingStepDeg = 40;
        public const float SplitRingSpeed = 18f;
        public const int SplitDuration = 360;

        //二阶段 5:口部激光
        public const int LaserCueFrame = 2;
        public const int LaserAimFrames = 40;
        public const float LaserAimFollow = 0.009f;
        public const float LaserAimRateDeg = 4f;
        public const int LaserFastTrackFrame = 160;
        public const float LaserFastTrackDeg = 1.4f;
        public const float LaserSlowTrackRate = 0.01f;
        public const float LaserBeamLifetime = 400f;
        public const int LaserSprayChance = 3;
        public const float LaserSprayScatter = 16f;
        public const float LaserSpraySpeed = 12f;
        public const float LaserCellThrust = 0.62f;
        public const float LaserFollow = 0.007f;
        public const int LaserDuration = 460;

        //二阶段 6:能量球
        public const int BallCueFrame1 = 2;
        public const int BallCueFrame2 = 62;
        public const int BallCueFrame3 = 122;
        public const int BallStepDeg = 40;
        public const float BallDrag = 0.996f;
        public const float BallThrust = 0.36f;
        public const float BallCellThrust = 0.4f;
        public const int BallDuration = 360;

        //选招
        public const int AttackRollFaces = 7;
        public const int SplitRoll = 4;

        public static NihilityStateIndex StateFor(int phase, int roll) {
            if (phase >= 2) {
                return roll switch {
                    0 => NihilityStateIndex.P2DashVolley,
                    1 => NihilityStateIndex.P2CellCannon,
                    2 => NihilityStateIndex.P2DashSpiral,
                    3 => NihilityStateIndex.P2Merge,
                    4 => NihilityStateIndex.P2Split,
                    5 => NihilityStateIndex.P2Laser,
                    _ => NihilityStateIndex.P2EnergyBall,
                };
            }
            return roll switch {
                0 => NihilityStateIndex.P1Rush,
                1 => NihilityStateIndex.P1SpinSnipe,
                2 => NihilityStateIndex.P1CellLance,
                3 => NihilityStateIndex.P1HoverBurst,
                4 => NihilityStateIndex.P1WideSpin,
                5 => NihilityStateIndex.P1Orbit,
                _ => NihilityStateIndex.P1Circle,
            };
        }

        public static int CountSmallCells(int smallCellType) {
            int sum = 0;
            foreach (NPC n in Main.ActiveNPCs) {
                if (n.type == smallCellType) {
                    sum++;
                }
            }
            return sum;
        }
    }
}
