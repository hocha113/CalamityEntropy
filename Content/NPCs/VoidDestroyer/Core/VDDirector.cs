using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer.Core
{
    /// <summary>虚空驱逐舰数值配置(存普通档基值,专家/大师由原版自动缩放)</summary>
    public static class VDDirector
    {
        //基础数值

        public const int BaseLife = 232000;  //232000/464000/696000
        public const int BaseDamage = 126;  //接触 126/252/378
        public const int BaseDefense = 70;
        public const float DRPhase12 = 0.12f;
        public const float DRPhase3 = 0.25f;
        public const float Phase2LifeRatio = 0.75f;  //变形展翼
        public const float Phase3LifeRatio = 0.30f;  //护盾+主炮解锁
        public const float VoidTouchDR = 0.8f;
        public const int NoTargetDespawnFrames = 190;
        public const float MaxFindDistance = 6400f;  //脱战距离(px)

        //场地与闪现

        public const float ArenaRadius = 80f * 16f;  //限制圈半径(80 格)
        public const float ArenaPullBase = 0.35f;
        public const float ArenaPullPer400 = 1f;
        public const float ArenaPullMax = 1.6f;
        public const float ArenaInwardSpeedCap = 28f;
        public const float SwitchTeleportOffset = 340f;
        public const int BlinkDuration = 16;  //前半淡出,过半换位,后半淡入
        public const int PostTeleportGrace = 30;  //传送后无接触保护(帧)

        //演出

        public const int EntranceDuration = 220;
        public const int EntranceWarpFrames = 36;
        public const int EntranceArriveFrame = 120;
        public const int EntranceCameraFrames = 170;
        public const float EntranceStartDepth = 3.5f;
        public const int TransformDuration = 120;
        public const int TransformShudderEnd = 36;
        public const int TransformBurstFrame = 84;
        public const int SurfaceFrames = 16;  //远景浮回平面帧数
        public const int ShieldUpDuration = 45;
        public const int DeathDuration = 330;
        public const int DeathExplosionEnd = 150;
        public const int DeathDriftEnd = 210;
        public const int DeathFinalFlashFrame = 250;
        public const int DeathFadeEnd = 290;
        public const float DeathDriftDepth = 3f;
        public const float DeathDriftRise = 0.6f;  //px/帧
        public const int DeathKillTolerance = 10;  //客户端击杀容差(帧)
        public const int DespawnWarpFrames = 60;
        public const float DespawnDepth = 6f;
        public const float DespawnRise = 2f;

        //节奏

        public static int ConnectorFrames(int phase) => phase >= 3 ? 66 : phase >= 2 ? 78 : 90;
        public const int ConnectorSettleFrames = 16;
        public const int ConnectorPostureFrames = 12;  //起势提示帧数
        public const float ConnectorBlinkDistance = 900f;  //超此距离用闪现接近
        public const float ConnectorFlySpeed = 24f;
        public static readonly Vector2 ConnectorDefaultAnchor = new Vector2(300f, -260f);
        public const int ClutterThreshold = 10;  //场上残弹超此数延迟起招
        public const int ClutterWaitMax = 60;  //最大等待(帧)
        //各档前摇下限(帧)
        public const int WindupBarrage = 30;
        public const int WindupContact = 36;
        public const int WindupBeam = 60;
        public const int RecoveryFrames = 30;
        public const int AttackDurationCap = 60 * 8;
        public const int AttackTimeoutFrames = 60 * 20;
        public const float FarDashDistance = 1200f;  //超此距离换用幻影冲刺逼近

        //纵深(Z=0 玩家平面,+Z 远离;算法见 VDDepth)

        public const float DepthFocal = 1f;  //Scale = Focal / (Focal + Z)
        public const float DepthNearClamp = -0.85f;
        public const float DepthFarLayerZ = 0.6f;  //切入远景层门槛
        public const float DepthNearLayerZ = -0.25f;
        public const float DepthHitBandMin = 0.1f;  //|Z| 碰撞判定带下限
        public const float DepthHitBandVelMult = 1.5f;
        public const float DepthNearAlphaMax = 0.45f;
        public const float DepthNearFadeZ = -0.7f;
        public const float DepthFogFullZ = 3f;  //远端雾化满值 Z
        public const float DepthFarAlphaFloor = 0.8f;
        public const float DepthTrack = 0.5f;
        public const float DepthWhooshZ = -0.35f;
        public const float WhooshShake = 3f;
        public const float WhooshStreak = 0.6f;
        public const float DepthDopplerLow = 0.7f;
        public const float DepthDopplerHigh = 1.3f;
        public const int DepthMarkerLeadFrames = WindupBarrage;
        public const float DepthMarkerRadius = 30f;
        public const int DiveContactFrames = 6;  //俯冲落地接触窗(帧)
        public const float DiveShake = 9f;
        public const float DiveMarkerRadius = 120f;
        public const float DepthFogBlur = 1.5f;  //px
        public const float DepthFogShimmer = 0.006f;
        public const float BeamFogMult = 0.4f;
        public const int BeamFallbackSegments = 16;

        //伤害档(普通基值,命中原版×1/2/3)
        //弹幕 48/96/144,激光 63/126/189,核弹/主炮 80/160/240,体术 106/212/318

        public const int DmgBullet = 48;
        public const int DmgBody = 106;
        public const int DmgLaser = 63;
        public const int DmgHeavy = 80;

        public const int DmgVoidBolt = DmgBullet;
        public const int DmgCoreLaser = DmgBullet;
        public const int DmgMissile = DmgBullet;
        public const int DmgTrident = DmgLaser;
        public const int DmgStinger = DmgBullet;
        public const int DmgSnowflake = DmgBullet;
        public const int DmgGateRing = DmgBullet;
        public const int DmgPhantomShip = DmgBullet;
        public const int DmgHoloBeast = DmgBody;
        public const int DmgHoloTortoise = DmgLaser;
        public const int DmgSporeLaser = DmgLaser;
        public const int DmgRedRay = DmgLaser;
        public const int DmgRiftSeam = DmgLaser;
        public const int DmgVoidPillar = DmgLaser;
        public const int DmgSingularityCore = DmgLaser;
        public const int DmgNuke = DmgHeavy;
        public const int DmgAnnihilationBeam = DmgHeavy;

        public const float VoidBoltSpeedMult = 2f;  //棱形虚空弹速倍率(角速度同乘保曲率)

        //弧形火球

        public static readonly Vector2 ArcHoverOffset = new Vector2(400f, -300f);
        public const float ArcApproachSpeed = 26f;
        public const float ArcApproachAccel = 0.14f;
        public const float ArcApproachSlow = 90f;
        public const int ArcApproachMax = 45;
        public const int ArcApproachMin = 15;
        public const float ArcArriveDist = 60f;
        public const float ArcHoldSpeed = 10f;
        public const float ArcHoldAccel = 0.05f;
        public const float ArcHoldSlow = 200f;
        public const int ArcChargeFrames = WindupBarrage;
        public static int ArcVolleyInterval(int phase) => phase >= 3 ? 36 : 44;
        public const int ArcVolleys = 3;
        public const float ArcBoltSpeed = 9f * VoidBoltSpeedMult;
        //弧弹张角(度):P1 内弧,P2 加外弧,P3 加宽弧
        public const float ArcInnerDeg = 25f;
        public const float ArcOuterDeg = 50f;
        public const float ArcWideDeg = 70f;
        public const int ArcTail = RecoveryFrames;

        //追踪导弹

        public static readonly Vector2 MissileHoverOffset = new Vector2(0f, -260f);
        public const float MissileHoverSpeed = 6f;
        public const float MissileHoverAccel = 0.05f;
        public const float MissileHoverSlow = 150f;
        public const int MissileChargeFrames = WindupBeam;
        public const int MissileLaserEnd = 150;
        public const int MissileLaserInterval = 8;
        public const float MissileLaserSpeed = 15f;
        public const float MissileLaserJitter = 0.05f;
        public static int MissileVolleys(int phase) => 3;
        public static int MissileVolleyInterval(int phase) => phase >= 2 ? 100 : 110;
        public static int MissileRingCount(int phase) => phase >= 2 ? 8 : 6;
        public const float MissileRingRadius = 16f;
        public const float MissileRingSpeed = 8f * 2f;
        public const int MissileHomingFrames = 40;  //追踪持续帧数
        public const int MissileNukeDelay = 40;
        public const int MissileNukeSilence = 6;
        public const float MissileNukeSpeed = 6f;
        public const float MissileNukeSideSpeed = 7f;
        public const int MissileTail = 50;
        public const float NukeRadius = 36f * 16f;  //核弹爆炸半径(36 格)

        //幻影冲刺

        public static int PhantomDashes(int phase) => phase >= 2 ? 4 : 3;
        public const float PhantomDashSpeed = 40f;
        public const int PhantomDashFrames = 30;
        public const int PhantomFadeFrames = 6;
        public const float PhantomPortalOffset = 480f;
        public const int PhantomPortalLife = 66;
        public const int PhantomWaitFrames = WindupContact;  //门后待机并锁向(帧)
        public const float PhantomLaneLength = 1300f;
        public const float PhantomLaneWidth = 100f;
        public const int PhantomBrakeFrames = 10;
        public const int PhantomTrailInterval = 10;  //P2 沿途留弹间隔(帧)
        public const float PhantomTrailSpeed = 2f * VoidBoltSpeedMult;
        public const int PhantomEndFade = 8;
        public const float PhantomContactSpeed = 20f;  //接触伤害速度门槛

        //虚空火焰

        public static readonly Vector2 FlameOffset = new Vector2(0f, 320f);
        public const float FlameApproachSpeed = 30f;
        public const float FlameApproachAccel = 0.15f;
        public const float FlameApproachSlow = 100f;
        public const int FlameApproachFrames = 30;
        public const float FlameHoldStiffness = 0.12f;
        public const float FlameHoldLerp = 0.3f;
        public const float FlameHoldMaxSpeed = 34f;
        public const int FlameVolleyInterval = 90;
        public static int FlameVolleys(int phase) => phase >= 3 ? 4 : 3;
        public static int FlameCountMin(int phase) => phase >= 2 ? 7 : 5;  //上界不含
        public static int FlameCountMax(int phase) => phase >= 2 ? 10 : 8;
        public const float FlameSpeedMin = 6f * VoidBoltSpeedMult;
        public const float FlameSpeedMax = 9f * VoidBoltSpeedMult;
        public const float FlameSpread = 1.05f;
        public const int FlameRiseDelay = 20;
        public const float FlameSideShift = 180f;  //P2 逐轮左右偏移
        public const int FlameLateRiseDelay = 34;  //P3 晚转向延迟
        public const int FlameTelegraph = WindupBarrage;
        public const int FlameTail = RecoveryFrames;

        //相位激光

        public static int LaserColumns(int phase) => phase >= 2 ? 4 : 3;
        public static readonly Vector2 LaserHoverOffset = new Vector2(0f, -400f);
        public const int LaserDecorDrones = 12;
        public const int LaserDecorFrames = WindupContact;
        public const float LaserColumnX = 35f * 16f;
        public const int LaserColumnDrones = 9;  //每列无人机数(空出 LaserGapDrones 当安全口)
        public const float LaserDroneSpacing = 56f;
        public const int LaserGapDrones = 2;
        public const int LaserWarnTime = 60;
        public const float LaserColumnLength = 2400f;
        public const int LaserColumnsToGrid = 50;
        public static int LaserColumnTime(int k, bool ex) => ex ? (int)(55f * k - 1f * k * (k - 1)) : 55 * k;

        //井字网(横竖各 5 道,间距 160px)
        public const int LatticeLines = 5;
        public const float LatticeSpacing = 160f;
        public const float LatticeBeamWidth = 26f;
        public const float LatticeHalfLength = 1000f;
        public const int LatticeWarn = WindupBeam;
        public const int LatticeStrikeFrames = 8;
        public static int LatticePulses(int phase) => phase >= 3 ? 2 : 1;
        public const int LatticePulseGap = 30;
        public const int LatticeTail = 30;

        //传送火弹

        public static readonly int[] TeleportFireOrder = { 0, 2, 3, 1 };  //左上→左下→右下→右上
        public static int TeleportFireCorners(int phase) => phase >= 3 ? 4 : 3;
        public const float TeleportFireOffset = 480f;
        public const int TeleportFireShotFrame = WindupBarrage;
        public static int TeleportFireBolts(int phase) => phase >= 3 ? 5 : 3;
        public const float TeleportFireSpreadDeg = 15f;
        public const float TeleportFireBoltSpeed = 7f * VoidBoltSpeedMult;
        public const int TeleportFireCornerFrames = 60;
        public const int TeleportFireTail = RecoveryFrames;

        //支援投送

        public static readonly Vector2 ReinforceHoverOffset = new Vector2(0f, -500f);
        public const float ReinforceHoldStiffness = 0.06f;
        public const float ReinforceHoldLerp = 0.2f;
        public const float ReinforceHoldMaxSpeed = 20f;
        public const int ReinforcePortalFrame = 14;
        public const int ReinforceSpawnFrame = 44;
        public const float ReinforcePodFallHeight = 900f;
        public const int ReinforcePodFrames = ReinforceSpawnFrame - ReinforcePortalFrame;
        public const float ReinforcePodImpactRadius = 60f;
        public const int ReinforcePodImpactFrames = 6;
        public const int DmgDropPod = DmgBody;
        public const int ReinforceDuration = 100;
        public const float ReinforceSpreadX = 400f;
        public const int ReinforcePortalLife = 70;
        public const int MaxVanguards = 8;  //前卫教徒上限
        public static int ReinforceCount() => (Main.masterMode ? 4 : Main.expertMode ? 3 : 2) * (Main.zenithWorld ? 3 : 1);
        public const int GroundScanTiles = 60;

        //红色地狱

        public const int RedHellRounds = 2;
        public const int RedHellCycle = 190;
        public const int RedHellRayWarn = WindupBeam;
        public const int RedHellRayDuration = 36;
        public const int RedHellTridentFrame1 = 100;
        public const int RedHellTridentFrame2 = 124;
        public const int RedHellTridentFrameFTW = 148;
        public static int RedHellTridents(int phase) => phase >= 3 ? 6 : 5;
        public static float RedHellFanDeg(int phase) => phase >= 3 ? 44f : 36f;
        public const float RedHellTridentSpeed = 9f * 1.66f;
        public const float RedHellTridentLead = 12f;
        public static readonly Vector2 RedHellHoverOffset = new Vector2(0f, -480f);
        public const float RedHellHoldStiffness = 0.1f;
        public const float RedHellHoldLerp = 0.3f;
        public const float RedHellHoldMaxSpeed = 36f;
        public const int RedHellTail = 40;
        public static readonly Vector2 RedDevilOffset = new Vector2(480f, -220f);
        public const float RedDevilScale = 2.4f;
        public const float RedRaySpotRadius = 90f;  //探照光盘判定半径(px)
        public const float RedRayWarnTrack = 0.1f;
        public const int RedRayLockFrames = 24;  //预警末段锁定帧数
        public const float RedRaySourceGlow = 0.45f;

        //绿色丛林

        public static readonly Vector2 JungleHoverOffset = new Vector2(0f, -400f);
        public const int JungleSpawnFrame = WindupBarrage;
        public static int JungleDashes(int phase) => phase >= 3 ? 4 : 3;
        public const int StingerCount = 3;
        public const float StingerSpreadDeg = 25f;
        public const float StingerSpeed = 9f;
        public const int JungleTail = 30;
        public const int TortoiseAppearFrames = WindupContact;
        public const float TortoiseStartOffset = 720f;
        public const float TortoiseDashSpeed = 32f * 1.33f;
        public const int TortoiseDashFrames = 50;
        public const float TortoiseLaneWidth = 140f;
        public const int TortoiseCycleFrames = TortoiseAppearFrames + TortoiseDashFrames;

        //蓝色天空

        public const int SkyWyvernFrame = WindupBarrage;
        public const float SkyPassHeight = 50f * 16f;
        public const float SkyPassHalfSpan = 1300f;
        public const int SkyPassFrames = 80;
        public const int SkyPassStride = 87;
        public const int SkyPasses = 3;
        public const float SkyFlakeSpacing = 180f;
        public const float SkyFlakeFall = 3f;
        public const float SkyFlakeAccel = 0.03f;
        public const float SkyFlakeJitterX = 45f;
        public const float SkyFlakeJitterY = 40f;
        public const float SkyFlakeDrift = 1.1f;
        public static readonly int SkyFlakeFallFrames = (int)System.Math.Ceiling((-SkyFlakeFall + System.Math.Sqrt(SkyFlakeFall * SkyFlakeFall + 2f * SkyFlakeAccel * SkyPassHeight)) / SkyFlakeAccel) + 1;
        public const int SkyFlakeLinger = 100;
        public const int SkyTail = 30;
        public static readonly Vector2 SkyIdleOffset = new Vector2(460f, -200f);
        public const int SkyWyvernSegments = 24;
        public const int SkyWyvernLife = SkyPassStride * (SkyPasses - 1) + SkyPassFrames + 50;

        //裂隙斩(保留旧弹幕常量)与P3核弹双圈

        public const int RiftAimFrames = WindupContact;
        public const int RiftRaiseFrames = 12;
        public const int RiftOpenFrames = 12;  //判定窗(帧)
        public const int RiftCloseFrames = 8;
        public const int RiftGap = 10;
        public const float RiftHalfLength = 900f;
        public const float RiftWidth = 28f;
        public const int RiftBoltsPerSide = 4;
        public const float RiftBoltSpeed = 7f * VoidBoltSpeedMult;
        public const float RiftBoltSlowSpeed = 4.5f * VoidBoltSpeedMult;
        public static int RiftSeams(int phase) => phase >= 3 ? 7 : phase >= 2 ? 3 : 2;
        public const float RiftCageRadius = 380f;
        public const float RiftPredictLead = 14f;
        public static readonly Vector2 RiftHoverOffset = new Vector2(300f, -260f);
        public const int RiftTail = 16;

        public const int NukeBurstWindup = WindupBarrage;  //投掷前摇(帧)
        public const int NukeBurstFuse = 150;  //2.5秒引信(帧)
        public const float NukeBurstRadius = 24f * 16f;  //核弹爆炸半径(24格)
        public const float NukeBurstDrag = 0.955f;  //抛出后每帧阻尼
        public const float NukeBurstThrowMin = 10f;  //抛出初速下限
        public const float NukeBurstThrowMax = 24f;  //抛出初速上限
        public const int NukeBurstOuterCount = 16;  //外圈紫菱弹数目
        public const int NukeBurstInnerCount = 15;  //内圈紫菱弹数目
        public const float NukeBurstOuterSpeed = 13.5f;  //外圈速度
        public const float NukeBurstInnerSpeed = 8.5f;  //内圈速度
        public const int NukeBurstTail = 25;  //炸后收招(帧)

        //轨道轰炸

        public const int OrbitalAscendFrames = 30;
        public const int OrbitalMarkFrames = 50;
        public static int OrbitalPillars(int phase) => 5;
        public const int OrbitalPillarStagger = 10;
        public const float OrbitalPillarWidth = 120f;
        public const int OrbitalPillarDamageDelay = 6;
        public const int OrbitalPillarLife = 40;
        public const float OrbitalPillarLength = 2600f;
        public static float OrbitalPillarSweep(int phase) => phase >= 3 ? 1.6f : 0f;
        public const float OrbitalMarkSpacing = 160f;
        public const int OrbitalReturnFrames = 20;
        public static readonly Vector2 OrbitalHoverOffset = new Vector2(0f, -380f);
        public const float OrbitalFarDepth = 1.6f;
        public static readonly Vector2 OrbitalLandOffset = new Vector2(200f, -300f);

        //收缩环门(保留旧弹幕常量)与P1导弹连射

        public static readonly Vector2 GateHoverOffset = new Vector2(220f, -320f);
        public const int GateWindup = WindupBarrage;
        public static int GateRings(int phase) => phase >= 3 ? 6 : phase >= 2 ? 5 : 4;
        public const int GateInterval = 48;
        public const int GatePreviewFrames = 12;
        public const int GateCloseFrames = 132;
        public const float GateStartRadius = 640f;
        public const float GateEndRadius = 24f;
        public const float GateThickness = 14f;  //判定半宽(px)
        public const float GateGapHalfDeg = 22f;
        public static float GateGapStepDeg(int phase) => phase >= 3 ? 105f : 75f;
        public const float GateCenterLead = 10f;
        public const int GateTail = 20;

        public static readonly Vector2 BarrageHoverOffset = new Vector2(260f, -300f);  //导弹连射悬停偏移
        public const int BarrageWindup = WindupBarrage;  //连射前摇(帧)
        public const int BarrageDuration = 180;  //持续3秒(帧)
        public const int BarrageInterval = 10;  //每秒6发(每10帧1发)
        public const int BarrageCount = 18;  //总计18发追踪导弹
        public const float BarrageMissileSpeed = 16f;  //导弹飞速
        public const float BarragePodOffset = 46f;  //左右挂架发弹侧偏(px)
        public const float BarrageFlareRad = 0.28f;  //左右交替外张角(rad)
        public const int BarrageTail = 24;  //收招(帧)

        //轰炸掠袭

        public const float BombRunY = -340f;
        public const float BombRunHalfSpan = 640f;
        public const int BombWindup = WindupContact;
        public const int BombRunFrames = 96;
        public const int BombDropInterval = 18;
        public const float BombInherit = 0.4f;
        public const float BombDropSpeed = 2f;
        public const float BombGravity = 0.3f;
        public const float BombMaxFall = 18f;
        public static readonly Vector2[] BombEscortOffsets = { new Vector2(160f, -60f), new Vector2(320f, -120f) };
        public const int BombTail = RecoveryFrames;

        //虚空奇点

        public const int SingChargeFrames = 45;
        public const int SingLockLead = 8;
        public const int SingActiveFrames = 150;
        public static float SingPullAccel(int phase) => phase >= 3 ? 0.72f : 0.58f;  //px/帧²
        public const float SingPullMaxSpeed = 7f;
        public const float SingPullRadius = 1100f;
        public const float SingCoreRadius = 34f;
        public const float SingDiskRadius = 140f;
        public const int SingOrbitBoltInterval = 20;
        public const float SingSpiralAngular = 0.045f;
        public const float SingSpiralGrowth = 2.2f;
        public const float SingArmDrift = 0.012f;
        public const int SingCollapseFrames = 20;
        public const int SingBurstCount = 16;
        public const float SingBurstSpeed = 8f * VoidBoltSpeedMult;
        public const float SingBurstSlowSpeed = 5f * VoidBoltSpeedMult;
        public const float SingLensStrength = 0.09f;
        public const float SingLensRadius = 520f;
        public static readonly Vector2 SingHoverOffset = new Vector2(380f, -300f);
        public const int SingTail = 20;
        public const int ImpactFrameFrames = 12;  //P3 奇点塌缩冲击帧时长

        //幻影舰队

        public const int FleetFadeFrames = 8;
        public const float FleetPortalRadius = 520f;
        public const int FleetShipCount = 4;
        public const int FleetPortalLife = 70;
        public const int FleetAimFrames = 40;
        public const int FleetDashFrames = 36;
        public static int FleetWaves(int phase) => phase >= 2 ? 2 : 1;
        public const int FleetWaveHold = 30;
        public const int FleetEndFade = 8;
        public const float FleetRealPortalGlow = 1.6f;  //真身门亮度倍率
        public const int FleetCrossFrame = 20;
        public const float FleetLaneWidth = 90f;

        //湮灭主炮

        public static readonly Vector2 CannonHoverOffset = new Vector2(0f, -480f);
        public const int CannonChargeFrames = 75;
        public const int CannonGuideLead = 40;
        public const float CannonSilenceAt = 0.72f;
        public const int CannonSweepFrames = 180;  //240度/80度每秒=3秒
        public const float CannonSweepDegrees = 240f;  //恒定向上扫过240度
        public const float CannonStartOffsetDeg = 30f;  //玩家方向下方偏移30度
        public const float CannonBeamWidth = 160f;
        public const float CannonBeamLength = 4000f;
        public const float CannonRecoil = 8f;
        public const int CannonRainInterval = 20;
        public const float CannonRainSpeed = 6f * VoidBoltSpeedMult;
        public const int CannonOverheatFrames = 75;  //过热输出窗(无接触、减伤清零)
        public const float CannonOverheatSink = 2.5f;
        public const float CannonVignette = 0.55f;
        public const float CannonHubGlowMult = 2.2f;
        public const float CannonHubRingMult = 1.6f;
        public const float CannonHubPulse = 0.08f;

        //描边

        public static float RimIdle(int phase) => phase >= 3 ? RimIdleP3 : phase >= 2 ? RimIdleP2 : RimIdleP1;
        public const float RimIdleP1 = 0.55f;
        public const float RimIdleP2 = 0.65f;
        public const float RimIdleP3 = 0.75f;
        public const float RimBreathAmp = 0.25f;
        public const float RimBreathSpeed = 2.2f;  //rad/s
        public const float RimBrightness = 1.5f;
        public const float RimSuppressMax = 0.6f;  //静默压暗上限(保留 40% 底亮)
        public const float RimFromCoreGlow = 0.9f;
        public const float RimTrack = 0.18f;
        public const float RimFlashFall = 0.80f;
        public const float RimColorTrack = 0.10f;
        public const float RimSuppressTrack = 0.4f;
        public const float RimHeatStart = 0.3f;
        public const float RimFlashWhiten = 0.8f;
        public static readonly Color RimHeatRed = new Color(255, 110, 80);

        public const int RimTaps = 12;  //外环采样数
        public const int RimInnerTaps = 8;  //内环采样数
        public const float RimBaseRadius = 10f;  //外环半径(px)
        public const float RimInnerRadiusMult = 0.45f;
        public const float RimChargeRadius = 8f;
        public const float RimFlashRadius = 14f;
        public const float RimTapOpacity = 0.18f;
        public const float RimInnerTapOpacity = 0.30f;
        public const float RimEdgeOpacity = 1.6f;
        public const float RimEdgeWhiten = 0.45f;
        public const float RimSpin = 1.6f;  //rad/s

        public const float RimRadialSpeed = 0.9f;  //UV/s
        public const float RimRadialMixDefault = 0.7f;
        public const float RimRadialMixStreak = 0.2f;
        public const float RimCollapseInSpeed = 1.6f;
        public const float RimCollapseMin = 0.2f;
        public const float RimStreakLength = 28f;  //px
        public const float RimStreakFullSpeed = 30f;  //px/f
        public const float RimStreakScrollSpeed = 1.8f;  //UV/s
        public const float RimOverheatOuterMult = 1.8f;
        public const float RimOverheatOuterOpacity = 0.55f;
        public const float RimOverheatFlickerSpeed = 38f;  //rad/s
        public const float RimOverheatFlickerAmp = 0.22f;

        public const float RimErodeIdle = 0.25f;
        public const float RimErodeCharge = 0.1f;
        public const float RimErodeOverheat = 0.05f;
        public const float RimHaloErodeOuter = 0.6f;
        public const float RimHaloErodeInner = 0.15f;
        public static readonly Vector2 RimNoiseScroll = new Vector2(0.05f, -0.22f);  //UV/s

        public static Color RimIdleColor(int phase) => phase >= 3 ? VDVfx.ShieldLavender : phase >= 2 ? RimIdleColorP2 : VDVfx.VoidPurple;
        public static readonly Color RimIdleColorP2 = new Color(225, 90, 255);
        public static readonly Color RimZoneCyan = new Color(140, 235, 255);
        public static readonly Color RimGravityIndigo = new Color(120, 70, 255);
        public static readonly Color RimSummonGold = new Color(255, 200, 110);
        public static readonly Color RimDashIce = new Color(200, 240, 255);

        /// <summary>描边主色(全息按投影色,其余按家族与阶段)</summary>
        public static Color RimColorFor(VDStateIndex state, int phase) {
            switch (state) {
                case VDStateIndex.RedHell:
                    return VDVfx.HellRed;
                case VDStateIndex.GreenJungle:
                    return VDVfx.JungleGreen;
                case VDStateIndex.BlueSky:
                    return VDVfx.SkyBlue;
            }
            switch (VDRotation.FamilyOf(state)) {
                case VDAttackFamily.Finale:
                    return VDVfx.CannonCore;
                case VDAttackFamily.Gravity:
                    return RimGravityIndigo;
                case VDAttackFamily.Dash:
                    return VDVfx.VoidWhite;
                case VDAttackFamily.Barrage:
                    return VDVfx.VoidPink;
                case VDAttackFamily.Zone:
                    return RimZoneCyan;
                case VDAttackFamily.Summon:
                    return RimSummonGold;
                default:
                    return RimIdleColor(phase);
            }
        }

        /// <summary>蓄力热色</summary>
        public static Color RimHeatColorFor(VDStateIndex state) {
            switch (state) {
                case VDStateIndex.GreenJungle:
                    return Color.Lerp(VDVfx.JungleGreen, Color.White, 0.6f);
                case VDStateIndex.BlueSky:
                    return Color.Lerp(VDVfx.SkyBlue, Color.White, 0.6f);
            }
            switch (VDRotation.FamilyOf(state)) {
                case VDAttackFamily.Finale:
                    return VDVfx.CannonCore;
                case VDAttackFamily.Gravity:
                    return VDVfx.VoidWhite;
                case VDAttackFamily.Dash:
                    return RimDashIce;
                case VDAttackFamily.Zone:
                    return Color.Lerp(RimZoneCyan, Color.White, 0.6f);
                case VDAttackFamily.Summon:
                    return Color.Lerp(RimSummonGold, Color.White, 0.6f);
                default:
                    return RimHeatRed;
            }
        }

        /// <summary>按招式家族分配描边风格</summary>
        public static VDRimStyle RimStyleFor(VDStateIndex state) {
            switch (VDRotation.FamilyOf(state)) {
                case VDAttackFamily.Gravity:
                    return VDRimStyle.Collapse;
                case VDAttackFamily.Dash:
                    return VDRimStyle.Streak;
                case VDAttackFamily.Finale:
                    return VDRimStyle.Overheat;
                default:
                    return VDRimStyle.Dissipate;
            }
        }

        //天幕

        public const float SkyFadeStep = 1f / 60f;
        public const int SkyEntranceFadeFrames = 90;
        public const int SkyDeathFadeStart = DeathDriftEnd;
        public const int SkyDeathFadeEnd = DeathDuration;
        public const int SkyDespawnFadeFrames = 60;
        public const float SkyTrackPerTick = 1f / 20f;
        public const float SkyFallPerTick = 1f / 60f;
        public const float SkyPhaseLerp = 0.03f;
        public static float SkyErosion(int phase) => phase >= 3 ? 0.70f : phase >= 2 ? 0.45f : 0.25f;  //星球侵蚀量
        public const float SkyErosionPerTick = 1f / 600f;
        public const float SkyFlashDecay = 0.88f;  //闪光每 tick 衰减
        public const float SkyFlashBeat = 1f;
        public const float SkyFlashPosture = 0.2f;
        public const float SkyFlashRingThreshold = 0.5f;
        public const float SkyFlashRingSpeed = 0.035f;  //屏高/tick
        public const int SkyFlashRingLife = 90;
        public const float SkyChargeDecay = 0.9f;
        public const float SkyCannonSweepCharge = 0.6f;

        public static readonly Vector2 SkyPlanetCenter = new Vector2(0.74f, 0.30f);  //屏幕 UV
        public const float SkyPlanetRadius = 0.22f;  //屏高比例
        public const float SkyPlanetParallax = 0.02f;
        public const float SkyPlanetSpin = 1f / 50f;  //星球自转(圈/秒)
        public const float SkyRingSpin = 1f / 35f;  //碎屑环绕行(圈/秒)
        public const float SkyStarParallaxFar = 0.03f;
        public const float SkyStarParallaxNear = 0.08f;
        public const float SkyNebulaParallax = 0.05f;
        public const float SkyGridCell = 0.055f;  //六边形格边长(屏高比例)
        public static float SkyGridAlpha(int phase) => phase >= 3 ? 0.08f : phase >= 2 ? 0.055f : 0.03f;
        public static float SkyGridBossRadius(int phase) => phase >= 3 ? 0.42f : phase >= 2 ? 0.32f : 0.24f;
        public const float SkyTileTintAmount = 0.5f;
        public const float SkyFocusDim = 0.3f;
        public const float SkyFocusRadius = 0.45f;
    }
}
