using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.Core
{
    /// <summary>
    /// 沙海冥龙的全部数值,状态里只留插值系数
    /// 伤害存普通档基值,专家和大师由原版在血量缩放与命中结算时乘
    /// 拍点都是状态 Timer 的区间,1 格 = 16 像素,1 秒 = 60 帧
    /// </summary>
    public static class SandseaDirector
    {
        //==================== 基础数值 ====================

        /// <summary>普通 / 专家 / 大师 = 51600 / 103200 / 154800,策划 11.30</summary>
        public const int BaseLife = 51600;
        /// <summary>接触伤害,普通 / 专家 / 大师 = 80 / 160 / 240,策划 11.30,不附减益</summary>
        public const int BaseDamage = 80;
        public const int DefenseHead = 40;
        public const int DefenseBody = 35;
        public const int DefenseTail = 20;
        public const float DamageReduction = 0.2f;
        /// <summary>幽魂诅咒盘旋时的减伤,策划 30%</summary>
        public const float CurseSpinDamageReduction = 0.3f;
        public const float Phase2LifeRatio = 0.6f;
        /// <summary>三阶段血线:新三阶段要打完整的二阶段招式,旧的 10% 太短,改 25%;二阶段内血量压不穿这条线</summary>
        public const float Phase3LifeRatio = 0.25f;
        /// <summary>目标超出 150 格即脱战</summary>
        public const float DisengageDistance = 2400f;
        /// <summary>超距的容错帧数,防单帧误判</summary>
        public const int DisengageGraceFrames = 30;
        /// <summary>目标离开沙漠 3 秒后脱战</summary>
        public const int LeaveDesertFrames = 180;
        public const int DespawnFrames = 150;
        /// <summary>脱战下潜这么多帧内目标回来就接着打</summary>
        public const int DespawnReturnWindow = 90;

        //==================== 伤害档(普通档基值) ====================
        //弹幕 damage 字段存这里的数,命中时原版乘 2 再乘难度倍率 1 / 2 / 3

        /// <summary>毒牙 64 / 128 / 192</summary>
        public const int DmgFang = 32;
        /// <summary>沙鲨 64 / 128 / 192</summary>
        public const int DmgShark = 32;
        /// <summary>禁戒旋风 70 / 140 / 210</summary>
        public const int DmgTwister = 35;
        /// <summary>旋风相撞的沙弹 60 / 120 / 180</summary>
        public const int DmgSandBlast = 30;
        /// <summary>闪电 72 / 144 / 216</summary>
        public const int DmgLightning = 36;
        /// <summary>二阶段金色大闪电 100 / 200 / 300</summary>
        public const int DmgBigLightning = 50;
        /// <summary>沙漠幽魂爆炸 72 / 144 / 216</summary>
        public const int DmgCurseBlast = 36;
        /// <summary>大号带电能量球,接触与胀爆同档,100 / 200 / 300</summary>
        public const int DmgCurseCore = 50;
        /// <summary>蓝色大电球 80 / 160 / 240</summary>
        public const int DmgStormOrb = 40;
        /// <summary>三阶段龙卷风本体,策划未给,取禁戒旋风同档</summary>
        public const int DmgTornado = 35;
        /// <summary>边界旋风 120 / 240 / 360,沿用旧版</summary>
        public const int DmgWall = 60;

        //减益时长都不随难度变,单位是帧
        public const int FangVenomFrames = 120;
        public const int SharkCursedFrames = 120;
        public const int SharkIchorFrames = 480;
        public const int SharkSlowFrames = 240;
        public const int OrbElectrifiedFrames = 120;

        //==================== 身体 ====================
        //关节坐标是贴图像素,贴图头朝左,由离线拼装量得(Doc/plans/2026-11-11-sandsea-dragon/tools/boss/assemble.py)

        /// <summary>各节贴图里接前一节的点,头部这一项对应 NPC.Center</summary>
        public static readonly Vector2[] JointFront =
        {
            new(104f, 104f), new(34f, 76f), new(30f, 78f), new(30f, 56f), new(34f, 62f),
        };
        /// <summary>各节贴图里接后一节的点,尾部这一项是尾尖</summary>
        public static readonly Vector2[] JointBack =
        {
            new(168f, 100f), new(138f, 80f), new(126f, 82f), new(132f, 62f), new(200f, 60f),
        };
        public const int SegmentCount = 5;
        /// <summary>链上记的头部轨迹点间距,单位是像素</summary>
        public const float TrailSpacing = 10f;
        /// <summary>轨迹点上限,960 像素盖住 533 像素的身长</summary>
        public const int TrailCapacity = 96;
        /// <summary>摆尾波长,约 0.8 个身长</summary>
        public const float WaveLength = 420f;
        /// <summary>尾尖摆幅,头部为 0,沿身体按 1.3 次方增长</summary>
        public const float WaveAmpTail = 34f;
        public const float WaveSpeedBase = 0.09f;
        /// <summary>每 1 像素/帧的速度给摆尾相位加的角速度</summary>
        public const float WaveSpeedPerVelocity = 0.011f;
        /// <summary>弓身满值时尾尖的侧向偏移</summary>
        public const float CurlTailOffset = 150f;
        /// <summary>朝向翻面的死区,竖直游动时不来回翻</summary>
        public const float FlipDeadZone = 0.3f;
        /// <summary>下颌张开的最大角,单位是弧度</summary>
        public const float JawMaxOpen = 0.36f;
        /// <summary>下颌转轴在头部贴图里的像素坐标,与拆图脚本 derive.py 的 HINGE 一致</summary>
        public static readonly Vector2 JawHinge = new(112f, 132f);
        /// <summary>仰头与垂头的最大绘制角,弧度,只是绘制偏移,绕颈关节转</summary>
        public const float HeadTiltMax = 0.55f;

        //==================== 运动 ====================

        public const float Gravity = 0.42f;
        public const float MaxFallSpeed = 28f;
        /// <summary>节距约 100、相邻两节最大折角 42 度时头部的最小转弯半径是 140,所有看得见的转向都不小于它</summary>
        public const float TurnRadius = 150f;
        /// <summary>埋在沙里时的转弯半径:身体被物块挡着,折角看不见,可以转得急</summary>
        public const float BuriedTurnRadius = 80f;
        /// <summary>沙里上航道用的更急的半径与更短的前视距离</summary>
        public const float TightTurnRadius = 45f;
        public const float TightLookahead = 70f;
        /// <summary>沙里巡航时离沙面不到这么深就开始压回水平,再往上 40 像素压满</summary>
        public const float MinSwimDepth = 64f;
        public const float SwimDepthBlend = 40f;
        /// <summary>沙里朝点游时的最低速度比例与最小转弯半径,到点后绕着它慢游,不停死</summary>
        public const float SwimMinSpeedRatio = 0.35f;
        public const float SwimMinRadius = 40f;
        /// <summary>随玩家平移的参考系速度封顶</summary>
        public const float CarryMax = 10f;
        /// <summary>破沙上浮前先潜到这么深就位,再沿竖直线游到 RiseStartDepth</summary>
        public const float RiseDeepDepth = 420f;
        public const float RiseStartDepth = 150f;
        public const int RiseLeadFrames = 34;
        public const float SwimSpeed = 14f;
        /// <summary>巡航时头部在沙面下的深度,背鳍不露</summary>
        public const float CruiseDepth = 230f;
        /// <summary>浅游深度,背鳍刚好破出沙面</summary>
        public const float ShallowDepth = 96f;
        /// <summary>沙面探测向上下各找的格数</summary>
        public const int SurfaceProbeTiles = 140;
        /// <summary>
        /// 入沙时身体还露在外面的那几帧,头部速度不低于入沙速度的 85%、也不低于 9:
        /// 路径跟随的身体以头的速度滑进同一个洞,头在沙下急刹会让外面那截身体跟着顿住,读成卡在地里
        /// </summary>
        public const float PlungeKeepRatio = 0.85f;
        public const float PlungeMinSpeed = 9f;
        /// <summary>头部穿过沙面后这么多帧内不再放第二次大喷溅,贴着沙面游时不连环炸沙</summary>
        public const int BreachCooldown = 10;

        //==================== 连接段 ====================

        public static int ConnectorFrames(int phase) => phase >= 2 ? 44 : 54;
        public const int AttackTimeoutFrames = 60 * 20;
        /// <summary>二阶段起在空中游弋的速度与到点减速半径</summary>
        public const float HubFlySpeed = 17f;
        public const float HubFlyArrive = 180f;
        /// <summary>空中默认锚点相对玩家的偏移,X 乘侧向</summary>
        public static readonly Vector2 AirAnchorOffset = new(460f, -300f);

        //==================== 竞技场 ====================

        /// <summary>两道边界旋风各离召唤点 100 格</summary>
        public const float ArenaHalfWidth = 1600f;
        /// <summary>旋风高 100 格,另向地面以下延伸 25 格</summary>
        public const float ArenaWallHeight = 1600f;
        public const float ArenaWallBelow = 400f;
        /// <summary>判定半宽,可见体半宽约 76</summary>
        public const float ArenaWallHalfWidth = 52f;
        /// <summary>旋风成形帧数,成形前没有判定</summary>
        public const int ArenaWallFormFrames = 90;

        //==================== 战吼(登场与三连冲共用) ====================

        /// <summary>三道空气冲击环,间隔 8 帧,每道 44 帧扩到 1700 像素</summary>
        public const int RoarRings = 3;
        public const int RoarRingGap = 8;
        public const int RoarRingLife = 44;
        public const float RoarRingMaxRadius = 1700f;
        /// <summary>环宽从 70 涨到 130 像素,扭曲强度按 (1-t)^1.5 衰减</summary>
        public const float RoarRingWidthStart = 70f;
        public const float RoarRingWidthEnd = 130f;
        public const float RoarRingStrength = 0.7f;
        /// <summary>战吼震屏与地面沙尘的扫掠半径</summary>
        public const float RoarShake = 14f;
        public const float RoarDustReach = 900f;

        //==================== 登场 ====================

        /// <summary>0-70 沙面震动、旋风升起,70 破沙</summary>
        public const int EntranceLeapAt = 70;
        public const float EntranceBreachDist = 560f;
        /// <summary>弧顶高出沙面 40 格,旧版 27 格</summary>
        public const float EntranceApex = 640f;
        public const float EntranceMaxHorizontalSpeed = 14f;
        /// <summary>弧顶前 4 帧起滞空 34 帧:重力降到 0.05、竖直速度钳在 ±1.2,仰头战吼</summary>
        public const int HangLead = 4;
        public const int HangFrames = 34;
        public const float HangGravity = 0.05f;
        public const float HangMaxVerticalSpeed = 1.2f;
        public const float HangDrag = 0.97f;
        public const int EntranceTimeout = 420;

        //==================== 转阶段与死亡 ====================

        /// <summary>转二阶段 120 帧:游到展示位,60 帧战吼亮鳍并切阶段,随后留在空中</summary>
        public const int ShiftDuration = 120;
        public const int ShiftBurstFrame = 60;
        public const float ShiftDisplayHeight = 280f;
        /// <summary>转三阶段 100 帧:飞到展示位,40 帧战吼并放出龙卷风</summary>
        public const int FinaleDuration = 100;
        public const int FinaleRoarAt = 40;
        public static readonly Vector2 FinaleDisplayOffset = new(380f, -300f);
        /// <summary>死亡 70 帧:每 10 帧从尾到身炸掉一节,60 帧头部落地</summary>
        public const int DeathDuration = 70;
        public const int DeathSegmentInterval = 10;
        public const int DeathHeadDropFrame = 60;
        /// <summary>客户端计时可能落后几帧,收到击杀包时不把自己救活</summary>
        public const int DeathKillTolerance = 10;

        //==================== 一阶段 1:沙海大跳 ====================

        /// <summary>起跳点在玩家前进方向 60 格外的沙下 300 像素;玩家几乎不动时取本体所在的一侧</summary>
        public const float LeapLaunchDist = 960f;
        public const float LeapRushDepth = 300f;
        public const float LeapAheadMinSpeed = 1.5f;
        /// <summary>沙下疾游的速度,到起跳点 160 像素内或 100 帧后开始前摇</summary>
        public const float LeapRushSpeed = 22f;
        public const float LeapRushReach = 160f;
        public const int LeapRushMax = 100;
        /// <summary>前摇:收速、抬头、沙面喷涌,这是这一跳唯一的预告(策划要求删掉预警线)</summary>
        public const int LeapWindup = 24;
        public const float LeapWindupSpeed = 7f;
        /// <summary>比普通重力重一成,弧线高而不飘</summary>
        public const float LeapGravity = 0.46f;
        /// <summary>弧顶高出玩家 300,按沙面算在 27 到 56 格之间</summary>
        public const float LeapApexAbovePlayer = 300f;
        public const float LeapApexMin = 440f;
        public const float LeapApexMax = 900f;
        /// <summary>横向速度下限 10:弧顶曲率半径 = 横速平方 / 重力 = 217,大于脖子的最小转弯半径</summary>
        public const float LeapVxMin = 10f;
        public const float LeapVxMax = 22f;
        /// <summary>第一跳瞄提前点(玩家速度乘 40 帧,封顶 260 像素),第二跳瞄当前位置</summary>
        public const float LeapLeadFrames = 40f;
        public const float LeapLeadMax = 260f;
        /// <summary>出手后这么多帧还没离开沙子就算这一跳作废</summary>
        public const int LeapAbortFrames = 50;
        /// <summary>
        /// 入沙后沙下疾游到本体这一侧 60 格外的起跳点,至多 70 帧,第二跳前摇 20 帧
        /// 横速下限 10、弧顶 27 格起,下落段要在约 1000 像素外才落得回玩家身上,起跳点太近会从玩家头顶飞过去
        /// </summary>
        public const int Leap2TurnFrames = 70;
        public const int Leap2Windup = 20;
        public const float Leap2TurnSpeed = 22f;
        public const int LeapExitFrames = 36;
        /// <summary>入沙时朝玩家方向 120 度扇面散射 6 发毒牙,扇面中线钳在水平线以上 60 度,下沿不低于水平线,6 发都飞得出沙面</summary>
        public const int FangCount = 6;
        public const float FangSpread = MathHelper.Pi * 2f / 3f;
        public const float FangAimMinLift = MathHelper.Pi / 3f;
        /// <summary>毒牙从入沙点上方这么高处放出,不生在沙里</summary>
        public const float FangSpawnLift = 12f;
        public const float FangStartSpeed = 6.5f;
        public const float FangAccel = 1.06f;
        public const float FangMaxSpeed = 15f;
        public const int FangLife = 200;

        //==================== 一阶段 2:禁戒旋风合击 ====================

        /// <summary>露头点在玩家一侧 200 像素,探头前先潜到 430 深再竖直上来</summary>
        public const float PerchOffset = 200f;
        public const float PerchDeepDepth = 430f;
        /// <summary>露头时头部中心高出沙面 70 像素,约半个头</summary>
        public const float PerchHeadRise = 70f;
        public const float PerchSpeed = 12f;
        public const int PerchApproachMax = 110;
        /// <summary>上浮到位的宽限,超时直接从当前位置探头</summary>
        public const int PerchRiseGrace = 40;
        public const int PerchOmenFrom = 30;
        /// <summary>露头后上下轻晃的幅度与角速度</summary>
        public const float PerchBob = 0.7f;
        public const float PerchBobRate = 0.09f;
        /// <summary>最后一对放出后再盯这么多帧才下潜</summary>
        public const int PincerLinger = 30;
        /// <summary>每 50 帧放一对,共 5 次,策划 11.30</summary>
        public const int TwisterReleases = 5;
        public const int TwisterInterval = 50;
        public const int TwisterFirstDelay = 16;
        /// <summary>高 25 格,生在玩家左右 30 格,策划 11.30</summary>
        public const float TwisterHeight = 400f;
        public const float TwisterStartOffset = 480f;
        public const int TwisterGrow = 20;
        public const int TwisterHold = 16;
        /// <summary>移速翻四倍:旧版 120 帧走 20 格合 2.67 像素/帧,现在 10.67</summary>
        public const float TwisterCloseSpeed = 32f / 3f;
        public static int TwisterCloseFrames => (int)MathF.Ceiling(TwisterStartOffset / TwisterCloseSpeed);
        public const int TwisterFade = 10;
        public static int TwisterLife => TwisterGrow + TwisterHold + TwisterCloseFrames + TwisterFade;
        public const float TwisterHalfWidth = 30f;
        /// <summary>旋风柱底部与顶部的可见直径,25 格高的柱子按原版沙尘龙卷的比例放大</summary>
        public const float TwisterDiameterBottom = 56f;
        public const float TwisterDiameterTop = 150f;
        /// <summary>相撞放一圈 10 发沙弹,速度翻三倍:旧版 3.4,现在 10.2</summary>
        public const int TwisterRingBlasts = 10;
        public const float TwisterRingSpeed = 10.2f;
        /// <summary>沙弹从合拢点上方这么高处放出,约玩家身高的一半</summary>
        public const float TwisterRingHeight = 60f;
        /// <summary>沙弹贴图 24 像素放大 2 倍到 48,和玩家差不多大,判定半径 18 比可见体小一圈</summary>
        public const float SandBlastScale = 2f;
        public const float SandBlastRadius = 18f;
        public const int SandBlastLife = 150;
        public const int PincerSinkFrames = 40;

        //==================== 一阶段 3:沙鲨墙 ====================

        /// <summary>以玩家为中心盘旋,半径 35 格,策划 11.30</summary>
        public const float WallOrbitRadius = 560f;
        public const float WallOrbitSpeed = 17f;
        public const int WallJoinMax = 100;
        public const float WallJoinTolerance = 70f;
        /// <summary>盘旋圆心每帧向玩家收拢的比例与步长封顶</summary>
        public const float WallCenterLerp = 0.15f;
        public const float WallCenterMaxStep = 14f;
        /// <summary>三波,每波间隔 80 帧,一波内两排间隔 0.4 秒,策划 11.30</summary>
        public const int WallWaves = 3;
        public const int WallFirstDelay = 40;
        public const int WallWaveInterval = 80;
        public const int WallRowDelay = 24;
        /// <summary>石巨人火球速度 8(NPC.cs 石巨人 AI,弹幕 258 无重力)</summary>
        public const float WallSpeed = 8f;
        /// <summary>排的中心生在玩家身后 1150 像素,飞 2300 像素后消失</summary>
        public const float WallSpawnDist = 1150f;
        public const float WallTravel = 2300f;
        /// <summary>一排 110 格长,46 像素一只,共 39 只</summary>
        public const float WallLength = 1760f;
        public const float WallSpacing = 46f;
        public static int WallCount => (int)(WallLength / WallSpacing) + 1;
        /// <summary>离缺口中心 62 像素内的鲨鱼不生成,缺口净宽约 150 像素,翅膀能稳稳钻过</summary>
        public const float WallGapHalf = 62f;
        /// <summary>两排缺口共同经过的安全点,在玩家附近横向 ±260、纵向 -150 到 +50 内,落在物块里换位置</summary>
        public const float WallSafeReachX = 260f;
        public const float WallSafeUp = 150f;
        public const float WallSafeDown = 50f;
        public const int WallSafeTries = 10;
        /// <summary>鲨鱼贴图缩放与判定带,判定带比相邻间距窄 12 像素,窄于玩家宽度,墙是实的</summary>
        public const float WallSharkScale = 0.85f;
        public const float SharkBandHalfLength = 40f;
        public const float SharkBandHalfWidth = 17f;
        public const int WallExitFrames = 40;
        public static int WallRowsDoneAt => WallFirstDelay + (WallWaves - 1) * WallWaveInterval + WallRowDelay + (int)(WallSpawnDist / WallSpeed) + 30;

        //==================== 一、二阶段 4:雷暴 ====================

        /// <summary>预警区 6 格宽,相邻两区间距 7 格,一周期 13 格,策划 11.30</summary>
        public const float ZoneWidth = 96f;
        public const float ZoneGap = 112f;
        public const float ZonePeriod = ZoneWidth + ZoneGap;
        /// <summary>前三波铺在玩家两侧各 100 格内</summary>
        public const float ZoneSpreadRange = 1600f;
        /// <summary>闪电柱从沙面向上这么高,画到屏幕上沿以外</summary>
        public const float ZoneHeight = 1400f;
        /// <summary>预警 30 帧后落雷,判定 8 帧,余光 40 帧</summary>
        public const int ZoneWarn = 30;
        public const int ZoneHitFrames = 8;
        public const int ZoneAfterglow = 40;
        public const int StormWaveInterval = 50;
        public const int StormSpreadWaves = 3;
        public const int StormDenseWaves = 2;
        /// <summary>密集排列 6 个区覆盖 30 格,区与区重叠成一整条</summary>
        public const int DenseCount = 6;
        public const float DenseLength = 480f;
        /// <summary>密集条的近端在玩家前方 56 像素:看见了刹住或回头就出得去,闷头直冲出不去</summary>
        public const float DenseNearMargin = 56f;
        /// <summary>玩家横向速度低于它算站着不动,密集条直接盖在玩家身上</summary>
        public const float DenseStillSpeed = 1.5f;
        /// <summary>最后 8 道每 15 帧一道劈在玩家当前位置</summary>
        public const int FinalStrikes = 8;
        public const int FinalInterval = 15;
        public static int FinalStart => StormWaveInterval * (StormSpreadWaves + StormDenseWaves);
        public static int SmallStormEnd => FinalStart + (FinalStrikes - 1) * FinalInterval + ZoneWarn + ZoneAfterglow;
        /// <summary>二阶段追加:10 格宽的大区追玩家 90 帧,最后 24 帧追踪力衰减到 0 停下,停住 10 帧后劈下金色大闪电,共 2 次</summary>
        public const float BigZoneWidth = 160f;
        public const int BigTrack = 90;
        public const int BigTrackFade = 24;
        public const int BigHold = 10;
        public const int BigHitFrames = 10;
        public const float BigMaxSpeed = 9f;
        public const float BigLeadFrames = 20f;
        public const int BigCount = 2;
        public const int BigGap = 110;
        public static int BigFirstAt => FinalStart + (FinalStrikes - 1) * FinalInterval + ZoneWarn + 10;
        public static int BigStrikeAge => BigTrack + BigHold;
        public static int BigStormEnd => BigFirstAt + (BigCount - 1) * BigGap + BigStrikeAge + ZoneAfterglow;
        public const float BigShake = 6f;
        /// <summary>一阶段潜在玩家脚下 330 深;二阶段盘在玩家上方 520 处,半径 170</summary>
        public const float StormSwimDepth = 330f;
        public static readonly Vector2 StormHoverOffset = new(200f, -520f);
        public const float StormCoilRadius = 170f;
        public const float StormCoilSpeed = 11f;
        public const int StormSettleMax = 80;
        public const int StormExitFrames = 24;

        //==================== 二阶段 1:三连冲 ====================

        /// <summary>先跃到玩家侧上方,到位后战吼停 28 帧</summary>
        public static readonly Vector2 DashRiseOffset = new(420f, -380f);
        public const float DashRiseSpeed = 20f;
        public const int DashRiseMax = 56;
        public const int DashRoarHold = 28;
        public const int DashCount = 3;
        /// <summary>前摇 22 帧收速蓄势,第 12 帧锁向,其后只沿锁定方向修正;不画预警线</summary>
        public const int DashWindup = 22;
        public const int DashLockAt = 12;
        public const float DashWindupSpeed = 4f;
        /// <summary>冲 31 帧,每帧 32 像素,前 2 帧起速,合 960 像素即 60 格,策划 11.30</summary>
        public const float DashSpeed = 32f;
        public const int DashFly = 31;
        public const int DashRamp = 3;
        public const int DashBrake = 10;
        public const float DashBrakeSpeed = 16f;
        /// <summary>收招后至少转 8 帧、至多 44 帧,航向与玩家方向差 0.5 弧度内就进下一冲</summary>
        public const int DashTurnMin = 8;
        public const int DashTurnMax = 44;
        public const float DashTurnAlign = 0.5f;
        public const int DashExitFrames = 24;
        /// <summary>末冲随行 4 只沙鲨,上下各 2,策划 11.30</summary>
        public const int EscortPerSide = 2;
        public const float EscortSpacingY = 64f;
        public const float EscortSpacingBack = 72f;
        public const int EscortExitFrames = 150;
        /// <summary>末冲沿途留 12 发毒牙,各自出生时锁向</summary>
        public const int NeedleCount = 12;
        public const float NeedleStartSpeed = 1.6f;
        public const float NeedleAccel = 1.05f;
        public const float NeedleMaxSpeed = 15f;
        public const int NeedleChargeFrames = 20;
        public const int NeedleLife = 260;
        /// <summary>单数针瞄的提前量,按玩家速度乘这么多帧</summary>
        public const float NeedleLeadFrames = 26f;

        //==================== 二阶段 2:沙漠幽魂诅咒 ====================

        /// <summary>盘旋圆心在玩家侧上方,半径 190(大于脖子下限 150),速度 13</summary>
        public static readonly Vector2 CurseCenterOffset = new(300f, -340f);
        public const float CurseCircleRadius = 190f;
        public const float CurseCircleSpeed = 13f;
        public const int CurseJoinMax = 80;
        public const float CurseJoinTolerance = 50f;
        /// <summary>能量球 40 帧凝聚,之后每 10 帧一发,持续 4 秒,再胀 36 帧爆开</summary>
        public const int CoreGrow = 40;
        public const int CoreFireFrames = 240;
        public const int CoreFireInterval = 10;
        public const int CoreSwell = 36;
        public static int CoreExplodeAge => CoreGrow + CoreFireFrames + CoreSwell;
        public const int CoreBlastFrames = 10;
        public const int CoreFade = 24;
        public const float CoreRadius = 64f;
        public const float CoreSwellScale = 1.7f;
        public const float CoreBlastRadius = 210f;
        /// <summary>诅咒飞行速度 15,偶数发瞄提前点(20 帧),奇数发落在玩家 150 像素内的随机点</summary>
        public const float CurseSpeed = 15f;
        public const float CurseLeadFrames = 20f;
        public const float CurseNearRadius = 150f;
        /// <summary>到点或碰到玩家时爆,半径 7 格,判定在第 4 到 12 帧</summary>
        public const float CurseBlastRadius = 112f;
        public const int CurseBlastHitStart = 4;
        public const int CurseBlastHitEnd = 12;
        public const int CurseBlastLife = 40;
        /// <summary>能量球胀爆时向周围放 10 发不定点的诅咒,一直飞到寿命尽头</summary>
        public const int BurstCurses = 10;
        public const float BurstCurseSpeed = 9f;
        public const int BurstCurseLife = 170;
        /// <summary>眼冒金星 2.5 秒:被炸开 14 像素/帧,随后每帧速度乘 0.93、缓慢下沉,合计被推开约 200 像素</summary>
        public const int StunFrames = 150;
        public const float StunKnock = 14f;
        public const float StunDrag = 0.93f;
        public const float StunSink = 0.06f;
        public const float StunMaxSink = 2.2f;
        public const float StunDroop = -0.38f;
        public const int StunStars = 4;
        public const int CurseRecoverFrames = 24;

        //==================== 二阶段 3:蓝色大电球 ====================

        /// <summary>停在玩家侧前方,头对着玩家张口蓄力 1.5 秒,策划 11.30</summary>
        public static readonly Vector2 OrbHoldOffset = new(520f, -200f);
        public const int OrbApproachMax = 90;
        public const int OrbCharge = 90;
        /// <summary>半径 7 格</summary>
        public const float OrbRadius = 112f;
        /// <summary>追 9 秒,速度参照星云奥秘的追踪速度 4 稍快,转向每帧至多 0.02 弧度</summary>
        public const int OrbChase = 540;
        public const int OrbShrink = 30;
        public const float OrbSpeedStart = 2f;
        public const float OrbSpeed = 4.8f;
        public const int OrbAccelFrames = 40;
        public const float OrbTurnRate = 0.02f;
        /// <summary>追逐期间权威端每 40 帧对一次账</summary>
        public const int OrbSyncInterval = 40;
        /// <summary>放球后坐 30 帧:沿朝向反方向弹回,初速 9,每帧乘 0.86</summary>
        public const int OrbRecoil = 30;
        public const float OrbRecoilSpeed = 9f;
        public const float OrbRecoilDrag = 0.86f;
        /// <summary>蓄力到这一步之后球体才有判定</summary>
        public const int OrbHarmlessFrames = 30;
        public static int OrbLife => OrbCharge + OrbChase + OrbShrink;

        //==================== 三阶段:龙卷风 ====================

        /// <summary>龙卷风立在玩家朝场地中线一侧 40 格的沙面上,离边界旋风至少 300 像素</summary>
        public const float TornadoOffset = 640f;
        public const float TornadoWallMargin = 300f;
        /// <summary>高 80 格,顶宽 40 格,150 帧卷起</summary>
        public const float MaelstromHeight = 1280f;
        public const float MaelstromTopHalfWidth = 320f;
        public const float MaelstromBottomHalfWidth = 56f;
        public const int MaelstromFormFrames = 150;
        public const int MaelstromFadeFrames = 40;
        /// <summary>每 40 帧(FTW 30 帧)吐一只,速度 11,奇数只瞄提前点</summary>
        public static int TornadoSpitInterval => Main.getGoodWorld ? 30 : 40;
        public const float TornadoSharkSpeed = 11f;
        public const float TornadoLeadFrames = 30f;
        public const int TornadoSharkLife = 220;
        /// <summary>FTW 里沙鲨换成仙人球的概率,沿用旧版</summary>
        public const float TornadoCactusChance = 0.2f;
        public const float CactusSpeed = 9f;
        /// <summary>三阶段每隔这么多帧查一次沙尘暴还在不在</summary>
        public const int WeatherCheckFrames = 300;

        //==================== 表现 ====================

        /// <summary>眼睛在头部贴图里的像素坐标</summary>
        public static readonly Vector2 EyeInSprite = new(54f, 94f);
        /// <summary>二阶段背鳍辉光的常态亮度</summary>
        public const float GlowPhase2 = 0.75f;
        public const float GlowPhase3 = 1f;
        /// <summary>轮廓外环 12 抽、半径 5 像素,内环 8 抽、半径 2.5</summary>
        public const int OutlineTaps = 12;
        public const float OutlineRadius = 5f;
        public const int OutlineInnerTaps = 8;
        public const float OutlineInnerRadius = 2.5f;

        /// <summary>已经过的帧数在区间里的进度,钳到 0..1</summary>
        public static float Progress(int timer, int from, int length)
            => length <= 0 ? 1f : MathHelper.Clamp((timer - from) / (float)length, 0f, 1f);

        /// <summary>普通档基值转成弹幕 damage 字段,FTW 世界补上本体接触伤害多乘的比例</summary>
        public static int ProjDamage(int normalBase) {
            float mult = 1f;
            if (Main.getGoodWorld && !Main.GameModeInfo.IsJourneyMode) {
                float m = Main.GameModeInfo.EnemyDamageMultiplier;
                mult = (m + 1f) / m;
            }
            return Math.Max(1, (int)Math.Round(normalBase * mult));
        }
    }
}
