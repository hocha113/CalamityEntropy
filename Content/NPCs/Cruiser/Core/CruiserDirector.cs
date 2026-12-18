using CalamityEntropy.Core.CalamityRef;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Cruiser.Core
{
    /// <summary>巡游者数值配置</summary>
    internal static class CruiserDirector
    {
        //全局

        public const int StateTimeoutFrames = 1800;  //状态兜底超时(帧)
        public const int VoidTouchHitFrames = 180;  //命中虚空之触(帧)
        public const float ZenithDamageMult = 0.6f;  //天顶剑对全段伤害倍率
        public const float CelestialSlimeDamageMult = 0.5f;  //星辰史莱姆黑洞/激光伤害倍率
        public const float SatelliteExplosionDamageMult = 0.9f;  //卫星杖耀斑爆炸伤害倍率
        public const float GelstarDamageMult = 0.9f;  //寰宇折跃对全段伤害倍率
        public const int IntroFrames = 280;  //登场窗(帧),与 VoidBottleThrow 寿命对齐
        public const int DespawnNoTargetFrames = 190;  //无目标累计脱战(帧,不清零)
        public const float NoTargetRise = -1f;  //无目标上浮加速度
        public const int Phase2LifeDivisor = 2;  //整数除法 life < lifeMax / 2 转二阶段

        //基础属性

        public const int Width = 96;
        public const int Height = 96;
        public const int WidthPhase2 = 156;
        public const int HeightPhase2 = 156;
        //转阶段保留链序 5~8 体节并缩到此尺寸,8 以上移除
        public const int SegmentSizePhase2 = 26;
        public const int SegmentKeepMaxIndex = 8;
        public const int SegmentShrinkMinIndex = 4;

        public const int BaseDamage = 225;  //225/450/675
        //难度伤害加成(加法叠加)
        public const int DamageExpert = 0;
        public const int DamageMaster = 0;
        public const int DamageDeath = 4;
        public const int DamageRevenge = 2;
        private const int ProjSourceBase = 200;
        private const int ProjSourceExpert = 4;
        private const int ProjSourceMaster = 4;

        /// <summary>弹幕伤害换算基值,与接触伤害脱钩</summary>
        public static int ScaledProjBase(int currentDamage) {
            if (currentDamage <= 0) {
                return 0;
            }
            int raw = ProjSourceBase;
            if (Main.expertMode) {
                raw += ProjSourceExpert;
            }
            if (Main.masterMode) {
                raw += ProjSourceMaster;
            }
            if (CECal.IsDeathMode) {
                raw += DamageDeath;
            }
            else if (CECal.IsRevengeance) {
                raw += DamageRevenge;
            }
            return (int)(raw * Main.GameModeInfo.EnemyDamageMultiplier);
        }

        public const int Defense = 80;
        public const int DefensePhase2 = 50;

        public const int LifeMax = 1200000;
        public const int LifeMaxGetGoodBonus = 750000;
        public const float Value = 100000f;

        public const float ScaleMaster = 1.05f;
        public const float ScaleGetGood = 1.3f;
        public const float ScaleZenith = 1.5f;

        public const float VoidTouchDR = 0.9f;  //虚空侵蚀减伤
        public const float VoidTouchDRPhase2 = 0.4f;

        //承伤系数起手值与每帧回升量(上限 1)
        public const float DamageMulStart = 0.1f;
        public const float DamageMulRamp = 1f / 10000f;

        //头体尾共用减伤
        public const float DRPhase1 = 0.48f;
        public const float DRPhase2 = 0.36f;
        public const float HitRecordDecay = 0.09f;  //重复命中衰减每帧回归比例

        //链条骨架

        //实际生成 length + 1 节(含尾节)
        public const int ChainSegments = 20;
        public const int ChainSegmentsDeathBonus = 4;
        public const int ChainSegmentsRevengeBonus = 3;
        public const int ChainSegmentsZenith = 10;

        public const int ChainSpacing = 80;  //骨节间距(乘 scale)
        public const float ChainRotateRate = 0.12f;  //ChainFollow poseWeightBase
        public const int SegmentWarmupFrames = 5;  //体节暖机帧数
        public const float RigSnapDistance = 1200f;  //瞬移拉直阈值(乘 scale),高于冲刺单帧位移

        //战场半径

        public const float ArenaRadiusStart = 6000f;
        public const float ArenaRadiusTargetStart = 2900f;
        public const float ArenaRadiusLerp = 0.001f;
        public const float ArenaRadiusEngaged = 12000f;
        public const float ArenaRadiusPhaseTrans = 6000f;
        public const int ArenaDebuffFrames = 5;  //越界虚空侵蚀续期(帧)
        public const int LegacySkyTimer = 30;

        //天空演出

        public const float SkyIntroCap = 0.6f;
        public const float SkyIntroDivisor = 280f;
        public const float SkyAgitationDivisor = 122f;
        public const int SkyIntroBurstBolts = 4;
        public const int SkyPhaseTransBurstBolts = 6;

        //死亡演出

        public const int DeathAnmFrames = 200;
        public const float DeathCamRamp = 0.025f;  //镜头推近每帧步长,满 1 切到 Hold
        public const float DeathCamHold = 24f;
        public const float DeathSpeedFloor = 6f;
        public const float DeathDrag = 0.96f;
        public const float DeathWhiteRamp = 1f / 160f;
        public const int DeathBurstInterval = 6;  //爆闪粒子间隔(帧)
        public const int DeathVoidParticles = 86;
        public const float DeathVoidScatter = 16f;
        public const float DeathVoidDrag = 0.97f;
        public const float DeathShake = 16f;

        //嘴部绘制

        public const float MouthOpenFar = 900f;
        public const float MouthOpenNear = 50f;
        public const float MouthOpenRate = 7f;
        public const float BiteTriggerSpeedFloor = 30f;
        public const float BiteTriggerFactor = 4.6f;
        public const float BiteCloseRate = -12f;
        public const float MouthDecay = 0.9f;
        public const float MouthMin = -48f;

        //尾鞭与尾部新星

        public const float WhipLaunchSpeed = 12f;  //起手角速度,每帧减 WhipDecel,落负触发新星
        public const float WhipDecel = 1.5f;
        public const float FlagellumRestNumerator = 100f;
        public const float FlagellumRestSpeedFactor = 3f;
        public const float FlagellumRestScale = 5f;
        public const float FlagellumLerp = 0.1f;

        public const int NovaNum = 8;  //基础环数
        public const int NovaCounts = 3;  //每环数量
        public const float NovaSpeed = 9f;
        public const float NovaRingSpeedDecay = 0.7f;
        public const float NovaTailOffset = 172f;  //相对尾节后方偏移(乘 scale)
        public const float NovaStarDamageDivisor = 6.5f;
        public const float NovaStarKnockback = 1f;
        public const float NovaExplodeDamageDivisor = 6f;
        public const float NovaExplodeKnockback = 0f;
        public const float NovaZenithSpeedFactor = 3f;
        public const int NovaZenithCountMin = 3;
        public const int NovaZenithCountMax = 10;
        public const float NovaClapPitch = 1.4f;

        /// <summary>新星难度折算;专家/大师叠加在复仇/死亡之上,顺序不可换</summary>
        public static void NovaScale(ref int num, ref int counts, ref float speed) {
            if (CECal.IsRevengeance) {
                num = 11;
                counts = 4;
                speed = 12f;
            }
            if (CECal.IsDeathMode) {
                num = 11;
                counts = 5;
                speed = 18f;
            }
            if (Main.expertMode) {
                num += 2;
                speed *= 1.25f;
            }
            if (Main.masterMode) {
                num += 2;
                counts += 1;
                speed *= 1.4f;
            }
        }

        public const int NovaAroundCountsDelta = -2;  //绕飞吐星新星环数修正
        public const float NovaAroundSpeedFactor = 0.45f;

        //二阶段尾焰

        public const float ExhaustNozzleBack = 60f;
        public const int ExhaustCount = 4;
        public const float ExhaustOpacity = 1.6f;
        public const float ExhaustFade = 0.013f;
        public const float ExhaustJitterX = 0.3f;
        public const float ExhaustJitterY = 1.3f;

        //弹幕通用

        public const float ProjDamageDivisor = 6.9f;  //Shoot 伤害除数(owner 传 -1)
        public const float ProjKnockback = 3f;

        //TryToClosePlayer

        public const float CloseInSpeedCap = 36f;
        public const float CloseInAccel = 1.02f;
        public const float CloseInRemapNear = 0f;
        public const float CloseInRemapFar = 700f;
        public const float CloseInThrustNear = 1f;
        public const float CloseInThrustFar = 3f;
        public const float CloseInDragNear = 0.98f;
        public const float CloseInDragFar = 0.97f;
        public const float CloseInAimRemapFar = 1000f;
        public const float CloseInAimLerpNear = 0f;
        public const float CloseInAimLerpFar = 0.1f;
        public const int CloseInDuration = 600;
        public const float CloseInHandoffDistance = 700f;

        //StayAwayAndShootVoidStar

        public const float StayAwaySpeedCap = 30f;
        public const float StayAwayAccel = 1.1f;
        public const float StayAwayDrag = 0.97f;
        public const int StayAwayWhipCue = 90;  //尾鞭触发帧
        public const int StayAwayTurnStart = 70;
        public const float StayAwayTurnLerp = 0.02f;
        public const float StayAwayTurnAccel = 1.02f;
        public const int StayAwayPushStart = 120;
        public const float StayAwayPushAccel = 1.046f;
        public const float StayAwayPushThrust = 0.1f;
        public const float StayAwayPushLerp = 0.03f;
        public const float StayAwayPushDrag = 0.998f;
        public const int StayAwayDuration = 140;

        //AroundPlayerAndShootVoidStar

        public const float AroundOrbitRadius = 600f;
        public const float AroundOrbitAngle = 0.6f;  //弧度
        public const float AroundThrust = 3f;
        public const float AroundDrag = 0.98f;
        public const int AroundWhipInterval = 40;  //帧
        public const int AroundDuration = 40 * 8 + 30;

        //EnergyBall

        public const float EnergyBallDamageMult = 1.15f;
        public const int EnergyBallDuration = 240;
        public const float EnergyBallFarDistance = 1000f;
        public const float EnergyBallThrustFar = 4f;
        public const float EnergyBallThrustNear = 1f;
        public const float EnergyBallDrag = 0.92f;

        //VoidResidue

        public const int ResidueMouthOpenUntil = 80;
        public const int ResidueMouthCloseUntil = 100;
        public const float ResidueMouthOpenRate = -4.8f;
        public const float ResidueMouthCloseRate = 5f;
        public const int ResidueSoundFrame = 2;
        public const float ResidueSoundPitch = 0.8f;
        public const float ResidueApproachDistance = 1000f;
        public const float ResidueFarDrag = 0.95f;
        public const float ResidueFarThrust = 4f;
        public const float ResidueNearDrag = 0.92f;
        public const float ResidueNearThrust = 0.36f;
        public const int ResidueBurstFrame = 80;
        public const int ResidueBurstCount = 80;
        public const float ResidueBurstSpeed = 24f;
        public const float ResidueBurstSpread = 2f;  //弧度
        public const float ResidueBurstSpeedMin = 0.2f;
        public const float ResidueBurstSpeedMax = 1f;
        public const float ResidueDamageMult = 0.8f;
        public const int ResidueLungeStart = 140;
        public const float ResidueLungeThrust = 6f;
        public const float ResidueLungeDrag = 0.98f;
        public const int ResidueDuration = 200;

        //VoidSpike

        public const float SpikeSpeedTarget = 46f;
        public const float SpikeSpeedLerp = 0.08f;
        public const float SpikeTurnRate = 0.0376f;
        public const int SpikeRingFrameA = 40;
        public const int SpikeRingFrameB = 60;
        public const int SpikeRingFrameC = 80;
        public const int SpikeRingFrameD = 100;
        public const float SpikeRingAngleStep = 30f;  //度
        public const float SpikeRingSpeed = 5f;
        public const int SpikeDuration = 150;

        //BiteAndDash

        public const float BiteGrabOffset = 160f;
        public const float BiteGrabRange = 160f;
        public const float BiteApproachDrag = 0.9f;
        public const float BiteApproachThrust = 6f;
        public const int BiteDragFrames = 20;
        public const float BiteMouthRate = -5f;
        public const float BiteDragSpeedTarget = 80f;
        public const float BiteDragSpeedLerp = 0.2f;
        public const int BiteImmuneFrames = 12;
        public const float BiteWallProbe = 360f;  //前方撞墙探测(px),命中跳过甩出
        public const int BiteWallSkipTo = 60;
        public const float BiteLaunchProbe = 80f;
        public const float BiteLaunchSpeedMult = 1.6f;
        public const int BiteAntiGravFrames = 100;
        public const int BiteSlashRows = 18;
        public const int BiteSlashColumns = 7;
        public const float BiteSlashSpacing = 300f;
        public const float BiteSlashAngleStep = 0.125f;  //弧度
        public const float BiteSlashSelfDrag = 0.3f;
        public const float BiteOrbitRadius = 1600f;
        public const float BiteOrbitAngle = 0.6f;
        public const float BiteOrbitThrust = 1f;
        public const float BiteOrbitDrag = 0.98f;
        public const int BiteDuration = 120;

        //AroundSpawnVoidBomb

        public const float BombSpeedTarget = 32f;
        public const float BombSpeedLerp = 0.08f;
        public const float BombTurnRate = 0.022f;
        public const int BombWindow = 180;
        public const int BombInterval = 7;
        public const float BombScatter = 8f;
        public const float BombLead = 20f;
        public const int BombDuration = 340;

        //Cruise

        public const float CruiseSpeedTarget = 40f;
        public const float CruiseSpeedLerp = 0.2f;
        public const float CruiseThrust = 0.1f;
        public const float CruiseAimLerp = 0.058f;
        public const float CruiseDrag = 0.998f;
        public const int CruiseRollStart = 100;  //之后每帧 1/CruiseRollChance 收招
        public const int CruiseRollChance = 150;
        public const int CruiseHardEnd = 200;

        //SplittingVoidStar

        public const int SplitMouthOpenUntil = 100;
        public const int SplitMouthCloseUntil = 120;
        public const float SplitMouthOpenRate = -4.8f;
        public const float SplitMouthCloseRate = 5f;
        public const int SplitSoundFrame = 20;
        public const float SplitSoundPitch = 1.05f;
        public const float SplitApproachDistance = 900f;
        public const float SplitFarDrag = 0.95f;
        public const float SplitFarThrust = 1f;
        public const float SplitNearDrag = 0.94f;
        public const float SplitNearThrust = 0.26f;
        public const int SplitBurstFrame = 100;
        public const int SplitBurstCount = 80;
        public const float SplitBurstSpeed = 24f;
        public const float SplitBurstSpread = 2f;
        public const float SplitBurstSpeedMin = 0.2f;
        public const float SplitBurstSpeedMax = 1f;
        public const float SplitDamageMult = 0.75f;
        public const int SplitDuration = 140;

        //QuickDash

        public const int QuickDashThrustFrames = 38;
        public const float QuickDashThrust = 3.5f;
        public const float QuickDashChaseDrag = 0.97f;
        public const float QuickDashChaseThrust = 1.4f;
        public const int QuickDashDuration = 100;

        //VoidLaser

        public const int LaserAimFrames = 35;  //前 35 帧追瞄,大于 36 帧发射
        public const int LaserActiveFrom = 36;
        public const float LaserAimRotateRate = 0.16f;
        public const float LaserAimLeadFrames = 46f;
        public const float LaserLeadFactor = 0.8f;
        public const float LaserAimDrag = 0.96f;
        public const float LaserAimBackThrust = -0.4f;
        public const int LaserCycle = 46;  //每轮帧数
        public const int LaserCycles = 6;
        public const float LaserLeadHigh = 42f;  //每轮开火帧随轮次线性收至 Low
        public const float LaserLeadLow = 18f;
        public const float LaserWarnScaleBig = 1.8f;
        public const float LaserWarnScaleSmall = 0.8f;
        public const float LaserBeamSpeed = 10f;
        public const float LaserDashDistanceBonus = 1400f;
        public const float LaserDashDivisorBase = 45f;
        public const int LaserCycleBrakeFrame = 45;
        public const float LaserCycleBrakeSpeed = 4f;
        public const int LaserWarningAimFrames = 31;

        //PhaseTransing

        public const int PhaseTransFrames = 122;  //由 phaseTrans 计数
        public const int PhaseTransClearWindow = 60;
        public const float PhaseTransAlphaDecay = 0.967f;
        public const float PhaseTransAlphaRise = 0.02f;
        public const float PhaseTransSpeedFloor = 8f;
        public const float PhaseTransAccel = 1.01f;
        public const float PhaseTransDrag = 0.98f;
        public const float PhaseTransParticleScatter = 6f;
        public const float PhaseTransParticleOpacityMin = 0.2f;
        public const float PhaseTransParticleOpacityMax = 1.4f;
        public const int PhaseTransDrawSwitch = 120;  //二阶段贴图切换门槛

        //绘制常数

        //二阶段遍历 0~8 号骨节,跳过 0 与 2 号
        public const int P2BodyNodeCount = 9;
        public const int P2BodySkipA = 0;
        public const int P2BodySkipB = 2;
        public const float P2JawOffset = 54f;
        public const float P2JawRotFactor = 0.8f;
        public const float P2JawOriginX = 28f;
        public const float P2JawOriginY = 20f;
        public const float P1JawOffset = 42f;
        public const float P1JawOriginX = 58f;
        public const float P1JawTexHeight = 74f;  //改颌骨贴图尺寸须同步
        public const float P2JawTexHeight = 66f;
        public const float FlagellumDrawOffset = 36f;
        public const float FlagellumBaseAngle = 180f;  //度
        public const float FlagellumTexHeight = 12f;
        public const float WarningLerpPhase1 = 0.064f;
        public const float WarningLerpPhase2 = 0.2f;
        public const float WarningVisibleThreshold = 0.002f;
        public const float WarningCloseInDistance = 1200f;
        public const float WarningLength = 20f;
        public const float WarningWidthOuterP1 = 0.6f;
        public const float WarningWidthOuterP2 = 0.8f;
        public const float WarningWidthInnerP1 = 0.5f;
        public const float WarningWidthInnerP2 = 0.65f;
        public const float WarningOpacity = 0.7f;

        //出招轮换

        //6 号和 19 号为哨兵槽,见 CruiserRotation
        public static readonly CruiserStateIndex[] Phase1 =
        {
            CruiserStateIndex.TryToClosePlayer,             //0
            CruiserStateIndex.StayAwayAndShootVoidStar,     //1
            CruiserStateIndex.TryToClosePlayer,             //2
            CruiserStateIndex.StayAwayAndShootVoidStar,     //3
            CruiserStateIndex.TryToClosePlayer,             //4
            CruiserStateIndex.StayAwayAndShootVoidStar,     //5
            CruiserStateIndex.PhaseTransing,                //6  哨兵:退格 or 骰招
            CruiserStateIndex.TryToClosePlayer,             //7
            CruiserStateIndex.StayAwayAndShootVoidStar,     //8
            CruiserStateIndex.TryToClosePlayer,             //9
            CruiserStateIndex.StayAwayAndShootVoidStar,     //10
            CruiserStateIndex.TryToClosePlayer,             //11
            CruiserStateIndex.StayAwayAndShootVoidStar,     //12
            CruiserStateIndex.AroundPlayerAndShootVoidStar, //13
            CruiserStateIndex.StayAwayAndShootVoidStar,     //14
            CruiserStateIndex.TryToClosePlayer,             //15
            CruiserStateIndex.StayAwayAndShootVoidStar,     //16
            CruiserStateIndex.TryToClosePlayer,             //17
            CruiserStateIndex.StayAwayAndShootVoidStar,     //18
            CruiserStateIndex.PhaseTransing,                //19 哨兵:同 6 号
        };

        /// <summary>二阶段 10 槽,纯确定性序列</summary>
        public static readonly CruiserStateIndex[] Phase2 =
        {
            CruiserStateIndex.VoidSpike,            //0
            CruiserStateIndex.AroundSpawnVoidBomb,  //1
            CruiserStateIndex.VoidSpike,            //2
            CruiserStateIndex.SplittingVoidStar,    //3
            CruiserStateIndex.QuickDash,            //4
            CruiserStateIndex.VoidSpike,            //5
            CruiserStateIndex.VoidLaser,            //6
            CruiserStateIndex.VoidResidue,          //7
            CruiserStateIndex.Cruise,               //8
            CruiserStateIndex.BiteAndDash,          //9
        };
    }
}
