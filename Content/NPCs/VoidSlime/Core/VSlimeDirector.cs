using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>
    /// 虚空史莱姆 11.30 重做的全部数值,状态里只留姿态与亮度系数
    /// 设计稿按格写的距离一律换成像素,1 格 = 16 像素;拍点都是状态 Timer 的区间
    /// 弹幕 damage 字段存设计稿的「基础伤害」,命中时原版乘 2 再乘难度倍率 1 / 2 / 3,正好是设计稿的三档
    /// 本体接触伤害三档不成倍数,由宿主在 ApplyDifficultyAndPlayerScaling 里按难度覆写
    /// </summary>
    public static class VSlimeDirector
    {
        public const float Tile = 16f;

        //==================== 基础数值 ====================

        /// <summary>普通 / 专家 / 大师 = 75 万 / 120 万 / 150 万,多人加成照原版另乘</summary>
        public const int LifeNormal = 750000;
        public const int LifeExpert = 1200000;
        public const int LifeMaster = 1500000;
        /// <summary>接触伤害 260 / 390 / 520</summary>
        public const int ContactNormal = 260;
        public const int ContactExpert = 390;
        public const int ContactMaster = 520;
        public const int Defense = 80;
        public const float DamageReduction = 0.2f;
        /// <summary>接触命中给虚空之火 2.5 秒,不随难度变</summary>
        public const int VoidFireFrames = 150;
        /// <summary>一阶段 100%→50% 进归墟;归墟回满,二阶段 100%→40% 坍缩成死兆星</summary>
        public const float MaelstromLifeRatio = 0.5f;
        public const float CollapseLifeRatio = 0.4f;
        /// <summary>离最近的玩家超过 250 格脱战</summary>
        public const float MaxFindDistance = 250f * Tile;
        public const int NoTargetDespawnFrames = 150;
        /// <summary>史莱姆形态的受击判定框与绘制倍率,贴图 168x118,屏上约 218x153</summary>
        public static readonly Vector2 BodySize = new Vector2(170f, 110f);
        public const float BodyDrawScale = 1.3f;
        /// <summary>ftw 里缩到彩虹史莱姆那么大(原版 60x42)</summary>
        public const float FtwScale = 0.38f;
        /// <summary>判定框每帧最多变化这么多像素</summary>
        public const float HitboxStep = 14f;

        //==================== 伤害档(弹幕基础伤害) ====================

        /// <summary>彩色辉星 128 / 256 / 384,蓝色追踪辉星与彗星爆出的辉星同档</summary>
        public const int DmgStar = 64;
        /// <summary>彩虹激光 164 / 328 / 492</summary>
        public const int DmgRainbowLaser = 82;
        /// <summary>星辰射线 150 / 300 / 450</summary>
        public const int DmgStarRay = 75;
        /// <summary>星云箭矢 144 / 288 / 432</summary>
        public const int DmgNebulaArrow = 72;
        /// <summary>彗星史莱姆射弹 150 / 300 / 450</summary>
        public const int DmgComet = 75;
        /// <summary>被吸入的普通史莱姆 108 / 216 / 324</summary>
        public const int DmgSuckedSlime = 54;
        /// <summary>史莱姆归墟本体 250 / 500 / 750,按弹幕倍率换算</summary>
        public const int MaelstromContact = 125;
        /// <summary>三体运动的伴星 200 / 400 / 600,暗离子球 132 / 264 / 396</summary>
        public const int DmgCompanionStar = 100;
        public const int DmgIonOrb = 66;
        /// <summary>终极黑洞直接 9999</summary>
        public const int DmgUltimateHole = 9999;
        /// <summary>对撞黑洞 200 / 400 / 600</summary>
        public const int DmgCollideHole = 100;
        /// <summary>最终闪光 320 / 640 / 960</summary>
        public const int DmgFinalFlash = 160;
        /// <summary>尾杀星系 150 / 300 / 450</summary>
        public const int DmgGalaxy = 75;

        //==================== 限制圈 ====================

        /// <summary>常态半径 120 格,彩虹激光缩到 80 格,归墟起 90 格,尾杀 100 格</summary>
        public const float ArenaRadius = 120f * Tile;
        public const float ArenaLaserRadius = 80f * Tile;
        public const float ArenaMaelstromRadius = 90f * Tile;
        public const float ArenaFinaleRadius = 100f * Tile;
        /// <summary>半径每帧最多变化这么多像素,120 格缩到 80 格约 1.3 秒</summary>
        public const float ArenaRadiusStep = 8f;
        /// <summary>圈心每秒约 30 格追向本体,一帧 8 像素</summary>
        public const float ArenaFollowSpeed = 30f * Tile / 60f;
        /// <summary>玩家离圈边 16 格以内时才显现玩家附近的一段</summary>
        public const float ArenaRevealDistance = 16f * Tile;
        /// <summary>圈外吸力:越界 0 到 PullFullDepth 像素线性升到这个速度,单位是像素每帧</summary>
        public const float ArenaPullSpeed = 9f;
        public const float ArenaPullFullDepth = 220f;
        /// <summary>衰变每次续的时长,回到圈内很快消失</summary>
        public const int DecayRefreshFrames = 12;
        /// <summary>二阶段起宇宙空间每次续的时长,Boss 消失后半秒内消失</summary>
        public const int CosmicRefreshFrames = 30;
        /// <summary>落点离圈边至少这么远,本体不贴着圈沿出招</summary>
        public const float ArenaAnchorMargin = 340f;

        //==================== 节奏 ====================

        /// <summary>招与招之间固定 45 帧</summary>
        public const int AttackGap = 45;
        /// <summary>连接段绕玩家画弧游动:半径与每帧最多转过的角度</summary>
        public const float OrbitRadius = 30f * Tile;
        public const float OrbitTurn = 0.035f;
        public const float OrbitSpeed = 24f;
        public const int AttackTimeoutFrames = 60 * 20;
        /// <summary>传送:前 TeleportOut 帧缩进虚空,落点先亮 TeleportIn 帧星门再吐出来</summary>
        public const int TeleportOut = 18;
        public const int TeleportIn = 16;
        /// <summary>弹簧形变的刚度与阻尼,各端同一个确定性弹簧</summary>
        public const float SpringStiffness = 0.16f;
        public const float SpringDamping = 0.2f;

        //==================== 演出 ====================

        /// <summary>开场:流星在玩家上方高空出现,坠到玩家身旁化成史莱姆;镜头全程看着流星</summary>
        public const int EntranceFrames = 210;
        public const int EntranceImpactFrame = 150;
        public const float EntranceMeteorHeight = 1500f;
        public const float EntranceMeteorSide = 900f;
        public const float EntranceLandSide = 320f;
        /// <summary>死亡结算前的容差,客户端计时落后几帧时不把自己救活</summary>
        public const int DeathKillTolerance = 10;

        //==================== 一阶段 1 重力大跳 ====================

        /// <summary>一阶段 4 跳,二阶段 5 跳</summary>
        public static int JumpCount(int form) => form >= VSlimeForm.Singularity ? 5 : 4;
        /// <summary>一跳的节拍:压缩蓄力 → 斜向腾起到弧顶 → 弧顶停顿 → 极速下砸 → 砸地后 45 帧接下一跳</summary>
        public const int JumpCrouch = 16;
        public const int JumpRise = 26;
        /// <summary>弧顶停 12 帧重新锁定落点并亮出标记,下砸 14 帧,落点从亮出到砸下共 26 帧</summary>
        public const int JumpHang = 12;
        public const int JumpDive = 14;
        public const int JumpRecover = 45;
        /// <summary>重新锁定时按玩家速度外推的帧数</summary>
        public const float JumpLead = 7f;
        public const int JumpCycle = JumpCrouch + JumpRise + JumpHang + JumpDive + JumpRecover;
        /// <summary>弧顶高出起跳点与落点中较高者 26 格,水平只走到 35%,读作稍微倾斜的高跳</summary>
        public const float JumpApexHeight = 26f * Tile;
        public const float JumpApexLean = 0.35f;
        /// <summary>砸地两圈辉星,每圈 20 发,两圈错开半个间隔,外圈快内圈慢</summary>
        public const int JumpRingCount = 20;
        public const float JumpRingFast = 12f;
        public const float JumpRingSlow = 7.5f;
        /// <summary>二阶段每次砸地另放 4 发快速追踪的蓝色辉星</summary>
        public const int JumpHomingCount = 4;
        public const float HomingSpeed = 11f;
        public const float HomingTurn = 0.05f;
        public const int HomingFrames = 70;

        //==================== 一阶段 2 辉星坠落 ====================

        /// <summary>传送门停在玩家上方 20 格,左右各 80 格内放一排辉星</summary>
        public const float PortalHeight = 20f * Tile;
        public const float RainHalfWidth = 80f * Tile;
        public static int RainRows(int form) => form >= VSlimeForm.Singularity ? 8 : 6;
        public static int RainInterval(int form) => form >= VSlimeForm.Singularity ? 40 : 50;
        /// <summary>变成传送门的帧数,第一排在它之后</summary>
        public const int PortalMorph = 24;
        /// <summary>一排内相邻辉星的间距与初速都随机</summary>
        public const float RainSpacingMin = 70f;
        public const float RainSpacingMax = 135f;
        public const float RainSpeedMin = 0.5f;
        public const float RainSpeedMax = 4f;
        /// <summary>辉星先在原地凝出 14 帧再下落,下落每帧加速到上限</summary>
        public const int RainHold = 14;
        public const float RainAccel = 0.32f;
        public const float RainMaxSpeed = 20f;
        /// <summary>二阶段每秒从屏幕外按玩家位置拉一道预警线,0.3 秒后沿线射一发星云箭矢</summary>
        public const int RainArrowInterval = 60;
        public const int RainArrowWarn = 18;
        public const float RainArrowDistance = 1150f;
        public const float RainArrowSpeed = 26f;

        //==================== 一阶段 3 彩虹激光 ====================

        /// <summary>8 道 6 格粗,预警 1 秒;一阶段顺时针转 270 度,转速从 0.012 线性加到 0.04 弧度每帧</summary>
        public const int LaserBeams = 8;
        public const float LaserWidth = 6f * Tile;
        /// <summary>判定半宽比视觉略窄</summary>
        public const float LaserHitHalfWidth = 40f;
        public const float LaserLength = 2700f;
        public const int LaserWarn = 60;
        public const float LaserSweep = MathHelper.Pi * 1.5f;
        public const float LaserSpinStart = 0.012f;
        public const float LaserSpinEnd = 0.04f;
        public const int LaserFade = 20;
        /// <summary>扫完 270 度所需帧数:匀加速的平均角速度乘时长等于总角度</summary>
        public static int LaserSweepFrames(float sweep) => (int)MathF.Ceiling(2f * sweep / (LaserSpinStart + LaserSpinEnd));
        /// <summary>二阶段:每段只转 75 度,8 道与 6 道交替反向,共 4 段;换段时新的一组先亮 30 帧预警线,公平阀</summary>
        public const float LaserExSweep = MathHelper.Pi * 75f / 180f;
        public const int LaserExSegments = 4;
        public const int LaserExBeamsAlt = 6;
        public const int LaserExWarn = 30;

        //==================== 一阶段 4 星辰射线 ====================

        /// <summary>玩家上方或下方 26 格处一条 40 格长的水平线,均匀排 20 个十字光点</summary>
        public const int RayPoints = 20;
        public const float RayLineLength = 40f * Tile;
        public const float RayLineOffset = 26f * Tile;
        /// <summary>预警线成形 1.75 秒后射出(二阶段 1.5 秒);射出前 20 帧锁死方向,之后不再改</summary>
        public static int RayCharge(int form) => form >= VSlimeForm.Singularity ? 90 : 105;
        public const int RayLockBefore = 20;
        /// <summary>预判:按玩家速度外推这么多帧</summary>
        public const float RayLead = 26f;
        public const float RaySpeed = 46f;
        public const int RayLife = 60;
        /// <summary>一阶段射出 15 帧后另一侧再起一排,4 轮;二阶段射出当帧就起下一排,6 轮</summary>
        public static int RayRounds(int form) => form >= VSlimeForm.Singularity ? 6 : 4;
        public static int RayNextDelay(int form) => form >= VSlimeForm.Singularity ? 0 : 15;
        /// <summary>光点出现到预警线亮满的帧数</summary>
        public const int RayPointGrow = 14;

        //==================== 一阶段 5 星辰利箭 ====================

        /// <summary>传送到玩家周围 22 格;一次连射 12 发,再传到玩家前进方向附近连射 15 发,共 4 轮(二阶段 3 轮)</summary>
        public const float ArrowTeleportDistance = 22f * Tile;
        public const int ArrowVolleyA = 12;
        public const int ArrowVolleyB = 15;
        public const int ArrowVolleyFrames = 60;
        public static int ArrowRounds(int form) => form >= VSlimeForm.Singularity ? 3 : 4;
        public const float ArrowSpeed = 22f;
        public const float ArrowMaxSpeed = 34f;
        public const int ArrowLife = 120;
        /// <summary>二阶段十字形齐射每发转这么多,一支瞄准玩家,其余三支与它成十字</summary>
        public const float ArrowCrossSpin = 0.16f;

        //==================== 一阶段 6 彗星史莱姆 ====================

        /// <summary>跳到玩家身旁 24 格后转飞行,周身 10 只彗星,3 秒内逐只扔出</summary>
        public const int CometCount = 10;
        public const float CometOrbitRadius = 150f;
        public const int CometLeapFrames = 40;
        public const int CometSummonFrames = 30;
        public const int CometThrowFrames = 180;
        public const float CometSpeed = 14f;
        public const float CometTurn = 0.018f;
        /// <summary>飞出 70 格或命中时爆出一圈 16 发加速辉星</summary>
        public const float CometRange = 70f * Tile;
        public const int CometBurst = 16;
        public const float CometBurstSpeed = 2f;
        public const float CometBurstAccel = 1.045f;
        public const float CometBurstMaxSpeed = 15f;

        //==================== 转阶段:史莱姆归墟 ====================

        /// <summary>化成漩涡 70 帧;法阵半径 75 格,12 个星座均匀排在边上,随法阵慢慢转</summary>
        public const int MaelstromForm = 70;
        public const float CircleRadius = 75f * Tile;
        public const int Constellations = 12;
        public const float CircleSpin = 0.0012f;
        /// <summary>星座血量 1.5 万 / 2 万 / 2.5 万</summary>
        public const int ConstellationLifeNormal = 15000;
        public const int ConstellationLifeExpert = 20000;
        public const int ConstellationLifeMaster = 25000;
        /// <summary>漩涡的可见半径与判定半径</summary>
        public const float MaelstromRadius = 150f;
        public const float MaelstromHitRadius = 110f;
        /// <summary>史莱姆从这个半径外生成,慢速吸向圆心;三种方式各 6 秒轮换</summary>
        public const float SuckSpawnRadius = 88f * Tile;
        public const float SuckSpeed = 3.2f;
        public const int SuckPatternFrames = 360;
        /// <summary>直线:每轮 20 只,每 30 帧一轮;旋转:每轮 9 只,每 20 帧一轮;随机:每 20 帧一轮,8 到 12 只</summary>
        public const int SuckLineCount = 20;
        public const int SuckLineInterval = 30;
        public const int SuckSpiralCount = 9;
        public const int SuckSpiralInterval = 20;
        public const float SuckSpiralTurn = 0.006f;
        public const int SuckRandomMin = 8;
        public const int SuckRandomMax = 12;
        public const int SuckRandomInterval = 20;
        /// <summary>离漩涡中心这么近时开始沿径向拉长并融进去</summary>
        public const float SuckMergeRadius = 260f;
        /// <summary>全部星座碎掉后法阵 60 帧散成紫色粒子,随后 80 帧变身奇点史莱姆</summary>
        public const int CircleFade = 60;
        public const int SingularityReveal = 80;

        //==================== 二阶段 2 三体运动 ====================

        /// <summary>
        /// 持续 4 秒,前后各 30 帧从本体里分出两颗伴星、再收回去;三星在质心系里按软化引力互绕,质心每帧最多 TriApproach 像素逼向玩家
        /// 引力常数取到三角形排布时绕一圈约 2.5 秒;星离质心超过 TriMaxRadius 有一道弹簧拉回来,三星不出屏幕
        /// </summary>
        public const int TriDuration = 240;
        public const int TriMorph = 30;
        public const float TriSpread = 230f;
        public const float TriGravity = 36000f;
        public const float TriSoftening = 60f;
        public const float TriMaxRadius = 380f;
        public const float TriApproach = 9f;
        public const float TriStarRadius = 56f;
        public const float TriStarHitRadius = 44f;
        /// <summary>每 0.75 秒三颗星各放 6 个金色暗离子球</summary>
        public const int TriOrbInterval = 45;
        public const int TriOrbCount = 6;
        public const float TriOrbSpeed = 7f;

        //==================== 二阶段 7 / 三阶段 2 辉星爆发 ====================

        /// <summary>传送门静止 10 秒,每圈 20 发;前 5 秒每 30 帧一圈,后 5 秒每 20 帧(三阶段每 15 帧);相邻两圈错开半个间隔</summary>
        public const int BurstDuration = 600;
        public const int BurstHalf = 300;
        public const int BurstCount = 20;
        public const int BurstIntervalEarly = 30;
        public static int BurstIntervalLate(int form) => form >= VSlimeForm.DeathStar ? 15 : 20;
        public const float BurstSpeed = 6.5f;
        public const float BurstAccel = 1.012f;
        public const float BurstMaxSpeed = 13f;

        //==================== 坍缩与死兆星 ====================

        /// <summary>0-90 吸积盘收缩成黑洞,90-150 黑洞缩成白点,150 爆闪生成死兆星,150-230 落定</summary>
        public const int CollapseShrink = 90;
        public const int CollapseFlash = 150;
        public const int CollapseFrames = 230;
        /// <summary>死兆星受击判定是半径 6 格的圆,体型约史莱姆之母(114x100)</summary>
        public const float DeathStarHitRadius = 6f * Tile;
        public const float DeathStarDrawScale = 1.05f;
        /// <summary>白色星环三层,半径与倾斜</summary>
        public static readonly float[] RingRadii = { 120f, 156f, 196f };

        //==================== 三阶段 1 终极黑洞 ====================

        /// <summary>逼近到玩家 30 格,闪白光,45 帧内长成半径 25 格的黑洞;成形前没有伤害</summary>
        public const float HoleApproach = 30f * Tile;
        public const int HoleApproachFrames = 40;
        public const int HoleGrow = 45;
        public const float HoleRadius = 25f * Tile;
        /// <summary>
        /// 成形后黑洞下沿悬在玩家头顶 20 格,圆心高出玩家 45 格;设计稿按圆心 20 格算会把玩家直接吞进半径 25 格的视界里
        /// 之后下沿与玩家的间距每帧收 HoleCreep 像素,5 秒收掉约 9 格,持续 5 秒
        /// </summary>
        public const float HoleHoverGap = 20f * Tile;
        public const int HoleDuration = 300;
        public const float HoleCreep = 0.5f;
        /// <summary>成形时从逼近点升到悬停点的限速,45 帧走完约 640 像素</summary>
        public const float HoleRiseSpeed = 18f;
        /// <summary>悬停时跟玩家的限速,比玩家飞得慢,横着跑能把它甩在身后</summary>
        public const float HoleFollowSpeed = 6f;
        /// <summary>5 秒后视界 36 帧内收回死兆星</summary>
        public const int HoleClose = 36;
        /// <summary>接触判定半径比视界小 8%</summary>
        public const float HoleHitShrink = 0.92f;
        /// <summary>
        /// 吸力每帧把玩家挪这么多像素,按距离衰减到四成:离圆心 45 格处约 3.3;后期翅膀横飞 9 到 12、下落 10,顶得住
        /// </summary>
        public const float HolePull = 4.2f;
        public const float HolePullRange = 120f * Tile;
        /// <summary>透镜强度与半径,VDScreenFx 0.05 到 0.12 可读,这里取满</summary>
        public const float HoleLens = 0.12f;
        public const float HoleLensRadius = HoleRadius * 2.2f;
        /// <summary>
        /// 从玩家那一侧 120 格外每 4 帧吸入 2 发彩虹星弹,出生方位在黑洞指向玩家的方向左右 55 度内
        /// 初速径向 6、切向 10,引力外圈先拐出一道弧再拉丝没入视界,约 60 帧没入(feed_check.py 实测)
        /// 收尾前 70 帧停止出星,视界收拢前场上的星基本都已没入
        /// </summary>
        public const float HoleFeedRadius = 120f * Tile;
        public const int HoleFeedInterval = 4;
        public const int HoleFeedCount = 2;
        public const float HoleFeedSpread = MathHelper.Pi * 55f / 180f;
        public const float HoleFeedRadial = 6f;
        public const float HoleFeedTangent = 10f;
        public const int HoleFeedStop = 70;

        //==================== 三阶段 3 黑洞对撞 ====================

        /// <summary>
        /// 两个黑洞在玩家两侧 40 格对称生成,40 帧绕玩家极速转到随机方位,转完立刻对撞,炸出 15 发辉星;对撞后 30 帧接下一次,共 5 次
        /// 对撞路线(两黑洞连线)是开打那一刻就定死的,在旋转的最后 CollideWarn 帧亮出来,加上冲撞的 16 帧,够人离开那条线
        /// </summary>
        public const float CollideDistance = 40f * Tile;
        public const int CollideSpawn = 20;
        public const int CollideOrbit = 40;
        public const int CollideWarn = 20;
        public const int CollideRush = 16;
        public const int CollideRest = 30;
        public const int CollideRounds = 5;
        public const int CollideCycle = CollideSpawn + CollideOrbit + CollideRush + CollideRest;
        public const float CollideHoleRadius = 70f;
        public const int CollideBurst = 15;

        //==================== 三阶段 4 彩虹激光 2.0 ====================

        /// <summary>白光一闪,逼近到玩家 60 格以内,16 道随机方向的预警线 45 帧后射出,射线存在 45 帧;共 6 次</summary>
        public const float Laser2Range = 60f * Tile;
        public const float Laser2Step = 10f * Tile;
        public const int Laser2Move = 24;
        public const int Laser2Lines = 16;
        public const int Laser2Warn = 45;
        public const int Laser2Fire = 45;
        public const int Laser2Rounds = 6;
        public const int Laser2Cycle = Laser2Move + Laser2Warn + Laser2Fire;
        /// <summary>
        /// 公平阀:先在玩家身边 6 格内掷一个安全点,16 条线离它都至少 Laser2SafeGap(判定半宽 40 再加一个玩家身位),最远 Laser2Spread
        /// 站到安全点就一条都碰不到
        /// </summary>
        public const float Laser2SafeGap = 84f;
        public const float Laser2Spread = 560f;
        public const float Laser2SafeJitter = 6f * Tile;

        //==================== 三阶段 5 最终闪光 ====================

        /// <summary>
        /// 逼近到玩家 20 格后静止,40 度扇形预警从玩家方向偏 270 度处顺时针追向玩家,2.5 秒后爆发
        /// 射线每秒 135 度,离死兆星 20 格处要每帧约 12 像素才跟得上,贴近了更容易:躲法是绕着它跑在射线前头
        /// </summary>
        public const float FlashApproach = 20f * Tile;
        public const int FlashApproachFrames = 50;
        public const float FlashSpread = MathHelper.Pi * 40f / 180f;
        public const int FlashCharge = 150;
        /// <summary>射线每秒转 135 度;顺时针 3 秒,1 秒内反向加速,逆时针 3 秒,最后 50 帧熄灭</summary>
        public const float FlashSpin = MathHelper.Pi * 135f / 180f / 60f;
        public const int FlashSpinA = 180;
        public const int FlashTurn = 60;
        public const int FlashSpinB = 180;
        public const int FlashFadeOut = 50;
        public const float FlashLength = 3200f;
        /// <summary>判定扇角比视觉窄 15%</summary>
        public const float FlashHitShrink = 0.85f;
        /// <summary>射线期间每 12 帧从天上掉一颗辉星</summary>
        public const int FlashStarInterval = 12;

        //==================== 尾杀 ====================

        /// <summary>
        /// 0-120 散发白色粒子停住,120 白色十字闪光爆炸,之后 9 秒内每 9 帧射出一个星系,共 60 个;圈半径改到 100 格
        /// 设计稿写「缩小至 100 格」,但归墟起已经是 90 格,按数字执行,实际是放宽 10 格,让「飞出 90 格」落在圈内
        /// 尾杀期间圈外只吸不给衰变,玩家不会被圈白白耗死;星系照常伤人
        /// </summary>
        public const int FinaleStill = 120;
        public const int FinaleLaunch = 540;
        public const int FinaleGalaxyInterval = 9;
        public const float GalaxySpeedMin = 4f;
        public const float GalaxySpeedMax = 9f;
        /// <summary>十字闪光从爆炸那一拍起 40 帧内张开再褪去</summary>
        public const int FinaleCrossFrames = 40;
        /// <summary>星系的大小(像素,光女皇约 200 宽)、飞多远淡出消失</summary>
        public const float GalaxySizeMin = 150f;
        public const float GalaxySizeMax = 380f;
        public const float GalaxyTravel = 115f * Tile;
        /// <summary>全部星系飞出 90 格后收光结算;最慢的星系 6 秒也飞出去了,发射结束 8 秒还没清完就直接收尾</summary>
        public const float FinaleClearDistance = 90f * Tile;
        public const int FinaleClearTimeout = 480;
        /// <summary>收尾:残核 36 帧收缩成一点微芒,画面朝它吸暗;随后 30 帧白光从它那里往外吞满全屏,满了就结算</summary>
        public const int FinaleGlimmer = 36;
        public const int FinaleWhiteRise = 30;

        //==================== 小工具 ====================

        /// <summary>已经过的帧数在区间里的进度,钳到 0..1</summary>
        public static float Progress(int timer, int from, int length)
            => length <= 0 ? 1f : MathHelper.Clamp((timer - from) / (float)length, 0f, 1f);

        public static float EaseOut(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return 1f - (1f - t) * (1f - t);
        }

        public static float EaseIn(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t;
        }

        public static float Smooth(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>把点收进限制圈以内,离圈边至少 margin</summary>
        public static Vector2 ClampToArena(VSlimeStateContext ctx, Vector2 point, float margin = ArenaAnchorMargin) {
            if (!ctx.ArenaActive) {
                return point;
            }
            Vector2 d = point - ctx.ArenaCenter;
            float limit = Math.Max(80f, ctx.ArenaRadius - margin);
            float length = d.Length();
            return length > limit ? ctx.ArenaCenter + d / length * limit : point;
        }
    }
}
