using CalamityEntropy.Core.CalamityRef;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.Core
{
    /// <summary>灵泉数值配置表(魂环参数见 SpiritRing)</summary>
    internal static class SpiritFountainDirector
    {
        //实体定义

        /// <summary>本体占位碰撞盒(不参与碰撞判定)</summary>
        public const int BodySize = 64;
        /// <summary>接触伤害基数(专家 +10,大师 +4)</summary>
        public const int BaseDamage = 520;
        public const int DamageExpertBonus = 10;
        public const int DamageMasterBonus = 4;
        /// <summary>血量上限(本体常年 dontTakeDamage,伤害由魂环经 realLife 转发)</summary>
        public const int LifeMax = 9000000;
        public const float Value = 100000f;
        public const float VoidTouchDR = 0.9f;
        public const float DamageMul = 0.1f;
        public const float MasterScale = 1.12f;
        public const int TimeLeftMul = 12;

        //魂环数量

        /// <summary>魂环基数(专家/大师/复仇/死亡各 +2,getGood/天顶各 +4)</summary>
        public const int SpiritCountBase = 10;
        public const int SpiritCountDifficultyBonus = 2;
        public const int SpiritCountWorldBonus = 4;

        public static int SpiritCount() {
            int count = SpiritCountBase;
            if (Main.expertMode) {
                count += SpiritCountDifficultyBonus;
            }
            if (Main.masterMode) {
                count += SpiritCountDifficultyBonus;
            }
            if (CECal.IsRevengeance) {
                count += SpiritCountDifficultyBonus;
            }
            if (CECal.IsDeathMode) {
                count += SpiritCountDifficultyBonus;
            }
            if (Main.getGoodWorld) {
                count += SpiritCountWorldBonus;
            }
            if (Main.zenithWorld) {
                count += SpiritCountWorldBonus;
            }
            return count;
        }

        //阶段阈值(每帧按血量比例重算,1~7)

        public const float Phase1_2 = 0.9f;
        public const float Phase1_3 = 0.75f;
        public const float Phase2_1 = 0.66f;
        public const float Phase2_2 = 0.44f;
        public const float Phase3_1 = 0.33f;
        public const float Phase3_2 = 0.15f;

        /// <summary>转阶段门槛(阶段号大于此值即血量跌破 Phase2_1)</summary>
        public const int PhaseTransThreshold = 3;

        public static int PhaseFor(NPC npc) {
            int phase = 1;
            float p = (float)npc.life / npc.lifeMax;
            if (p < Phase1_2) {
                phase++;
            }
            if (p < Phase1_3) {
                phase++;
            }
            if (p < Phase2_1) {
                phase++;
            }
            if (p < Phase2_2) {
                phase++;
            }
            if (p < Phase3_1) {
                phase++;
            }
            if (p < Phase3_2) {
                phase++;
            }
            return phase;
        }

        //难度系数

        /// <summary>按难度与种子叠加(除法控射速,乘法控摇摆)</summary>
        public static float Enrage() {
            float enrage = 1f;
            if (Main.masterMode) {
                enrage += 0.2f;
            }
            else if (Main.expertMode) {
                enrage += 0.1f;
            }
            if (CECal.IsDeathMode) {
                enrage += 0.2f;
            }
            else if (CECal.IsRevengeance) {
                enrage += 0.1f;
            }
            if (Main.zenithWorld) {
                enrage += 0.3f;
            }
            else if (Main.getGoodWorld) {
                enrage += 0.15f;
            }
            return enrage;
        }

        //全局参数

        /// <summary>状态超时上限(帧,SpiritSlicing 覆写为不限)</summary>
        public const int StateTimeoutFrames = 3600;
        /// <summary>单帧状态链上限</summary>
        public const int MaxChainStepsPerFrame = 8;
        /// <summary>弹幕伤害除数(NPC.damage / 6 整数除法后再乘倍率)</summary>
        public const int ProjDamageDivisor = 6;
        public const float ProjKnockback = 3f;

        //双柱魂乱判定与烟雾

        /// <summary>柱子透明度超过此值触发魂乱</summary>
        public const float ColumnBuffAlphaGate = 0.1f;
        public const float ColumnBuffLineHalfLength = 2000f;
        public const float ColumnBuffLineWidth = 100f;
        public const int ColumnBuffDuration = 10;

        public const int ColumnSmokeLoop = 90;
        public const float ColumnSmokeAlong = 1600f;
        public const float ColumnSmokeAcross1 = 40f;
        public const float ColumnSmokeAcross2 = 100f;
        /// <summary>屏心粒子裁剪半径(px)</summary>
        public const float ColumnSmokeCullRadius = 3200f;
        public const float ColumnSmokeColorMul = 3f;
        public const float ColumnSmokeScaleMin = 0.1f;
        public const float ColumnSmokeScaleMax = 0.2f;
        public const int ColumnSmokeLife = 50;
        public const float ColumnGlowColorMul = 2f;
        public const float ColumnGlowScaleMin = 0.6f;
        public const float ColumnGlowScaleMax = 0.8f;
        public const float ColumnGlowVelRadius = 6f;
        public const int ColumnGlowLife = 28;

        //脱战与眼睛

        /// <summary>无有效目标脱战帧数</summary>
        public const int DeactiveFrames = 600;
        /// <summary>脱战判定框半边长(格)</summary>
        public const int DespawnBoxTiles = 150;
        public const int DespawnPlayerBox = 10;
        public const float EyeAlphaLerp = 0.04f;
        public const float EyeAlphaIdle = 0.6f;

        //出场演出

        /// <summary>聚魂倒计时(帧,期间暂停 aiTimer 与帧末收尾)</summary>
        public const int GatheringFrames = 300;
        public const int GatheringShineFrame = GatheringFrames;
        public const float GatheringShineScale1 = 5f;
        public const float GatheringShineScale2 = 3.6f;
        public const int GatheringShineLife = 320;
        /// <summary>倒计时低于此值停止生成归魂粒子</summary>
        public const int GatheringSpiritStopAt = 70;
        public const float GatheringSpiritChanceBase = 0.2f;
        public const float GatheringSpiritChanceOffset = 100f;
        public const float GatheringSpiritChanceSpan = 200f;
        public const float GatheringSpiritRadius = 1600f;
        public const float GatheringSpiritSwirl = 2.7f;
        public const float GatheringSpiritScatter = 0.4f;
        public const float GatheringSpiritSpeedMin = 12f;
        public const float GatheringSpiritSpeedMax = 16f;

        /// <summary>档案馆坐标有效阈值(无效时退回目标玩家位置)</summary>
        public const float ArchivePosValidX = 10f;

        public const int SpawnStareStartFrame = 40;
        public const float SpawnStareLerp = 0.08f;
        /// <summary>眼睛透明度达此值后本体开始显形</summary>
        public const float SpawnEyeAlphaGate = 0.6f;
        public const float SpawnEyeAlphaStep = 0.01f;
        public const float SpawnOpacityStep = 0.025f;
        public const float SpawnColumnAlphaFactor = 0.6f;
        public const int SpawnSlowDownFrame = 140;
        public const float SpawnFountainSpeedTarget = 4f;
        public const float SpawnFountainSpeedLerp = 0.06f;
        /// <summary>出场演出总帧数(结束时定格并放出魂环)</summary>
        public const int SpawnEndFrame = 200;
        public const float SpawnEndColumnAlpha = 0.6f;
        public const float SpawnEndEyeAlpha = 0.6f;
        public const float SpawnFlashFrames = 90f;
        public const float SpawnFlashWidth = 24f;
        public const int SpawnFlashParabolaPower = 4;

        //横扫柱

        public const float MovingFountainSpeedTarget = 8f;
        public const float MovingFountainSpeedLerp = 0.06f;
        public const float MovingSwayStep = 0.01f;
        public const float MovingAmpLerp = 0.004f;
        /// <summary>柱子横向摆幅(px)</summary>
        public const float MovingSwayRange = 1800f;
        public const float MovingOffsetLerp = 0.2f;
        /// <summary>起始帧跳过位移倾角(避开初帧噪声)</summary>
        public const int MovingTiltStartFrame = 3;
        public const float MovingTiltFactorZenith = -0.01f;
        public const float MovingTiltFactor = -0.006f;
        public const float MovingTiltPhaseFactor = 0.02f;
        public const float MovingColumnAlpha = 0.45f;
        public const float MovingColumnAlphaLerp = 0.06f;

        /// <summary>一阶段随机魂弹:间隔 20/enrage 帧,初速 6</summary>
        public const float MovingP1Interval = 20f;
        public const float MovingP1Speed = 6f;
        /// <summary>二阶段对射魂弹:间隔 16/enrage 帧,初速 8</summary>
        public const float MovingP2Interval = 16f;
        public const float MovingP2Speed = 8f;
        public const float MovingP2Phase = 0.04f;
        public const float MovingP2Ai1 = 0.4f;
        /// <summary>三阶段八向向心齐射:间隔 80/enrage 帧,半径 2200/enrage,初速 16</summary>
        public const float MovingP3Interval = 80f;
        public const float MovingP3SweepEnd = 350f;
        public const float MovingP3SweepStep = 45f;
        public const float MovingP3Phase = 0.04f;
        public const float MovingP3Radius = 2200f;
        public const float MovingP3Speed = 16f;
        public const float MovingP3Ai1 = 1f;
        public const float MovingP3Ai2 = 1f;
        public const float MovingP3LineStep = 0.025f;
        public const float MovingP3LineVelFactor = 0.03f;
        public const float MovingP3LineScatter = 8f;
        public const int MovingP3LineLife = 100;
        public const float MovingP3LineScaleMin = 1.4f;
        public const float MovingP3LineScaleMax = 2f;
        /// <summary>本体可被直接攻击的最低阶段号</summary>
        public const int MovingDamageablePhase = 3;
        public const int MovingDuration = 700;

        //魂环回旋

        public const float BoomerangIdleFreq = 0.02f;
        public const float BoomerangIdleAmp = 100f;
        public const float BoomerangOffsetLerp = 0.03f;
        /// <summary>进度递增起始帧</summary>
        public const int BoomerangChargeStartFrame = 80;
        public const float BoomerangStepP3 = 0.005f;
        public const float BoomerangStep = 0.003f;
        /// <summary>三阶段/常态回旋进度上限(魂环按 Index 依次脱柱)</summary>
        public const float BoomerangLimitP3 = 1.66f;
        public const float BoomerangLimit = 1.36f;
        public const int BoomerangPhase3 = 3;

        //激光与环泉

        /// <summary>柱子偏移回收衰减</summary>
        public const float ColumnRetractDamp = 0.9f;
        public const int LasersDuration = 460;
        public const int RingFountainsDuration = 280;

        //转阶段

        public const float TransColumn2Alpha = 0.45f;
        public const float TransColumn2AlphaLerp = 0.04f;
        /// <summary>状态内额外自增 aiTimer,实际约 71 帧</summary>
        public const int TransDuration = 140;

        //十字斩(终局循环)

        /// <summary>单轮斩击周期(90 + 42 帧)</summary>
        public const int SlicingBeat = 90;
        public const int SlicingGap = 42;
        public const int SlicingPeriod = SlicingBeat + SlicingGap;
        /// <summary>两柱行程端点(px,正负由服务端随机)</summary>
        public const float SlicingReach = 1400f;
        public const float SlicingOffsetLerp = 0.056f;
        public const int SlicingFlipPhase = SlicingBeat;
        /// <summary>达到此帧后在周期前 40 帧窗口内重置循环</summary>
        public const int SlicingLoopAfter = 800;
        public const int SlicingLoopWindow = 40;
        public const int SlicingInitFrame = 1;
    }
}
