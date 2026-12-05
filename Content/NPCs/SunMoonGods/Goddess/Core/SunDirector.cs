using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core
{
    /// <summary>
    /// 太阳女神的节奏、判定、伤害和招式数值都在这里,状态里只留姿态、亮度和悬停手感这类系数
    /// 招式骨架照搬原版光之女皇 AI_120_HallowBoss 的专家档,注释里的原版数取自 NPC.cs 第 40206 行起
    /// 数值存普通档基值,专家和大师由原版在血量缩放与命中结算时乘
    /// </summary>
    public static class SunDirector
    {
        //==================== 基础数值 ====================

        /// <summary>普通 / 专家 / 大师 = 380000 / 760000 / 1140000,原版缩放即是</summary>
        public const int BaseLife = 380000;
        /// <summary>接触 50000 / 100000 / 150000,不能被闪避</summary>
        public const int BaseDamage = 50000;
        public const int BaseDefense = 80;
        public const float DRPhase12 = 0.12f;
        public const float DRPhase3 = 0.2f;
        /// <summary>一阶段 100%→55%,二阶段 55%→15%,三阶段 15%→0</summary>
        public const float Phase2LifeRatio = 0.55f;
        public const float Phase3LifeRatio = 0.15f;
        public const float MaxFindDistance = 6400f;
        public const int NoTargetDespawnFrames = 150;
        /// <summary>正午的刻数:白天 54000 刻从 4:30 起算,7.5 小时后是 12:00</summary>
        public const double NoonTime = 27000.0;

        //==================== 伤害档(普通档基值) ====================

        /// <summary>全部弹幕的基础伤害,命中时原版乘 2 再乘难度倍率 1 / 2 / 3</summary>
        public const int DmgProj = 20000;

        //==================== 节奏 ====================

        /// <summary>招与招之间的空档与每招尾等的倍率:攻击间隔缩短 25%,ftw 减半</summary>
        public static float Pace => Main.getGoodWorld ? 0.5f : 0.75f;
        public static int Paced(int vanillaFrames) => System.Math.Max(0, (int)System.Math.Round(vanillaFrames * Pace));
        /// <summary>原版 num17:二阶段 +15、专家 +5,各招尾等减掉它;这里按专家档取</summary>
        public static int Num17(int phase) => phase >= 2 ? 20 : 5;
        /// <summary>选招停顿,原版一阶段 45、二阶段起 20</summary>
        public static int ConnectorFrames(int phase) => Paced(phase >= 2 ? 20 : 45);
        /// <summary>停顿开头冲向玩家头顶的帧数,原版 10</summary>
        public const int ConnectorDashFrames = 10;
        public const float ConnectorFlySpeed = 22f;
        /// <summary>新招锚点超过这个距离就化光闪过去</summary>
        public const float ConnectorBlinkDistance = 1300f;
        /// <summary>没有专属锚点的招用这个悬停点,X 乘侧向</summary>
        public static readonly Vector2 DefaultAnchor = new Vector2(0f, -300f);
        /// <summary>场上本体弹幕超过这个数,连接段最多再等 ClutterWaitMax 帧</summary>
        public const int ClutterThreshold = 90;
        public const int ClutterWaitMax = 30;
        public const int AttackTimeoutFrames = 60 * 14;
        /// <summary>化光闪现总帧数,前半淡出,过半换位,后半淡入</summary>
        public const int BlinkDuration = 20;
        /// <summary>闪现落地后的无接触伤害窗</summary>
        public const int PostBlinkGrace = 24;

        /// <summary>原版招内跟随:目标点外 40 才追,速度 12,加速度 0.5</summary>
        public const float FollowGate = 40f;
        public const float FollowSpeed = 12f;
        public const float FollowAccel = 0.5f;

        //==================== 演出 ====================

        /// <summary>出场 150 帧:0-110 日轮升起本体淡入,110 爆闪展翼,110-150 落定</summary>
        public const int EntranceDuration = 150;
        public const int EntranceBurstFrame = 110;
        public const float EntranceSpawnHeight = 340f;
        /// <summary>转二阶段 100 帧:0-50 蓄光,50 爆闪并切阶段,50-100 落定</summary>
        public const int ShiftDuration = 100;
        public const int ShiftBurstFrame = 50;
        /// <summary>转三阶段 180 帧:0-120 静止被金光逐渐遮蔽、限制圈从本体处扩开,120 切阶段,之后落定</summary>
        public const int AscendDuration = 180;
        public const int AscendBurstFrame = 120;
        /// <summary>死亡 170 帧:0-120 光柱迸裂,120 超新星,120-170 余烬</summary>
        public const int DeathDuration = 170;
        public const int DeathNovaFrame = 120;
        /// <summary>客户端计时可能落后几帧,收到击杀包时不把自己救活</summary>
        public const int DeathKillTolerance = 10;

        //==================== 三阶段限制圈 ====================

        /// <summary>半径 100 格</summary>
        public const float ArenaRadius = 100f * 16f;
        /// <summary>圈心追随本体的最大速度,约每秒 3 格,远慢于玩家</summary>
        public const float ArenaFollowSpeed = 0.8f;
        /// <summary>越界后每帧抵消的外向速度比例与向内的推力</summary>
        public const float ArenaPushBack = 0.6f;
        public const float ArenaInwardKick = 1.2f;
        /// <summary>越出这么远就直接按回圈边,防止冲刺类饰品穿墙</summary>
        public const float ArenaHardMargin = 160f;
        /// <summary>玩家离圈边这么近时圈墙开始显形</summary>
        public const float ArenaRevealDistance = 60f * 16f;
        /// <summary>三阶段金光遮蔽的强度,本体透出的程度是 1 - 它的一半</summary>
        public const float ShroudStrength = 0.8f;
        /// <summary>三阶段随机出招满这么多次,再放一次超速长枪</summary>
        public const int OverdriveEvery = 10;

        //==================== 凤凰(替原版七彩矢) ====================

        /// <summary>扇形版锚点:原版七彩矢悬在玩家左上 (-150, -250),X 乘侧向</summary>
        public static readonly Vector2 PhoenixAnchor = new Vector2(150f, -250f);
        /// <summary>发射窗,原版 60 帧</summary>
        public const int PhoenixEmitFrames = 60;
        /// <summary>原版七彩矢尾等 90 - num17</summary>
        public static int PhoenixTail(int phase) => Paced(90 - Num17(phase));
        /// <summary>原有金乌 9 / 12 / 15 只,数目增加 20%</summary>
        public static int PhoenixCount(int phase) => phase >= 3 ? 18 : phase >= 2 ? 14 : 11;
        /// <summary>出手初速,原有 10,速度增加 25%</summary>
        public const float PhoenixLaunchSpeed = 12.5f;
        /// <summary>起飞扇面半角,围绕正上方摆开</summary>
        public const float PhoenixFanHalfAngle = 1.25f;
        /// <summary>起飞后这么多帧只减速不追踪</summary>
        public const int PhoenixGlideFrames = 30;
        /// <summary>追踪窗长度,过窗后只直飞,横移就能甩开</summary>
        public const int PhoenixHomingFrames = 55;
        public const float PhoenixTurnRate = 0.05f;
        /// <summary>原有巡航 15 / 16 / 17,速度增加 25%</summary>
        public static float PhoenixCruiseSpeed(int phase) => phase >= 3 ? 21.25f : phase >= 2 ? 20f : 18.75f;
        public const float PhoenixMaxSpeed = 25f;
        public const int PhoenixLife = 190;
        /// <summary>拖尾记录的帧数</summary>
        public const int PhoenixTrailLength = 18;

        /// <summary>环形版(替二阶段七彩矢螺旋):起手上冲 12,10-60 帧绕整圈放出,原版尾等 90 - num17</summary>
        public const int PhoenixRingStart = 10;
        public const int PhoenixRingEnd = 60;
        public const float PhoenixRingRise = 12f;
        public const float PhoenixRingLaunchSpeed = 15f;
        public static int PhoenixRingTail(int phase) => Paced(90 - Num17(phase));

        //==================== 空灵长枪(原版 919) ====================

        /// <summary>原版长枪定在原地 60 帧再以 40 飞出,速度增加 20%</summary>
        public const int LanceTelegraphFrames = 60;
        public const float LanceSpeed = 48f;
        public const int LanceLife = 360;
        /// <summary>原版判定是长 80、宽 8 的线段</summary>
        public const float LanceHitHalfLength = 40f;
        public const float LanceHitWidth = 8f;
        /// <summary>预告线长度,原版 180 × 40 / 2</summary>
        public const float LanceLaneLength = 3600f;

        /// <summary>长枪一:锚点 (0, -350),原版每 4 帧一支、100 帧共 25 支,数目增加 20% 即 120 帧 30 支</summary>
        public static readonly Vector2 LanceAnchor = new Vector2(0f, -350f);
        public const int LanceInterval = 4;
        public const int LanceEmitFrames = 120;
        /// <summary>原版专家档 5 个方向,出生在玩家外 450</summary>
        public const int LanceDirections = 5;
        public const float LanceSpawnDistance = 450f;
        /// <summary>出生点减去玩家速度这么多帧,瞄准玩家速度 90 帧后的位置</summary>
        public const int LanceSpawnBack = 30;
        public const int LanceAimLead = 90;
        public static int LanceTail(int phase) => Paced(20 - Num17(phase));

        /// <summary>二阶段追身长枪(原版 case 11):每 3 帧一支,原版 100 帧,数目增加 20% 即 120 帧</summary>
        public const int ChaseInterval = 3;
        public const int ChaseEmitFrames = 120;
        /// <summary>出生在玩家身后,距离 = 玩家速度 × 100,至少 100</summary>
        public const float ChaseBackScale = 100f;
        public const float ChaseMinDistance = 100f;
        public static int ChaseTail(int phase) => Paced(20 - Num17(phase));

        //==================== 长枪墙(原版 case 7) ====================

        /// <summary>原版专家档:6 排,每 40 帧一排</summary>
        public const int WallCount = 6;
        public const int WallInterval = 40;
        /// <summary>原版专家档每排 19 支(18 段),数目增加 20% 取 23 支</summary>
        public const int WallSegments = 22;
        /// <summary>原版专家档排长 975、间距约 54;间距提升 33% 取 72,排长随之 1584,离玩家的距离同比拉远</summary>
        public const float WallSpacing = 72f;
        public const float WallLength = WallSegments * WallSpacing;
        /// <summary>斜排的位置系数与长度系数,原版 0.4 / 1.4</summary>
        public const float WallDiagonalOffset = 0.4f;
        public const float WallDiagonalLength = 1.4f;
        /// <summary>原版专家档:朝玩家速度 20 帧后的预判点偏 75%</summary>
        public const float WallAimBlend = 0.75f;
        public const int WallAimLead = 20;
        public static int WallTail(int phase) => Paced(40 - Num17(phase));

        /// <summary>超速长枪:每 0.33 秒一排,连续 18 排(三套长枪墙首尾相接)</summary>
        public const int OverdriveWalls = 18;
        public const int OverdriveInterval = 20;
        /// <summary>超速长枪前摇,金丝聚成光痕的时间</summary>
        public const int OverdriveWindup = 40;
        public const int OverdriveTail = 50;

        //==================== 永恒彩虹(原版 872) ====================

        /// <summary>锚点 (0, -350),右手位置 (55, -30)</summary>
        public static readonly Vector2 RainbowAnchor = new Vector2(0f, -350f);
        public static readonly Vector2 RainbowHand = new Vector2(55f, -30f);
        /// <summary>原版 13 发,数目增加至 19</summary>
        public const int RainbowCount = 19;
        /// <summary>原版初速 8,扩散范围和速度提升 60%</summary>
        public const float RainbowSpeed = 12.8f;
        /// <summary>出生时沿法线错开 30</summary>
        public const float RainbowSideOffset = 30f;
        /// <summary>原版每帧转角爬到 π/360,用 30 帧;角速度不变,半径随速度一起放大 60%</summary>
        public const float RainbowTurnMax = MathHelper.Pi / 360f;
        public const float RainbowTurnRamp = 30f;
        /// <summary>原版寿命 660 帧,前 60 淡入、后 60 淡出</summary>
        public const int RainbowLife = 660;
        /// <summary>原版拖尾 80 个旧位置都参与判定</summary>
        public const int RainbowTrailLength = 80;
        public const int RainbowWindow = 42;
        public static int RainbowTail(int phase) => Paced(30 - Num17(phase));

        //==================== 太阳舞(原版 923) ====================

        /// <summary>原版锚点 (-80, -500),只用 0.3 倍速度缓慢跟随</summary>
        public static readonly Vector2 DanceAnchor = new Vector2(-80f, -500f);
        public const float DanceFollowMult = 0.3f;
        /// <summary>原版 3 波,每 60 帧一波,专家档每波 8 道</summary>
        public const int DanceWaves = 3;
        public const int DanceWaveInterval = 60;
        public const int DanceRays = 8;
        /// <summary>原版光柱寿命 180,50 帧起转 π/9</summary>
        public const int DanceRayLife = 180;
        public const float DanceRaySweep = MathHelper.Pi / 9f;
        public const int DanceSweepStart = 50;
        /// <summary>相对原版大小增加 30%</summary>
        public const float DanceRayScale = 1.3f;
        public static int DanceTail(int phase) => Paced(120 - Num17(phase));

        //==================== 猛冲(原版 case 8 / 9) ====================

        /// <summary>冲刺起手的站位,原版在玩家侧面 550</summary>
        public static readonly Vector2 DashAnchor = new Vector2(600f, -120f);
        /// <summary>原版:0-40 蓄势,20 帧放音效,6-40 无敌;40-90 速度以 0.05 逼近 50</summary>
        public const int DashWindup = 40;
        public const int DashSoundFrame = 20;
        public const int DashInvulnStart = 6;
        public const int DashFlyFrames = 50;
        public const float DashSpeed = 50f;
        public const float DashLerp = 0.05f;
        public const float DashEndKeep = 0.7f;
        /// <summary>偏离水平线的上限,ftw 60°</summary>
        public static float DashMaxTilt => MathHelper.ToRadians(Main.getGoodWorld ? 60f : 24f);
        public static int DashTail(int phase) => Paced(20 - Num17(phase));
        /// <summary>环绕残影:原版 3D 旋转,半径 200 起,随纵深再加 150</summary>
        public const float DashSpinRadius = 200f;
        public const float DashSpinDepth = 150f;

        //==================== 表现 ====================

        /// <summary>左翼贴图中心相对身体中心的偏移,由参考图量得,右翼镜像</summary>
        public static readonly Vector2 WingOffset = new Vector2(-61f, -45f);
        /// <summary>翼根在左翼贴图里的像素坐标,翼绕它转</summary>
        public static readonly Vector2 WingPivot = new Vector2(112f, 140f);
        /// <summary>左臂帧中心相对身体中心的偏移,由参考图量得</summary>
        public static readonly Vector2 ArmOffset = new Vector2(-5f, -13f);
        public const int ArmFrames = 7;
        /// <summary>平举施法时手掌相对身体中心的位置,X 乘侧向</summary>
        public static readonly Vector2 HandCastOffset = new Vector2(72f, -39f);
        /// <summary>双臂高举时手掌的位置</summary>
        public static readonly Vector2 HandRaisedOffset = new Vector2(42f, -79f);
        /// <summary>日轮常态亮度,随阶段抬高</summary>
        public static float HaloIdle(int phase) => phase >= 3 ? 0.62f : phase >= 2 ? 0.44f : 0.26f;
        public const float SkyFadePerTick = 0.02f;

        /// <summary>已经过的帧数在区间里的进度,钳到 0..1</summary>
        public static float Progress(int timer, int from, int length)
            => length <= 0 ? 1f : MathHelper.Clamp((timer - from) / (float)length, 0f, 1f);
    }
}
