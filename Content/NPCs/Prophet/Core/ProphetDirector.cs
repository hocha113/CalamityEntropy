using CalamityEntropy.Core.CalamityRef;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Prophet.Core
{
    /// <summary>先知常量与轮换配置</summary>
    internal static class ProphetDirector
    {
        //难度系数

        /// <summary>难度系数(先加后乘,血越满越快)</summary>
        public static float Difficult(NPC npc) {
            float difficult = 1;
            if (Main.expertMode) {
                difficult += 0.06f;
            }
            if (Main.masterMode) {
                difficult += 0.06f;
            }
            if (CECal.IsRevengeance) {
                difficult += 0.1f;
            }
            if (CECal.IsDeathMode) {
                difficult += 0.1f;
            }
            if (Main.getGoodWorld) {
                difficult += 0.15f;
            }
            if (Main.zenithWorld) {
                difficult += 0.15f;
            }
            difficult *= 1 + ((float)npc.life / npc.lifeMax) * 0.2f;
            return difficult;
        }

        //全局

        public const int StateTimeoutFrames = 1800; //帧,超时保底
        public const int SpawnAnimFrames = 120; //帧,出生免伤期
        public const float SpawnAnimRotation = -MathHelper.PiOver2; //出生朝向(正上)
        public const int SpawnAnimDrawFrames = 60; //帧,<此值绘本体
        public const float NoTargetRiseAccel = 0.8f; //无目标上浮加速度
        public const float NoTargetDrag = 0.96f;
        public const int NoTargetDespawnFrames = 180; //帧,无目标离场
        public const int Phase2LifeDivisor = 2; //二阶段血线(life < lifeMax / 2)
        public const int Defense = 30;
        public const int SoulDisorderFrames = 6 * 60; //帧,灵魂紊乱时长(不随难度放大)

        //减伤

        public const float BaseDamageReduction = 0.10f;
        public const float DrRampInitial = 0.26f; //初始附加减伤
        public const float DrRampDecayPerFrame = 0.5f / (160 * 60); //每帧衰减(160秒减0.5)
        public const float DamageReductionLaser = 0.50f; //大激光基础减伤
        public const float DamageReductionNormal = 0.12f; //常规基础减伤

        public static float DamageReductionFor(ProphetStateIndex state, float drRamp)
            => (state == ProphetStateIndex.GrandLaser ? DamageReductionLaser : DamageReductionNormal) + drRamp;

        //鳍与骨架

        public const float DrawRotateRate = 0.1f; //绘制朝向收敛速率
        public const float FinPhaseSpeedFactor = 0.001f; //鳍相位速度系数
        public const float FinPhaseBase = 0.008f; //鳍相位基础增量
        public const float FinSwingRise = 0.4f; //前40%缓升,后60%回落
        public const float Wing1RestAngle = 1f; //外翅静息角(rad)

        //尾巴骨架见 Assets/Rigs/Prophet.rig.json(damping=0.9防甩到前方,ring挂tail8约后194px)

        public const float TrailPointForward = 60f; //px,尾焰取点前偏(速长+60)
        public const float TrailSpawnScale = 7f;
        public const int TrailMaxLength = 14;
        public const int TrailKeepAlive = 13; //帧
        public const float TeleportSparkleScale = 5.6f;

        //轮换

        public const int AttackIndexMax = 7; //八槽循环(0-7)
        public const int AttackIndexStart = -1; //首抽自增落0号槽

        /// <summary>仅服务端调用,4/6/7号槽随机二选一</summary>
        public static ProphetStateIndex AttackFor(int slot) {
            switch (slot) {
                case 0: return ProphetStateIndex.RuneVolley;
                case 1: return ProphetStateIndex.RuneTorrentFan;
                case 2: return ProphetStateIndex.VoidSpike;
                case 3: return ProphetStateIndex.Dash;
                case 4: return Main.rand.NextBool() ? ProphetStateIndex.RuneOrb : ProphetStateIndex.RuneImpact;
                case 5: return ProphetStateIndex.RuneDagger;
                case 6: return Main.rand.NextBool() ? ProphetStateIndex.RuneCluster : ProphetStateIndex.RapidTorrent;
                case 7: return Main.rand.NextBool() ? ProphetStateIndex.GrandLaser : ProphetStateIndex.AltRuneCharge;
            }
            return ProphetStateIndex.RuneVolley;
        }

        /// <summary>各招式持续帧数(选招当帧满值执行,帧末自减)</summary>
        public static int DurationFor(ProphetStateIndex state) {
            switch (state) {
                case ProphetStateIndex.RuneVolley: return 240;
                case ProphetStateIndex.Dash: return 220;
                case ProphetStateIndex.RuneCluster: return 120 + 60 * 4;
                case ProphetStateIndex.RuneTorrentFan: return 100;
                case ProphetStateIndex.RapidTorrent: return 150;
                case ProphetStateIndex.RingBlink: return 245;
                case ProphetStateIndex.RuneOrb: return 142;
                case ProphetStateIndex.RuneImpact: return 280;
                case ProphetStateIndex.GrandLaser: return 560;
                case ProphetStateIndex.RuneDagger: return 160;
                case ProphetStateIndex.VoidSpike: return 320;
                case ProphetStateIndex.AltRuneCharge: return 242;
            }
            return 0;
        }

        //弹幕伤害

        public const int ProjDamageDivisor = 6; //常规弹幕 NPC.damage / 6
        public const int EyeDamageDivisor = 5; //大激光眼球 NPC.damage / 5
        public const int CrystalDamageOffset = -5; //符文晶簇 damage/6 - 5

        //等待同步包时的惯性漂移

        public const float IdleDrag = 0.98f;
        public const float IdleThrust = 1f;

        //0 四轮符文弹

        public const float VolleyDrag = 0.96f;
        public const float VolleyOrbitAccel = 0.1f; //切线绕行加速度
        public const float VolleyRotateRate = 0.6f;
        public const int VolleyActiveUntil = 30; //帧,高于此值才瞬移/开火
        public const int VolleyBlinkPeriodP1 = 60; //帧
        public const int VolleyBlinkPeriodP2 = 46; //帧
        public const float VolleyBlinkRadius = 1250f; //px,除以难度系数
        public const int VolleyFirePeriodP1 = 60; //帧
        public const int VolleyFirePeriodP2 = 50; //帧,与瞬移46帧错开
        public const int VolleyFirePhaseP1 = 56; //帧
        public const int VolleyFirePhaseP2 = 46; //帧
        public const int VolleyLayersP1 = 2; //扇形半侧层数(含中弹共3层)
        public const int VolleyLayersP2 = 3; //含中弹共4层
        public const float VolleySpreadP1 = 0.5f; //rad
        public const float VolleySpreadP2 = 0.36f; //rad
        public const float VolleyTorrentMaxSpeed = 6f; //ai[0]
        public const float VolleyTorrentAi1 = 1f; //ai[1]开启加速段
        public const float VolleyRecoil = 9f; //开火后坐

        //1 冲刺

        public const int DashBeatA = 220; //帧,第一次起手
        public const int DashBeatB = 160; //帧,第二次起手
        public const int DashBeatC = 100; //帧,第三次重击
        public const float DashLeadFrames = 12f; //帧,提前量
        public const float DashBackstepNormal = 6f; //起手反冲
        public const float DashBackstepHeavy = 16f; //重击反冲
        public const float DashThrustFramesNormal = 46f; //帧,写入ai[1]
        public const float DashThrustFramesHeavy = 80f; //帧,写入ai[1]
        public const int DashVolleyLayersHeavy = 2; //二阶段重击附加洪流半侧层数
        public const int DashVolleyLayersNormal = 1;
        public const float DashVolleySpread = 0.44f; //rad
        public const float DashVolleySpeedMult = 2f;
        public const float DashThrust = 1f; //每帧推力
        public const float DashThrustHeavyMult = 1.6f;
        public const float DashThrustPhase2Mult = 1.4f;
        public const float DashDrag = 0.98f;
        public const float DashBrakeDrag = 0.8f; //推进后急刹
        public const int DashSideBulletWindow = 64; //ai[1]<64时撒侧弹
        public const int DashSideBulletPeriodP1 = 10; //帧,除以难度系数
        public const int DashSideBulletPeriodP2 = 8; //帧,除以难度系数
        public const float DashSideBulletSpeedFactor = 0.15f; //法线方向速度系数
        public const float DashSideBulletMaxSpeed = 20f; //ai[0]
        public const int DashExitBeat = 10; //帧,撤离瞬移
        public const float DashExitRadius = 1000f; //px

        //2 符文晶簇

        public const float ClusterDrag = 0.98f;
        public const int ClusterHomeBelow = 120; //帧,低于此值向侧后方回收
        public const float ClusterHomeAngle = 0.4f; //rad
        public const float ClusterHomeRadius = 400f; //px
        public const float ClusterHomeAccel = 1f;
        public const int ClusterActiveAbove = 110; //帧,高于此值瞬移/开火
        public const int ClusterPeriod = 60; //帧
        public const int ClusterBlinkPhase = 0; //周期内瞬移余数
        public const int ClusterFirePhase = 30; //周期内开火余数
        public const float ClusterBlinkRadius = 900f; //px
        public const float ClusterLaunchSpeed = 8f;
        public const int ClusterShotsP1 = 1;
        public const int ClusterShotsP2 = 2; //第二发左右各一
        public const float ClusterSpread = 0.4f; //rad
        public const float ClusterSpeed = 20f;

        //3 双层符文洪流

        public const int TorrentFanBlinkBeat = 88; //帧
        public const int TorrentFanFireBeat = 77; //帧
        public const float TorrentFanBlinkRadius = 900f; //px
        public const int TorrentFanLayersP1 = 4; //外层半侧层数
        public const int TorrentFanLayersP2 = 6;
        public const float TorrentFanHalfLayersP1 = 5.5f; //内插层上限(0.5起)
        public const float TorrentFanHalfLayersP2 = 7.5f;
        public const float TorrentFanSpreadP1 = 0.38f; //rad
        public const float TorrentFanSpreadP2 = 0.32f; //rad
        public const float TorrentFanSpeedOuter = 0.8f;
        public const float TorrentFanSpeedInner = 0.5f;
        public const float TorrentFanMaxSpeedCenter = 6f; //ai[0]中弹
        public const float TorrentFanMaxSpeedSide = 5f; //ai[0]侧弹
        public const float TorrentFanAi1 = 1f;

        //4 速射符文洪流

        public const int RapidBlinkBeat = 149; //帧
        public const float RapidBlinkRadius = 900f; //px
        public const float RapidLaunchSpeed = 1f;
        public const int RapidWindowLow = 80; //帧,150-120空窗,119-100慢射,99-81快射
        public const int RapidFastBelow = 100; //帧
        public const int RapidSlowBelow = 120; //帧
        public const int RapidFastPeriod = 2; //帧
        public const int RapidFastSoundPeriod = 4; //帧
        public const int RapidSlowPeriod = 6; //帧
        public const float RapidFastScatterP1 = 0.1f; //rad
        public const float RapidFastScatterP2 = 0.16f; //rad
        public const float RapidFastSpeed = 1.8f;
        public const float RapidSlowScatterP1 = 0.16f; //rad
        public const float RapidSlowScatterP2 = 0.4f; //rad
        public const float RapidSlowSpeed = 1.5f;
        public const float RapidMaxSpeed = 12f; //ai[0]

        //5 连续闪现环状符文

        public const int RingBlinkUntil = 160; //帧,低于此值转普通追击
        public const int RingBlinkPeriodP1 = 4; //帧
        public const int RingBlinkPeriodP2 = 3; //帧
        public const float RingBlinkRadius = 1400f; //px
        public const float RingTorrentSpeed = 0.4f;
        public const float RingTorrentMaxSpeed = 12f; //ai[0]
        public const float RingChaseDrag = 0.96f;
        public const float RingChaseThrust = 0.5f;

        //6 符文光球

        public const int OrbBlinkBeat = 140; //帧
        public const int OrbRingBeatA = 130; //帧
        public const int OrbRingBeatB = 120; //帧,仅二阶段
        public const int OrbRingBeatC = 110; //帧,仅二阶段
        public const float OrbBlinkRadius = 800f; //px
        public const float OrbAngleStepP1 = 60f; //度(6个)
        public const float OrbAngleStepP2 = 40f; //度(9个)
        public const float OrbRingRadius = 86f; //px
        public const float OrbSparkleScale = 4f;
        public const int OrbRuneVariantMin = 1; //ai[2]贴图变体[1,12)
        public const int OrbRuneVariantMax = 12;
        public const float OrbThrust = 0.2f;
        public const float OrbDrag = 0.96f;

        //7 符文冲击

        public const int ImpactActiveAbove = 50; //帧,低于此值持续绕行
        public const int ImpactPeriod = 40; //帧,余数0-20刹车放电,21-39绕行
        public const int ImpactFireRemainder = 20; //帧
        public const float ImpactBrakeDrag = 0.94f;
        public const int ImpactLayersP1 = 2; //闪电半侧层数
        public const int ImpactLayersP2 = 4;
        public const float ImpactSpreadP1 = 0.38f; //rad
        public const float ImpactSpreadP2 = 0.32f; //rad
        public const float ImpactBoltSpeed = 16f;
        public const float ImpactOrbitRadius = 160f; //px
        public const float ImpactOrbitLerp = 0.08f;
        public const float ImpactOrbitRotate = 0.06f;

        //8 大激光

        public const float LaserDrag = 0.9f;
        public const int LaserSetupBeat = 556; //帧,清场并定位
        public const float LaserArchiveOffsetY = 80f; //px,档案馆下偏
        public const float LaserFallbackDistance = 1600f; //px,超距改落玩家旁
        public const float LaserFallbackRadius = 300f; //px
        public const int LaserPullUntil = 480; //帧,高于此值拖曳玩家
        public const float LaserPullDrag = 0.96f;
        public const float LaserAffectRadius = 2400f; //px
        public const float LaserFocusOffsetY = -80f; //px,拖人靶点偏移
        public const float LaserPullRadius = 560f; //px,超此半径触发拖曳
        public const int LaserPullImmune = 20; //帧,无敌帧
        public const float LaserPullSpeed = 10f;
        public const float LaserPullStep = 36f; //px/帧
        public const int LaserPullParticles = 8;
        public const int LaserWingWindowLow = 60; //帧,61-479回满翅膀
        public const int LaserWingWindowHigh = 480; //帧
        public const int LaserFireBeat = 480; //帧,开炮
        public const int LaserBlockedCheckSize = 250; //px,实心块检测边长
        public const int LaserAbortCountdown = 30; //帧,遇障缩短倒计时
        public const float LaserEyeSpeed = 0.7f;

        //9 符文飞匕

        public const int DaggerBlinkBeat = 160; //帧
        public const float DaggerBlinkRadiusMin = 500f; //px
        public const float DaggerBlinkRadiusMax = 600f; //px
        public const int DaggerActiveAbove = 60; //帧
        public const int DaggerPeriod = 5; //帧
        public const float DaggerScatter = 10f; //初速散布半径

        //10 虚空触手

        public const int SpikeBlinkBeat = 310; //帧
        public const float SpikeBlinkRadius = 400f; //px
        public const int SpikeActiveAbove = 140; //帧
        public const int SpikePeriodP1 = 46; //帧
        public const int SpikePeriodP2 = 36; //帧
        public const float SpikeAngleStepP1 = 36f; //度(10根)
        public const float SpikeAngleStepP2 = 30f; //度(12根)
        public const float SpikeScatter = 0.2f; //rad
        public const float SpikeSpeed = 8f;
        public const float SpikeDriftLerp = 0.008f;

        //11 异形符文冲锋

        public const int AltBlinkBeat = 239; //帧
        public const float AltBlinkRadius = 1400f; //px,除以难度系数
        public const int AltRuneBeat = 228; //帧,布阵
        public const float AltRuneAngleLimit = 358f; //度,一阶段72度5个,二阶段60度6个
        public const float AltRuneStepP1 = 72f; //度
        public const float AltRuneStepP2 = 60f; //度
        public const int AltChargeBeatA = 210; //帧
        public const int AltChargeBeatB = 140; //帧
        public const int AltChargeBeatC = 70; //帧
        public const float AltChargeLeadFrames = 8f; //帧,提前量
        public const float AltChargeFrames = 62f; //帧,写入ai[1]
        public const float AltChargeSpeedP1 = 0.86f; //一阶段倍率
        public const float AltChargeSpeedP2 = 1.1f; //二阶段倍率
        public const float AltChargeSpeedBase = 18f; //基速(×难度×阶段倍率)
        public const float AltChargeDrag = 0.99f;
        public const float AltBrakeDrag = 0.8f;
    }
}
