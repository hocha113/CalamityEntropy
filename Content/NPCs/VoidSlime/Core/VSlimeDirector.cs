using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>
    /// 虚空史莱姆全阶段数值常量(1格=16px,阶段帧按Timer区间判定)
    /// 弹幕传基础伤害,命中由原版乘2再乘难度倍率1/2/3;本体接触伤由ApplyDifficultyAndPlayerScaling覆写
    /// </summary>
    public static class VSlimeDirector
    {
        public const float Tile = 16f;

        //基础数值
        public const int LifeNormal = 440000; //普通44万/专家88万/大师132万(多人另乘)
        public const int LifeExpert = 880000;
        public const int LifeMaster = 1320000;
        public const int ContactNormal = 260; //接触伤害260/390/520
        public const int ContactExpert = 390;
        public const int ContactMaster = 520;
        public const int Defense = 90;
        public const float DamageReduction = 0.225f;
        public const int VoidFireFrames = 150; //接触虚空之火2.5秒(帧)
        public const float MaelstromLifeRatio = 0.5f; //一阶段50%血进归墟
        public const float CollapseLifeRatio = 0.4f; //二阶段40%血坍缩
        public const float MaxFindDistance = 250f * Tile; //脱战距离(px)
        public const int NoTargetDespawnFrames = 150; //帧
        public static readonly Vector2 BodySize = new Vector2(170f, 110f); //受击框(px,贴图168x118)
        public const float BodyDrawScale = 1.3f; //绘制倍率(屏上约218x153)
        public const float FtwScale = 0.38f; //ftw缩放(约60x42)
        public const float HitboxStep = 14f; //判定框每帧最大变化(px)

        //弹幕基础伤害
        public const int DmgStar = 66; //彩色辉星132/264/396(含蓝追踪与彗星爆星)
        public const int DmgRainbowLaser = 82; //彩虹激光164/328/492
        public const int DmgNebulaArrow = 72; //星云箭矢144/288/432
        public const int DmgComet = 75; //彗星史莱姆150/300/450
        public const int DmgSuckedSlime = 54; //吸入史莱姆108/216/324
        public const int MaelstromContact = 125; //归墟本体250/500/750
        public const int DmgIonOrb = 66; //金色暗离子球132/264/396
        public const int DmgUltimateHole = 9999; //终极黑洞直伤
        public const int DmgCollideHole = 100; //对撞黑洞与小黑洞200/400/600
        public const int DmgFinalFlash = 130; //最终闪光射线260/520/780
        public const int DmgBlackSun = 75; //黑日激光150/300/450
        public const int DmgGalaxy = 75; //尾杀星系150/300/450

        //限制圈
        public const float ArenaRadius = 120f * Tile; //一阶段半径(px)
        public const float ArenaMaelstromRadius = 90f * Tile; //归墟起半径(px)
        public const float ArenaFinaleRadius = 85f * Tile; //尾杀半径(px)
        public const float ArenaRadiusStep = 8f; //半径每帧变化上限(px)
        public const float ArenaEntranceStep = 27f; //开场60帧内扩满步长(px/帧)
        public const float ArenaFollowSpeed = 40f * Tile / 60f; //圈心追本体(40格/秒)
        public const float ArenaRevealDistance = 16f * Tile; //近边显现距离(px)
        public const float ArenaPullSpeed = 9f; //圈外满吸力(px/帧)
        public const float ArenaPullFullDepth = 220f; //满吸力越界深度(px)
        public const int DecayRefreshFrames = 12; //衰变续期(帧)
        public const int CosmicRefreshFrames = 30; //二阶段宇宙空间续期(帧)
        public const float ArenaAnchorMargin = 340f; //落点离圈边留白(px)

        //节奏与外观
        public const int AttackGap = 45; //招式间隔(帧)
        public const float OrbitRadius = 30f * Tile; //衔接绕飞半径(px)
        public const float OrbitTurn = 0.035f; //绕飞每帧最大转角(弧度)
        public const float OrbitSpeed = 24f; //px/帧
        public const int AttackTimeoutFrames = 60 * 20; //帧
        public const int TeleportOut = 18; //缩进虚空(帧)
        public const int TeleportIn = 16; //落点星门展开(帧)
        public const float SpringStiffness = 0.16f; //确定性弹簧刚度
        public const float SpringDamping = 0.2f;
        public const int HitSquashCooldown = 60; //受击压扁冷却(帧,每秒至多一次)
        public const int HitSquashBurstFrames = 3; //短时多段受击合算窗(帧)
        public const int HitSquashAccumMemory = 24; //低伤累计记忆(帧)
        public const int HitSquashMinDamage = 120; //触发压扁最低累计伤害
        public const int HitSquashFullDamage = 2400; //满幅压扁对应伤害
        public const float HitSquashMinImpulse = 0.08f; //轻击弹簧冲量
        public const float HitSquashMaxImpulse = 0.2f; //重击弹簧冲量上限
        public const float HitSquashCritBonus = 0.025f; //暴击附加冲量
        public const float HitSquashDeathStarScale = 0.65f; //死兆星刚性系数
        public const int EntranceFrames = 210; //开场流星总时长(帧)
        public const int EntranceImpactFrame = 150; //落地帧
        public const float EntranceMeteorHeight = 1500f; //px
        public const float EntranceMeteorSide = 900f; //px
        public const float EntranceLandSide = 320f; //px
        public const int DeathKillTolerance = 10; //客户端击杀容差(帧)
        public const int OutlineLead = 24; //起手描边提前量(帧)
        public const float AfterimageMinSpeed = 3f; //残影阈值(px/帧)

        //重力大跳
        public static int JumpCount(int form) => form >= VSlimeForm.Singularity ? 5 : 4; //一阶段4跳,二阶段5跳
        public const int JumpCrouch = 16; //蓄力(帧)
        public const int JumpRise = 26; //腾起(帧)
        public const int JumpHang = 12; //弧顶停顿重锁(帧)
        public const int JumpDive = 14; //下砸(帧)
        public const int JumpRecover = 54; //一阶段后摇(帧)
        public const int JumpRecoverSingularity = 24; //二阶段后摇(帧,合蓄力共40帧)
        public const float JumpLead = 7f; //重锁外推(帧)
        public const float JumpSingularityOffset = 20f * Tile; //二阶段落点相对玩家左右偏移(px)
        public static int JumpCycle(int form) => JumpCrouch + JumpRise + JumpHang + JumpDive + (form >= VSlimeForm.Singularity ? JumpRecoverSingularity : JumpRecover);
        public const float JumpApexHeight = 26f * Tile; //弧顶高出起落点较高者(px)
        public const float JumpApexLean = 0.35f; //弧顶水平比例
        public static int JumpRingCount(int form) => 20; //双圈每圈20发
        public const float JumpRingFast = 12f; //外圈速度(px/帧)
        public const float JumpRingSlow = 7.5f; //内圈速度(px/帧)
        public const float HomingSpeed = 11f; //辉星追踪速度(px/帧)
        public const float HomingTurn = 0.05f; //弧度/帧
        public const int HomingFrames = 70; //帧

        //辉星坠落
        public const float PortalHeight = 25f * Tile; //传送门悬顶高度(px)
        public const float RainHalfWidth = 80f * Tile; //单侧铺开半宽(px)
        public static int RainRows(int form) => form >= VSlimeForm.Singularity ? 8 : 6; //一阶段6排,二阶段8排
        public const int RainInterval = 60; //每排间隔(帧)
        public const int PortalMorph = 24; //变身传送门(帧)
        public const float RainSpacingMin = 7f * Tile; //同行间距下限(px)
        public const float RainSpacingMax = 9f * Tile; //同行间距上限(px)
        public const float RainSpeedMin = 0.4f; //初速下限(px/帧)
        public const float RainSpeedMax = 3.2f; //初速上限(px/帧)
        public const int RainHold = 14; //凝出悬停(帧)
        public const float RainAccel = 0.256f; //下落加速度(px/帧^2)
        public const float RainMaxSpeed = 16f; //下落上限(px/帧)
        public const int RainRiftInterval = 150; //二阶段附加裂隙间隔(帧)
        public const float RainRiftTilt = MathHelper.Pi * 18f / 180f; //偏离水平18度

        //空间裂隙
        public const float RiftSide = 38f * Tile; //侧边悬停距(px)
        public const float RiftHoverSpeed = 18f; //px/帧
        public const float RiftHoverAccel = 0.06f;
        public static int GelInterval(int form) => 36; //帧(每36帧一波紫色大辉星)
        public const int RiftStarCountMin = 3; //每波最少发数
        public const int RiftStarCountMax = 4; //每波最多发数
        public const float RiftStarSpreadY = 18f * Tile; //玩家上下各18格扩散幅度(px)
        public const float RiftStarScale = 1.42f; //大号紫色辉星缩放倍率
        public const float RiftStarSpeedMin = 6.5f; //px/帧
        public const float RiftStarSpeedMax = 14.5f; //px/帧
        public const float RiftStarAccel = 1.02f;
        public const float RiftStarMaxSpeed = 19f; //px/帧
        public const int GelPerWaveMin = 3;
        public const int GelPerWaveMax = 4;
        public const float GelSpeedMin = 7f; //px/帧
        public const float GelSpeedMax = 10f; //px/帧
        public const float GelSpread = MathHelper.Pi * 14f / 180f; //出手偏角14度
        public const float GelLevelRate = 0.12f; //约20帧拉平
        public const float GelAccel = 1.03f;
        public const float GelMaxSpeed = 17f; //px/帧
        public const int GelLife = 200; //帧
        public const int DmgRiftGel = 66; //凝胶与大紫辉星同档伤害132/264/396
        public const float RiftTilt = MathHelper.Pi * 20f / 180f; //偏离竖直20度
        public const int RiftWarn = 40; //预警(帧)
        public const int RiftOpen = 50; //裂开持续(帧)
        public const int RiftGap = 90; //间隔1.5秒(帧)
        public const int RiftCount = 3;
        public const int RiftCycle = RiftWarn + RiftOpen + RiftGap;
        public const float RiftHalfLength = 2400f; //单侧半长(px)
        public const float RiftHitHalfWidth = 14f; //判定半宽(px)
        public const int DmgRift = 75; //裂隙150/300/450

        //星辰利箭
        public const float ArrowTeleportDistance = 22f * Tile; //传送悬停距(px)
        public const int ArrowLines = 5; //等角预警线数
        public const float ArrowSpin = MathHelper.Pi * 75f / 180f / 60f; //顺时针75度/秒
        public const int ArrowWarn = 75; //预警(帧)
        public const int ArrowFire = 300; //连射持续(帧)
        public const int ArrowInterval = 4; //每线间隔(帧)
        public const float ArrowLineLength = 1800f; //px
        public const float ArrowSpeed = 22f; //px/帧
        public const float ArrowMaxSpeed = 34f; //px/帧
        public const int ArrowLife = 120; //帧

        //彗星史莱姆
        public const int CometCount = 10; //环身只数
        public const float CometOrbitRadius = 150f; //px
        public const int CometLeapFrames = 40; //弧线跳(帧)
        public const int CometSummonFrames = 30; //凝出(帧)
        public const int CometThrowFrames = 180; //3秒逐只扔出
        public const float CometSpeed = 14f; //px/帧
        public const float CometTurn = 0.018f; //微弱追踪转向
        public const float CometRange = 70f * Tile; //飞满爆开距离(px)
        public const int CometBurst = 16; //爆出辉星数
        public const float CometBurstSpeed = 2f; //px/帧
        public const float CometBurstAccel = 1.045f;
        public const float CometBurstMaxSpeed = 15f; //px/帧

        //转阶段:史莱姆归墟
        public const int MaelstromForm = 70; //化漩涡(帧)
        public const float CircleRadius = 75f * Tile; //法阵半径(px)
        public const int Constellations = 12; //边沿星座数
        public const float CircleSpin = 0.0012f; //公转角速(弧度/帧)
        public const int ConstellationLifeNormal = 12500; //1.25万/2.5万/3.75万
        public const int ConstellationLifeExpert = 25000;
        public const int ConstellationLifeMaster = 37500;
        public const float MaelstromRadius = 150f; //漩涡可见半径(px)
        public const float MaelstromHitRadius = 110f; //漩涡判定半径(px)
        public const float SuckSpawnRadius = 88f * Tile; //吸史莱姆出生半径(px)
        public const float SuckSpeed = 4.26f; //px/帧
        public const int SuckPatternFrames = 300; //三段各5秒轮换(帧)
        public const int SuckLineCount = 14; //直线每轮数
        public const int SuckLineInterval = 30; //帧
        public const int SuckSpiralCount = 9; //旋转每轮数
        public const int SuckSpiralInterval = 30; //帧
        public const float SuckSpiralTurn = 0.006f; //弧度/帧
        public const int SuckWaitMax = 90; //第三段等清场上限(帧)
        public const int SuckBarrageWarn = 30; //紫预警线(帧)
        public const int SuckBarrageInterval = 6; //辉星连发间隔(帧)
        public const float SuckBarrageSpeed = JumpRingFast * 2f; //px/帧
        public const int SuckFanTail = 120; //末段转扇形时长(帧)
        public const int SuckFanInterval = 60; //扇形间隔(帧)
        public const int SuckFanCount = 5; //每扇发数
        public const float SuckFanSpread = MathHelper.Pi * 30f / 180f; //30度扇面
        public const float SuckMergeRadius = 260f; //融进漩涡拉长半径(px)
        public const int CircleFade = 60; //法阵消散(帧)
        public const int SingularityReveal = 80; //变身奇点(帧)

        //凝胶冲刺
        public const float DashBoxHalf = 22.5f * Tile; //45x45格安全框半边(px)
        public const int DashNetPerSide = 3; //每侧井字裂隙数
        public const float DashNetSpacing = 3f * Tile; //裂隙间距(px)
        public const int DashNetWarn = 40; //预警(帧)
        public const float DashOrbit = 36f * Tile; //小黑洞绕转半径(px)
        public const int DashOrbitFrames = 60; //绕转(帧)
        public const int DashLockBefore = 20; //转完前20帧锁路线亮预警
        public const int DashFrames = 24; //冲刺(帧)
        public const int DashRest = 60; //间隔(帧)
        public const int DashRounds = 3;
        public const int DashCycle = DashOrbitFrames + DashFrames + DashRest;
        public const float DashSweepMin = MathHelper.Pi * 2f / 3f; //单次转角120-240度
        public const float DashSweepMax = MathHelper.Pi * 4f / 3f;
        public const float DashHoleRadius = 70f; //视界半径(px,判定乘0.85)
        public const int DashStars = 6; //起点散射辉星数
        public const float DashStarSpeed = 5f; //px/帧
        public const float DashStarAccel = 1.02f;
        public const float DashStarMaxSpeed = 12f; //px/帧
        public const int DashMorph = 30; //化黑洞与收回(帧)

        //辉星爆发
        public const int BurstDuration = 600; //静止持续10秒(帧)
        public const int BurstHalf = 300; //前后5秒分界(帧)
        public const int BurstMorph = 30; //奇点阶段化黑洞与收回过渡(帧)
        public const float BurstHoleRadius = 84f; //奇点黑洞视界半径(px,判定乘0.85)
        public const int BurstCount = 20; //每圈发数(相邻错半格)
        public const int BurstIntervalEarly = 30; //前5秒间隔(帧)
        public static int BurstIntervalLate(int form) => form >= VSlimeForm.DeathStar ? 15 : 20; //后5秒二/三阶段间隔(帧)
        public const float BurstSpeed = 6.5f; //px/帧
        public const float BurstAccel = 1.012f;
        public const float BurstMaxSpeed = 13f; //px/帧

        //坍缩与死兆星
        public const int CollapseShrink = 90; //吸积盘收缩(帧)
        public const int CollapseFlash = 150; //白点爆闪(帧)
        public const int CollapseFrames = 230; //总时长(帧)
        public const float DeathStarHitRadius = 6f * Tile; //圆形受击半径(px)
        public const float DeathStarDrawScale = 0.68f; //贴图168x114
        public static readonly float[] RingRadii = { 84f, 108f, 134f }; //三层星环半径(px)

        //终极黑洞
        public const float HoleApproach = 30f * Tile; //逼近距离(px)
        public const int HoleApproachFrames = 40; //帧
        public const int HoleGrow = 45; //成形(帧,前无伤害)
        public const float HoleRadius = 25f * Tile; //视界半径(px)
        public const float HoleHoverGap = 20f * Tile; //下沿悬顶(px,圆心高45格防吞玩家)
        public const int HoleDuration = 300; //持续5秒(帧)
        public const float HoleCreep = 0.5f; //下沿每帧下压(px)
        public const float HoleRiseSpeed = 18f; //成形抬升限速(px/帧)
        public const float HoleChaseSpeed = 20f * Tile / 60f; //成形后缓慢追击速度(20格/秒)
        public const int HoleShakeInterval = 10; //震屏间隔(帧)
        public const float HoleShake = 2f;
        public const int HoleClose = 36; //收回视界(帧)
        public const float HoleHitShrink = 0.92f; //判定半径相对视界比例
        public const float HolePull = 6.72f; //最大吸力(降20%,px/帧,按距衰减至40%)
        public const float HolePullRange = 120f * Tile; //吸力半径(px)
        public const float HoleLens = 0.12f; //屏幕透镜强度
        public const float HoleLensRadius = HoleRadius * 2.2f;
        public const float HoleFeedRadius = 120f * Tile; //吸星出生半径(px)
        public const int HoleFeedInterval = 6; //吸星间隔(帧)
        public const int HoleFeedCount = 2; //每波彩虹星弹数
        public const float HoleFeedSpread = MathHelper.Pi * 55f / 180f; //玩家侧左右55度
        public const float HoleFeedRadial = 1.8f; //初速径向(降40%,px/帧)
        public const float HoleFeedTangent = 3f; //初速切向(降40%,px/帧)
        public const float HoleFeedPull = 0.135f; //基础引力(降40%)
        public const float HoleFeedPullNear = 270f; //近场引力系数(降40%)
        public const float HoleFeedMaxSpeed = 10.2f; //吸入上限速(降40%,px/帧)
        public const int HoleFeedStop = 120; //收尾前停刷窗口(帧)

        //黑洞对撞
        public const float CollideDistance = 40f * Tile; //双黑洞对称出生距(px)
        public const int CollideSpawn = 20; //生成(帧)
        public const int CollideOrbit = 45; //绕转(帧)
        public const int CollideWarn = 20; //转完前20帧显连线预警
        public const int CollideRush = 16; //对撞冲刺(帧)
        public const int CollideRest = 30; //轮间休整(帧)
        public const int CollideRounds = 4;
        public const int CollideCycle = CollideSpawn + CollideOrbit + CollideRush + CollideRest;
        public const float CollideHoleRadius = 70f; //px
        public const int CollideBurst = 15; //撞点炸星数

        //彩虹激光2.0
        public const float Laser2Range = 60f * Tile; //逼近距离(px)
        public const float Laser2Step = 10f * Tile; //单步距离(px)
        public const int Laser2Move = 24; //逼近(帧)
        public const int Laser2Lines = 18; //每轮射线数
        public const int Laser2Warn = 45; //预警(帧)
        public const int Laser2Fire = 45; //持续(帧)
        public const int Laser2Rounds = 3;
        public const int Laser2Cycle = Laser2Move + Laser2Warn + Laser2Fire;
        public const float Laser2Length = 2700f; //单侧延伸(px)
        public const float Laser2DrawHalfWidth = 41f; //绘制半宽(px)
        public const float Laser2HitHalfWidth = 27f; //判定半宽(px)
        //安全点距每条线至少Laser2SafeGap(含二阶段额外瞄准线),最远Laser2Spread
        public const float Laser2SafeGap = 72f; //px
        public const float Laser2Spread = 560f; //px
        public const float Laser2SafeJitter = 6f * Tile; //安全点距玩家偏移(px)

        //末日恐惧
        public const float DreadHeight = 30f * Tile; //悬顶高度(px)
        public const int DreadDuration = 480; //持续8秒(帧)
        public const float DreadDamageReduction = 0.5f; //期间减伤
        public const float DreadOrbInterval = 7.5f; //暗离子球间隔(数目降20%,帧)
        public const float DreadOrbHeight = 820f; //屏外生成高度(px)
        public const float DreadOrbSpread = 70f * Tile; //左右散布(px)
        public const float DreadOrbSpeed = 4f; //初速向下(px/帧)
        public const float DreadBeamScatter = 25f * Tile; //黑日激光左右各25格随机区(px)
        public const int DreadBeamWarn = 45; //预警45帧
        public const int DreadBeamFire = 24; //持续(帧)
        public const int DreadBeamIntervalStart = 40; //初始间隔40帧
        public const int DreadBeamIntervalEnd = 24; //4秒后最密24帧
        public const int DreadBeamRamp = 240; //4秒加密过渡(帧)
        public const float DreadBeamTiltMinDeg = 10f; //相对竖直最小倾角(度)
        public const float DreadBeamTiltMaxDeg = 20f; //相对竖直最大倾角(度)
        public const float BlackSunLength = 2400f; //单侧延伸(px)
        public const float BlackSunHalfWidth = 9f; //绘制半宽(px)
        public const float BlackSunHitHalfWidth = 8f; //判定半宽(px)

        //最终闪光
        public const float FlashApproach = 20f * Tile; //逼近距离(px)
        public const int FlashApproachFrames = 50; //帧
        public const int FlashRays = 6; //等角黑洞射线数
        public const int FlashWarn = 90; //预警(帧)
        public const int FlashFire = 480; //持续(帧)
        public const int FlashFadeOut = 30; //熄灭(帧)
        public const float FlashWarnSpin = MathHelper.Pi * 15f / 180f / 60f; //预警15度/秒
        public const float FlashSpinStart = MathHelper.Pi * 50f / 180f / 60f; //初速50度/秒
        public const float FlashSpinEnd = MathHelper.Pi * 80f / 180f / 60f; //终速80度/秒
        public const int FlashSpinRamp = 180; //加速过渡(帧)
        public const float FlashLength = 3200f; //单侧长(px)
        public const float FlashHalfWidth = 26f; //绘制半宽(px)
        public const float FlashHitHalfWidth = 20f; //判定半宽(px)
        public const float FlashDamageReduction = 0.5f; //期间减伤
        public const int FlashStarInterval = 18; //天降辉星间隔(帧)
        public const float FlashStarSpeed = 2.5f; //天降辉星初速(px/帧)
        public const float FlashStarAccel = 0.14f; //天降辉星加速度(px/帧^2)
        public const float FlashStarMaxSpeed = 10.5f; //天降辉星上限速(px/帧)

        //尾杀
        public const float FinaleDespawnDistance = 100f * Tile; //尾杀超距立即脱战(px)
        public const int FinaleStill = 60; //黑幕压满(帧)
        public const int FinaleSuck = 840; //吸星系段(帧)
        public const int FinaleGalaxyInterval = 10; //星系间隔(帧)
        public const int FinaleGalaxyCount = 62; //星系总数
        public const int FinaleGalaxyFlight = 240; //飞入时长(帧)
        public const float FinaleGalaxyFromMin = 70f * Tile; //生成距离下限(px)
        public const float FinaleGalaxyFromMax = 82f * Tile; //生成距离上限(px)
        public const float FinaleGalaxySwirl = MathHelper.Pi * 0.7f; //盘旋转角(弧度)
        public const float GalaxySizeMin = 144f; //星系直径下限(px)
        public const float GalaxySizeMax = 360f; //星系直径上限(px)
        public const int FinaleClearTimeout = 240; //星系清场等待上限(帧)
        public const int FinaleBurst = 25; //收尾爆星数
        public const float FinaleBurstSpeed = 5f; //px/帧
        public const float FinaleBurstAccel = 1.025f;
        public const float FinaleBurstMaxSpeed = 15f; //px/帧
        public const int FinaleBurstHold = 45; //爆星后起白光延时(帧)
        public const int FinaleRayRise = 50; //放射芒展开(帧)
        public const int FinaleWhiteRise = 50; //白光吞满全屏(帧,对齐月总节奏)
        public const int FinaleWhiteHold = 25; //白光停满清场与切回原世界(帧)
        public const int FinaleFadeWait = 0; //松开白光即结算爆出宝藏袋(帧)

        /// <summary>区间内进度,钳制到0..1</summary>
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

        /// <summary>将点限入限制圈内(距圈边至少margin px)</summary>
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
