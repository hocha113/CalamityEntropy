using CalamityEntropy.Core.CalamityRef;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.Core
{
    /// <summary>月华之蛾数值配置</summary>
    internal static class LuminarisDirector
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
        public const int SpawnFreezeFrames = 4;  //生成后前 4 帧跳过 AI
        public const int DeactiveFramesInitial = 120;
        public const int DeactiveFrames = 150;
        public const float DisengageDrag = 0.998f;
        public const float DisengageRise = 0.3f;
        public const int Phase2LifeDivisor = 2;  //整数除法 lifeMax / 2 转二阶段

        //尾迹与残影
        public const float MegaTrailDecay = 0.05f;
        public const int AfterImageFrames = 16;
        public const int TrailBaseLength = 24;
        public const int TrailPerMegaTrail = 16;
        public const int TrailTrimPerFrame = 3;

        //天顶分身
        public const int ZenithCloneCount = 5;
        public const int ZenithCloneSpreadX = 500;
        public const int ZenithCloneOffsetY = 2000;
        public const int ZenithCloneCountdownMin = 210;
        public const int ZenithCloneCountdownMax = 270;

        //弹幕通用
        public const float ProjDamageDivisor = 6.2f;
        public const float ProjKnockback = 4f;

        //出招时长(帧)
        public const int PickFallbackFrames = 20;

        public const int RoundShootingFrames = 200;
        public const int AboveMovingShootingFrames = 290;
        public const int Waiting1SecFrames = 90;
        public const int SubductionFrames = 230;
        public const int StayAboveAndShootingFrames = 240;
        public const int DashingFrames = 200;
        public const int AstralSpikeFrames = 100;
        public const int Shoot360Frames = 160;
        public const int RoundAndDashFrames = 200;
        public const int SmashDownFrames = 400;
        public const int ShootTriangleFrames = 200;

        public static int DurationOf(LuminarisStateIndex state) {
            int duration = PickFallbackFrames;
            if (state == LuminarisStateIndex.RoundShooting) {
                duration = RoundShootingFrames;
            }
            if (state == LuminarisStateIndex.AboveMovingShooting) {
                duration = AboveMovingShootingFrames;
            }
            if (state == LuminarisStateIndex.Waiting1Sec) {
                duration = Waiting1SecFrames;
            }
            if (state == LuminarisStateIndex.Subduction) {
                duration = SubductionFrames;
            }
            if (state == LuminarisStateIndex.StayAboveAndShooting) {
                duration = StayAboveAndShootingFrames;
            }
            if (state == LuminarisStateIndex.Dashing) {
                duration = DashingFrames;
            }
            if (state == LuminarisStateIndex.AstralSpike) {
                duration = AstralSpikeFrames;
            }
            if (state == LuminarisStateIndex.Shoot360) {
                duration = Shoot360Frames;
            }
            if (state == LuminarisStateIndex.RoundAndDash) {
                duration = RoundAndDashFrames;
            }
            if (state == LuminarisStateIndex.SmashDown) {
                duration = SmashDownFrames;
            }
            if (state == LuminarisStateIndex.ShootTriangle) {
                duration = ShootTriangleFrames;
            }
            return duration;
        }

        //RoundShooting:定点绕转喷涡
        public const int RoundShootingOrbitFrame = 160;
        public const float RoundShootingApproachSpan = 40f;
        public const float RoundShootingApproachX = 440f;
        public const float RoundShootingApproachY = -440f;
        public const float RoundShootingOrbitSpeed = 0.036f;
        public const float RoundShootingShootIntervalBase = 38f;
        public const float RoundShootingVortexSpeed = 8f;

        //AstralSpike:随机方向滑行撒刺
        public const int AstralSpikeMoveEndFrame = 40;
        public const float AstralSpikeTravelDistance = 800f;
        public const int AstralSpikeShootInterval = 2;
        public const int AstralSpikeBlueInterval = 4;
        public const float AstralSpikeProjSpeed = 1.4f;

        //AboveMovingShooting:高空横移与砸落弹雨
        public const int AboveMovingGateFrame = 260;
        public const int AboveMovingStage1Frame = 240;
        public const float AboveMovingStage1Span = 20f;
        public const float AboveMovingStage1X = 360f;
        public const float AboveMovingStage1Y = -440f;
        public const int AboveMovingStage2Frame = 220;
        public const float AboveMovingStage2Span = 20f;
        public const float AboveMovingStage2Y = -420f;
        public const float AboveMovingSwayFreq = 0.056f;
        public const float AboveMovingSwayAmp = 800f;
        public const float AboveMovingHoverAbove = 500f;
        public const float AboveMovingHoverLerp = 0.1f;
        public const float AboveMovingTiltFactor = 0.01f;
        public const int AboveMovingRampFrame = 160;
        public const float AboveMovingRampSpan = 60f;
        public const int AboveMovingShootStartFrame = 156;
        public const float AboveMovingShootIntervalBase = 8f;
        public const float AboveMovingSideOffsetX = 1400f;
        public const float AboveMovingSideOffsetY = 340f;
        public const float AboveMovingSideSpeed = 26f;
        public const float AboveMovingSideGravity = -0.3f;
        public const float AboveMovingGravityDelay = 30f;
        public const float AboveMovingDownSpeed = 14f;
        public const float AboveMovingDownGravity = 0.3f;
        public const float AboveMovingPreviewOffsetY = -516f;
        public const float AboveMovingPreviewAlpha = 0.82f;
        public const float AboveMovingSlamShakeFar = 1800f;
        public const float AboveMovingSlamShakeNear = 1000f;
        public const float AboveMovingSlamShakeAmp = 4.5f;
        public const float AboveMovingSlamFlash = 0.36f;
        public const float AboveMovingSlamPitch = 1.3f;
        public const int AboveMovingSlamShots = 14;
        public const float AboveMovingSlamSpeedX = 16f;
        public const float AboveMovingSlamSpeedY = 12f;
        public const float AboveMovingSlamScatter = 0.3f;
        public const float AboveMovingSlamGravity = 0.6f;
        public const float AboveMovingSlamGravityDelay = 6f;

        //Subduction:两次俯冲与追撞
        public const int SubductionRise1EndFrame = 190;
        public const float SubductionRiseX = 380f;
        public const float SubductionRiseY = -400f;
        public const int SubductionDive1EndFrame = 160;
        public const float SubductionDive1Span = 30f;
        public const float SubductionArcHeight = 400f;
        public const int SubductionRound2Frame = 150;
        public const int SubductionRise2EndFrame = 130;
        public const int SubductionDive2EndFrame = 90;
        public const float SubductionDive2Span = 40f;
        public const float SubductionChaseAccel = 0.6f;
        public const float SubductionChaseDrag = 0.99f;
        public const float SubductionTiltFactor = 0.01f;
        public const int SubductionBrakeFrame = 1;

        //StayAboveAndShooting:悬停环射
        public const float StayAboveAnchorX = 600f;
        public const float StayAboveAnchorY = -400f;
        public const float StayAboveAccel = 1f;
        public const float StayAboveDrag = 0.97f;
        public const float StayAboveShootLowGate = 60f;
        public const float StayAboveShootIntervalBase = 50f;
        public const float StayAboveShootHighGate = 150f;
        public const int StayAboveShootFloor = 30;
        public const float StayAboveRecoil = 6f;
        public const float StayAboveShotsPerEnrange = 10f;
        public const float StayAboveAngleTotal = 360f;  //度值直接写入按弧度读取的 ai[0]
        public const float StayAboveProjSpeed = 6f;
        public const float StayAboveDamageMult = 0.9f;
        public const float StayAboveProjGravity = 0.12f;
        public const float StayAboveProjGravityDelay = 2f;
        public const float StayAboveShakeFar = 1800f;
        public const float StayAboveShakeNear = 1000f;
        public const float StayAboveShakeAmp = 2f;
        public const float StayAbovePitch = 1.6f;
        public const float StayAboveVolume = 0.5f;

        //Dashing:两次锁向冲撞
        public const int DashingLock1EndFrame = 180;
        public const int DashingLock2StartFrame = 130;
        public const int DashingLock2EndFrame = 110;
        public const float DashingSpeed = 40f;
        public const float DashingTrackRate = 0.25f;  //与 ToRadians(enrange) 配合,约 0.004~0.010 rad/帧

        //Shoot360:贴近多轮环爆
        public const int Shoot360ApproachEndFrame = 120;
        public const float Shoot360ApproachDistance = 280f;
        public const int Shoot360ShootStartFrame = 110;
        public const int Shoot360ShootEndFrame = 80;
        public const int Shoot360ShootInterval = 10;
        public const float Shoot360ImpactScale = 6f;
        public const float Shoot360ImpactOuterMult = 1.2f;
        public const int Shoot360AngleStep = 80;  //度
        public const float Shoot360ProjSpeed = 4f;
        public const float Shoot360ProjGravity = 0.16f;

        //RoundAndDash:绕场蓄力与穿场直冲
        public const int RoundAndDashBodyGate = 1;
        public const int RoundAndDashSwingFrame = 140;
        public const float RoundAndDashSwingSpan = 60f;
        public const float RoundAndDashRadius = 700f;
        public const float RoundAndDashSweepMin = 6f;  //rad
        public const float RoundAndDashSweepMax = 10f;
        public const int RoundAndDashLaunchFrame = 50;
        public const int RoundAndDashTrailStartFrame = 50;
        public const int RoundAndDashTrailEndFrame = 16;
        public const float RoundAndDashTrailStrength = 1.2f;
        public const float RoundAndDashLaunchFlash = 0.3f;
        public const int RoundAndDashCrossSpanFrame = 49;

        //SmashDown:四轮高空砸落
        public const int SmashDownCycleFrames = 100;
        public const int SmashDownRiseEndFrame = 40;
        public const float SmashDownLeadFrames = 36f;
        public const float SmashDownRiseHeight = -520f;
        public const float SmashDownRiseJitter = 80f;
        public const float SmashDownGravity = 2f;
        public const int SmashDownLaunchFrame = 39;
        public const float SmashDownLaunchFlash = 0.4f;
        public const int SmashDownShootStartFrame = 34;
        public const float SmashDownShootIntervalBase = 9f;
        public const float SmashDownShotSpeedX = 10f;
        public const float SmashDownShotGravity = 0.2f;
        public const float SmashDownShotGravityDelayBase = 24f;
        public const int SmashDownTrailFrame = 10;
        public const float SmashDownTrailStrength = 1f;

        //ShootTriangle:绕圈三角弹
        public const int ShootTriangleOrbitFrame = 160;
        public const float ShootTriangleApproachSpan = 40f;
        public const float ShootTriangleApproachX = 440f;
        public const float ShootTriangleApproachY = -440f;
        public const int ShootTriangleFastEndFrame = 148;
        public const float ShootTriangleFastStep = 30f;  //度/帧
        public const float ShootTriangleSpread = 36f;  //度
        public const float ShootTriangleProjSpeed = 10f;
        public const float ShootTriangleSpeedJitterMin = 0.8f;
        public const float ShootTriangleSpeedJitterMax = 1.2f;
        public const float ShootTriangleSlowStep = 10f;  //度/帧
        public const float ShootTriangleSlowDrag = 0.9f;
    }
}
