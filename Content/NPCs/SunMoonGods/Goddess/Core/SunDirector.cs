using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core
{
    /// <summary>太阳女神数值配置(存普通档基值,专家/大师由原版缩放)</summary>
    public static class SunDirector
    {
        //基础数值

        public const int BaseLife = 360000; //360000/720000/1080000
        public const int BaseDamage = 192; //192/384/576(FTW不可闪避)
        public const int BaseDefense = 70;
        public const float DRPhase12 = 0.10f;
        public const float DRPhase3 = 0.25f;
        public const float Phase2LifeRatio = 0.55f; //55%转二阶段
        public const float Phase3LifeRatio = 0.25f; //25%转三阶段
        public const int SunblazeBurnFrames = 90; //1.5秒烈阳灼烧(全难度固定)
        public const int SpawnGraceFrames = 24; //0.4秒弹幕生成无伤期
        public const int DanceHarmlessFrames = 30; //太阳舞生成前30帧无伤
        public const float MaxFindDistance = 6400f; //px
        public const int NoTargetDespawnFrames = 150; //帧
        public const double NoonTime = 27000.0; //正午12:00刻数

        //伤害(普通档基值,命中×2×难度1/2/3)

        public const int DmgFtw = 9999; //FTW全伤害基值
        public const int DmgLance = 60; //120/240/360
        public const int DmgPhoenix = 60; //120/240/360
        public const int DmgFlareBall = 62;
        public const int DmgPrism = 62;
        public const int DmgSolarOrb = 60; //太阳火球与公转火球(120/240/360)
        public const int DmgSunDance = 70;
        public const int DmgDawnSword = 66; //132/264/396
        public const int DmgRainbow = 70; //140/280/420
        public const int DmgDawnAfterimage = 50;
        public const int DmgJudgment = 125;

        //节奏

        public static float Pace => Main.getGoodWorld ? 0.5f : 0.75f; //间隔缩放(FTW减半)
        public static int Paced(int vanillaFrames) => System.Math.Max(0, (int)System.Math.Round(vanillaFrames * Pace));
        public static int Num17(int phase) => phase >= 2 ? 20 : 5; //尾等缩减帧
        public static int ConnectorFrames(int phase) => phase >= 3 ? Phase3Gap : Paced(phase >= 2 ? 20 : 45); //连接段帧数
        public const int Phase3Gap = 60; //帧
        public const int ConnectorDashFrames = 10; //帧
        public const float ConnectorFlySpeed = 22f;
        public const float ConnectorBlinkDistance = 1300f; //px,超距闪现
        public static readonly Vector2 DefaultAnchor = new Vector2(0f, -300f); //px,X乘侧向
        public const int ClutterThreshold = 90; //弹幕拥挤阈值
        public const int ClutterWaitMax = 30; //帧,拥挤最多多等
        public const int AttackTimeoutFrames = 60 * 14; //帧
        public const int BlinkDuration = 20; //帧,前半淡出、过半换位、后半淡入
        public const int PostBlinkGrace = 24; //帧,闪现落地无接触伤害

        public const float FollowGate = 40f; //px,招内跟随死区
        public const float FollowSpeed = 12f;
        public const float FollowAccel = 0.5f;

        //过场

        public const int EntranceDuration = 150; //帧
        public const int EntranceBurstFrame = 110; //帧,爆闪展翼
        public const float EntranceSpawnHeight = 340f; //px
        public const int ShiftDuration = 100; //帧
        public const int ShiftBurstFrame = 50; //帧,切二阶段
        public const int AscendDuration = 180; //帧
        public const int AscendBurstFrame = 120; //帧,切三阶段并展开限制圈
        public const int DeathDuration = 170; //帧
        public const int DeathNovaFrame = 120; //帧,超新星
        public const int DeathKillTolerance = 10; //帧,击杀同步容差

        //三阶段限制圈

        public const float ArenaRadius = 100f * 16f; //100格,圆心锁定转三阶段位置
        public const int ArenaBuffFrames = 30; //帧,宇宙空间增益续期
        public const float ArenaPushBack = 0.6f; //越界外向速度抵消比
        public const float ArenaInwardKick = 1.2f; //越界内推速度
        public const float ArenaHardMargin = 160f; //px,超此强制拉回圈边
        public const float ArenaRevealDistance = 60f * 16f; //60格,显形距离
        public const float ShroudStrength = 0.8f; //三阶段金光遮蔽强度

        //凤凰

        public static readonly Vector2 PhoenixAnchor = new Vector2(150f, -250f); //px,X乘侧向
        public const int PhoenixEmitFrames = 60; //帧
        public static int PhoenixTail(int phase) => Paced(90 - Num17(phase));
        public static int PhoenixCount(int phase) => phase >= 3 ? 18 : phase >= 2 ? 14 : 11;
        public const float PhoenixLaunchSpeed = 12.5f;
        public const float PhoenixFanHalfAngle = 1.25f; //rad
        public const int PhoenixGlideFrames = 30; //帧,不追踪滑行
        public const int PhoenixHomingFrames = 55; //帧,追踪窗
        public const float PhoenixTurnRate = 0.05f;
        public static float PhoenixCruiseSpeed(int phase) => phase >= 3 ? 21.25f : phase >= 2 ? 20f : 18.75f;
        public const float PhoenixMaxSpeed = 25f;
        public const int PhoenixLife = 190; //帧
        public const int PhoenixTrailLength = 18; //帧

        public const int PhoenixRingStart = 10; //帧,环形凤凰起帧
        public const int PhoenixRingEnd = 60; //帧
        public const float PhoenixRingRise = 12f; //起手上冲速度
        public const float PhoenixRingLaunchSpeed = 15f;
        public static int PhoenixRingTail(int phase) => Paced(90 - Num17(phase));

        //空灵长枪

        public const int LanceTelegraphFrames = 60; //帧,预警定身
        public const float LanceSpeed = 40f;
        public const int LanceLife = 360; //帧
        public const float LanceHitHalfLength = 40f; //px,判定半长
        public const float LanceHitWidth = 8f; //px
        public const float LanceLaneLength = 3600f; //px,预告线长

        public static readonly Vector2 LanceAnchor = new Vector2(0f, -350f); //px
        public const int LanceInterval = 4; //帧
        public const int LanceEmitFrames = 120; //帧,共30支
        public const int LanceDirections = 5;
        public const float LanceSpawnDistance = 450f; //px
        public const int LanceSpawnBack = 30; //帧,出生逆推玩家速度
        public const int LanceAimLead = 90; //帧,瞄准提前量
        public static int LanceTail(int phase) => Paced(20 - Num17(phase));
        public const int LanceRowDirections = 8; //收尾排随机8方向
        public const float LanceRowDistance = 40f * 16f; //40格
        public const float LanceRowLength = 32f * 16f; //32格
        public const int LanceRowCount = 16; //支

        public const int ChaseInterval = 3; //帧,追身长枪间隔
        public const int ChaseEmitFrames = 120; //帧
        public const float ChaseBackScale = 100f; //身后距离=玩家速度×100
        public const float ChaseMinDistance = 100f; //px
        public static int ChaseTail(int phase) => Paced(20 - Num17(phase));

        //长枪墙

        public const int WallCount = 6; //排
        public const int WallInterval = 40; //帧
        public const int WallSegments = 22; //23支
        public const float WallSpacing = 67.5f; //px
        public const float WallLength = WallSegments * WallSpacing; //px
        public const float WallDiagonalOffset = 0.4f;
        public const float WallDiagonalLength = 1.4f;
        public const float WallAimBlend = 0.75f; //预判混合比
        public const int WallAimLead = 20; //帧
        public static int WallTail(int phase) => Paced(40 - Num17(phase));

        //永恒彩虹

        public static readonly Vector2 RainbowAnchor = new Vector2(0f, -350f); //px
        public static readonly Vector2 RainbowHand = new Vector2(55f, -30f); //px,右手偏移
        public const int RainbowCount = 16;
        public const float RainbowSpeed = 8f * 1.5f;
        public const int RainbowHarmlessFrames = 30; //帧,虚影无伤期
        public const float RainbowSideOffset = 30f; //px,法线错开
        public const float RainbowTurnMax = MathHelper.Pi / 360f; //rad/帧
        public const float RainbowTurnRamp = 30f; //帧,角速度爬坡
        public const int RainbowLife = 660; //帧,前60淡入、后60淡出
        public const int RainbowTrailLength = 80; //拖尾判定点数
        public const int RainbowWindow = 42; //帧
        public static int RainbowTail(int phase) => Paced(30 - Num17(phase));

        //太阳舞

        public static readonly Vector2 DanceAnchor = new Vector2(-80f, -500f); //px
        public const float DanceFollowMult = 0.3f;
        public const int DanceWaves = 3;
        public const int DanceWaveInterval = 60; //帧
        public const int DanceRays = 8; //每波光柱数
        public const int DanceRayLife = 180; //帧
        public const float DanceRaySweep = MathHelper.Pi / 9f; //rad
        public const int DanceSweepStart = 50; //帧,起转帧
        public const float DanceRayScale = 1.2f;
        public static int DanceTail(int phase) => Paced(120 - Num17(phase));
        public static int DanceOrbRing(int phase) => phase >= 2 ? 16 : 14; //收尾火球圈数
        public const int DanceOrbAimed = 3; //收尾瞄准火球数
        public const float DanceOrbAimedSpread = 0.14f; //rad
        public const float DanceOrbRingSpeed = 6f;
        public const float DanceOrbScale = 1.45f; //太阳舞收尾火球体积倍率
        public const float DanceOrbAimedSpeed = 10f;
        public const int DanceShockFrames = 24; //帧,冲击波时长
        public const float DanceShockRadius = 900f; //px
        public const int DanceFinaleTail = 40; //帧

        //太阳火球

        public const float SolarOrbAccel = 1.018f; //每帧速度倍率
        public const float SolarOrbMaxSpeed = 15f;
        public const int SolarOrbLife = 300; //帧
        public const int SolarOrbTrailLength = 12;

        //猛冲

        public static readonly Vector2 DashAnchor = new Vector2(600f, -120f); //px,X乘侧向
        public const int DashWindup = 40; //帧,蓄势
        public const int DashSoundFrame = 20; //帧
        public const int DashInvulnStart = 6; //帧,6-40无敌
        public const int DashFlyFrames = 50; //帧
        public const float DashSpeed = 50f;
        public const float DashLerp = 0.05f;
        public const float DashEndKeep = 0.7f;
        public static float DashMaxTilt => MathHelper.ToRadians(Main.getGoodWorld ? 60f : 24f); //最大倾角(rad)
        public static int DashTail(int phase) => Paced(20 - Num17(phase));
        public const float DashSpinRadius = 200f; //px,环绕残影基础半径
        public const float DashSpinDepth = 150f; //px,纵深附加半径
        public const int FlareCountMin = 3; //抛射耀斑火球最少
        public const int FlareCountMax = 5;
        public const int FlareGapMin = 6; //帧
        public const int FlareGapMax = 10; //帧
        public const float FlareRiseMin = 10f;
        public const float FlareRiseMax = 14f;
        public const float FlareSideSpread = 2.5f;
        public const float FlareInherit = 0.15f; //速度继承比
        public const float FlareGravity = 0.22f;  //对齐日耀柱耀斑火球抛物重力
        public const float FlareMaxFall = 12.5f;  //下落终速
        public const int FlareLife = 240; //帧

        //长枪猛冲(二阶段)

        public const float LanceDashSideDistance = 720f; //px
        public const int LanceDashWindup = 30; //帧
        public const float LanceDashSpeed = DashSpeed * 1.25f;
        public const float LanceDashLerp = 0.3f;
        public const int LanceDashFlyFrames = 36; //帧
        public const float LanceDashPairMin = 8f * 16f; //8格,竖直枪对最小间距
        public const float LanceDashPairMax = 10f * 16f; //10格
        public static int LanceDashTail => Paced(40);

        //三阶段 A · 耀斑爆发

        public const int FlareBurstFrames = 480; //帧
        public const int FlareBurstWaveInterval = 75; //帧,每圈12发螺旋交替转向
        public const int FlareBurstRing = 12;
        public const float FlareBurstOrbSpeed = 5f;
        public const float FlareBurstTurn = 0.012f; //rad/帧
        public const int FlareBurstLanceInterval = 40; //帧,瞄准长枪

        //三阶段 B · 晨曦剑影

        public const int DawnSummonFrames = 40; //帧,头顶凝聚
        public static readonly Vector2 DawnSummonOffset = new Vector2(0f, -200f); //px
        public const int DawnWalls = 2; //次棱镜墙
        public const int DawnBlinkFrames = 12; //帧
        public const int DawnSweepFrames = 24; //帧
        public const float DawnWallDistance = 40f * 16f; //40格
        public const float DawnWallLength = 36f * 16f; //36格
        public const int DawnWallCount = 18; //支
        public const float PrismSpeed = 36f;
        public const int DawnBloomFrames = 40; //帧,绽放蓄光
        public const int DawnDashes = 6; //次冲刺
        public const int DawnAimFrames = 45; //帧,含最后15帧锁向
        public const int DawnLockFrames = 15; //帧
        public const int DawnDashFrames = 16; //帧
        public const float DawnDashDistance = 80f * 16f; //80格
        public const float DawnAimDistance = 40f * 16f; //40格
        public const float DawnAfterimageSpacing = 128f; //px,残影间距
        public const int DawnAfterimageLife = 40; //帧
        public const int DawnDashOrbs = 6; //终点火球环数
        public const float DawnDashOrbSpeed = 6f;
        public const int DawnFadeFrames = 30; //帧
        public static int DawnWallStart(int wall) => DawnSummonFrames + wall * (DawnBlinkFrames + DawnSweepFrames);
        public static int DawnDashStart(int dash) => DawnWallStart(DawnWalls) + DawnBloomFrames + dash * (DawnAimFrames + DawnDashFrames);
        public static int DawnTotalFrames => DawnDashStart(DawnDashes) + DawnFadeFrames;

        //三阶段 C · 烈日裁决

        public const int JudgmentChargeFrames = 120; //帧(2秒)
        public const int JudgmentBeamFrames = 360; //帧(6秒)
        public const int JudgmentEndFrames = 30; //帧(0.5秒)
        public const int JudgmentGrowFrames = 12; //帧,光束长满前不判定
        public const float JudgmentBeamWidth = 320f; //px,可见宽
        public const float JudgmentHitWidth = 220f; //px,判定宽
        public const float JudgmentBeamReach = 3000f; //px,上下各延伸
        public const int JudgmentOrbDelay = 60; //帧,光束1秒后出公转火球
        public const int JudgmentOrbInterval = 5; //帧
        public const float JudgmentOrbOmega = 0.016f; //rad/帧
        public const float JudgmentOrbRadiusMin = 240f; //px
        public const float JudgmentOrbHeight = 1300f; //px,生成高度范围
        public const int JudgmentOrbEmerge = 40; //帧,展开到公转半径
        public const float JudgmentOrbTilt = 0.12f; //轨道椭圆纵扁比

        //绘制几何

        public static readonly Vector2 WingOffset = new Vector2(-61f, -45f); //px,左翼相对身体中心(右翼镜像)
        public static readonly Vector2 WingPivot = new Vector2(112f, 140f); //px,左翼根像素坐标
        public static readonly Vector2 ArmOffset = new Vector2(-5f, -13f); //px,左臂相对身体中心
        public const int ArmFrames = 7;
        public static readonly Vector2 HandCastOffset = new Vector2(72f, -39f); //px,平举手掌(X乘侧向)
        public static readonly Vector2 HandRaisedOffset = new Vector2(42f, -79f); //px,高举手掌
        public static float HaloIdle(int phase) => phase >= 3 ? 0.62f : phase >= 2 ? 0.44f : 0.26f; //日轮常态亮度
        public const float SkyFadePerTick = 0.02f;

        /// <summary>区间进度(0..1)</summary>
        public static float Progress(int timer, int from, int length)
            => length <= 0 ? 1f : MathHelper.Clamp((timer - from) / (float)length, 0f, 1f);
    }
}
