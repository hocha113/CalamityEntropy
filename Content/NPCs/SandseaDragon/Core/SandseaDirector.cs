using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.Core
{
    /// <summary>沙海冥龙数值配置(伤害存普通档基值,1 格=16px,1 秒=60 帧)</summary>
    public static class SandseaDirector
    {
        //基础数值

        public const int BaseLife = 46000;  //46000/92000/138000
        public const int BaseDamage = 75;  //接触伤害 75/150/225
        public const int DefenseHead = 40;
        public const int DefenseBody = 35;
        public const int DefenseTail = 20;
        public const float DamageReduction = 0.2f;
        public const float CurseSpinDamageReduction = 0.3f;  //幽魂诅咒盘旋减伤
        public const float Phase2LifeRatio = 0.6f;
        public const float Phase3LifeRatio = 0.25f;  //二阶段血量锁在此线以上
        public const int LeaveArenaFrames = 60;  //全部玩家离开竞技场 1 秒脱战
        public const int DespawnFrames = 150;
        public const int DespawnReturnWindow = 90;  //下潜回归窗口(帧)

        //伤害档(弹幕基值,原版命中×2×难度)

        public const int DmgFang = 32;  //毒牙 64/128/192
        public const int DmgShark = 32;  //沙鲨 64/128/192
        public const int DmgTwister = 35;  //禁戒旋风 70/140/210
        public const int DmgSandBlast = 30;  //沙弹 60/120/180
        public const int DmgLightning = 36;  //闪电 72/144/216
        public const int DmgBigLightning = 50;  //金色大闪电 100/200/300
        public const int DmgCurseBlast = 36;  //幽魂爆炸 72/144/216
        public const int DmgCurseCore = 50;  //带电能量球 100/200/300
        public const int DmgStormOrb = 40;  //蓝色大电球 80/160/240
        public const int DmgTornado = 35;  //三阶段龙卷风 70/140/210
        public const int DmgWall = 60;  //边界旋风 120/240/360

        //减益时长(帧)
        public const int FangVenomFrames = 120;
        public const int SharkCursedFrames = 120;
        public const int SharkIchorFrames = 480;
        public const int SharkSlowFrames = 240;
        public const int OrbElectrifiedFrames = 120;
        public const int LightningElectrifiedFrames = 90;  //1.5 秒

        //身体与关节(贴图像素坐标,头朝左)

        public static readonly Vector2[] JointFront =
        {
            new(104f, 104f), new(34f, 76f), new(30f, 78f), new(30f, 56f), new(34f, 62f),
        };
        public static readonly Vector2[] JointBack =
        {
            new(168f, 100f), new(138f, 80f), new(126f, 82f), new(132f, 62f), new(200f, 60f),
        };
        public const int SegmentCount = 5;
        public const float TrailSpacing = 10f;  //轨迹点间距(px)
        public const int TrailCapacity = 96;
        public const float WaveLength = 420f;  //摆尾波长(px)
        public const float WaveAmpTail = 34f;  //尾尖摆幅(px)
        public const float WaveSpeedBase = 0.09f;
        public const float WaveSpeedPerVelocity = 0.011f;
        public const float CurlTailOffset = 150f;
        public const float FlipDeadZone = 0.3f;
        public const float JawMaxOpen = 0.36f;  //下颌最大张角(弧度)
        public static readonly Vector2 JawHinge = new(112f, 132f);  //下颌转轴像素坐标
        public const float HeadTiltMax = 0.55f;  //仰垂头最大绘制角(弧度)

        //运动

        public const float Gravity = 0.42f;
        public const float MaxFallSpeed = 28f;
        public const float TurnRadius = 150f;  //空中最小转弯半径(px)
        public const float BuriedTurnRadius = 80f;  //沙下转弯半径(px)
        public const float TightTurnRadius = 45f;
        public const float TightLookahead = 70f;
        public const float MinSwimDepth = 64f;  //沙下浅游压平深度(px)
        public const float SwimDepthBlend = 40f;
        public const float SwimMinSpeedRatio = 0.35f;
        public const float SwimMinRadius = 40f;
        public const float CarryMax = 10f;
        public const float RiseDeepDepth = 420f;  //破沙预潜深度(px)
        public const float RiseStartDepth = 150f;
        public const int RiseLeadFrames = 34;
        public const float SwimSpeed = 14f;
        public const float CruiseDepth = 230f;  //巡航深度(px)
        public const float ShallowDepth = 96f;  //浅游深度(px)
        public const int SurfaceProbeTiles = 140;  //沙面上下探测格数
        //入沙保速下限,防身体露在沙外顿住
        public const float PlungeKeepRatio = 0.85f;
        public const float PlungeMinSpeed = 9f;
        public const int BreachCooldown = 10;  //破沙喷溅冷却(帧)

        //连接段

        public static int ConnectorFrames(int phase) => phase >= 2 ? 44 : 54;
        public const int AttackTimeoutFrames = 60 * 20;
        public const float HubFlySpeed = 17f;
        public const float HubFlyArrive = 180f;
        public static readonly Vector2 AirAnchorOffset = new(460f, -300f);  //X 乘侧向

        //竞技场

        public const float ArenaHalfWidth = 125 * 16f;  //边界旋风半宽(125 格)
        public const float ArenaWallHeight = 1600f;  //沙面上 100 格
        public const float ArenaWallBelow = 400f;  //沙面下 25 格
        public const float ArenaWallHalfWidth = 52f;
        public const int ArenaWallFormFrames = 90;  //成形帧数(成形前无判定)

        //战吼

        public const int RoarRings = 3;
        public const int RoarRingGap = 8;  //帧
        public const int RoarRingLife = 44;  //帧
        public const float RoarRingMaxRadius = 1700f;  //px
        public const float RoarRingWidthStart = 70f;
        public const float RoarRingWidthEnd = 130f;
        public const float RoarRingStrength = 0.7f;
        public const float RoarShake = 14f;
        public const float RoarDustReach = 900f;

        //登场

        public const int EntranceLeapAt = 70;  //破沙帧
        public const float EntranceBreachDist = 560f;
        public const float EntranceApex = 640f;  //弧顶高出沙面 40 格
        public const float EntranceMaxHorizontalSpeed = 14f;
        public const int HangLead = 4;  //滞空提前帧
        public const int HangFrames = 34;  //滞空帧数
        public const float HangGravity = 0.05f;
        public const float HangMaxVerticalSpeed = 1.2f;
        public const float HangDrag = 0.97f;
        public const int EntranceTimeout = 420;

        //转阶段与死亡

        public const int ShiftDuration = 120;  //转二阶段总帧
        public const int ShiftBurstFrame = 60;  //战吼切阶段帧
        public const float ShiftDisplayHeight = 280f;
        public const int FinaleDuration = 100;  //转三阶段总帧
        public const int FinaleRoarAt = 40;  //战吼放龙卷风帧
        public static readonly Vector2 FinaleDisplayOffset = new(380f, -300f);
        public const int DeathDuration = 70;  //死亡过场总帧
        public const int DeathSegmentInterval = 10;  //逐节爆散间隔(帧)
        public const int DeathHeadDropFrame = 60;
        public const int DeathKillTolerance = 10;  //客户端击杀容差(帧)

        //一阶段 1:沙海大跳

        public const float LeapLaunchDist = 960f;  //起跳前移距离(60 格)
        public const float LeapRushDepth = 300f;
        public const float LeapAheadMinSpeed = 1.5f;
        public const float LeapRushSpeed = 22f;
        public const float LeapRushReach = 160f;
        public const int LeapRushMax = 100;
        public const int LeapWindup = 24;  //前摇(帧,以沙面喷涌为预告)
        public const float LeapWindupSpeed = 7f;
        public const float LeapGravity = 0.46f;
        public const float LeapApexAbovePlayer = 300f;
        public const float LeapApexMin = 440f;  //27 格
        public const float LeapApexMax = 900f;  //56 格
        public const float LeapVxMin = 10f;  //下限保证弧顶曲率大于最小转弯半径
        public const float LeapVxMax = 22f;
        public const float LeapLeadFrames = 40f;  //第一跳提前量(帧)
        public const float LeapLeadMax = 260f;  //px
        public const int LeapAbortFrames = 50;
        public const int Leap2TurnFrames = 70;  //第二跳起跳跑位上限(帧)
        public const int Leap2Windup = 20;
        public const float Leap2TurnSpeed = 22f;
        public const int LeapExitFrames = 36;
        //入沙散射毒牙(120 度扇面,中线抬升至少 60 度)
        public const int FangCount = 6;
        public const float FangSpread = MathHelper.Pi * 2f / 3f;
        public const float FangAimMinLift = MathHelper.Pi / 3f;
        public const float FangSpawnLift = 12f;
        public const float FangStartSpeed = 6.5f;
        public const float FangAccel = 1.06f;
        public const float FangMaxSpeed = 15f;
        public const int FangLife = 200;

        //一阶段 2:禁戒旋风合击

        public const float PerchOffset = 200f;
        public const float PerchDeepDepth = 430f;
        public const float PerchHeadRise = 70f;
        public const float PerchSpeed = 12f;
        public const int PerchApproachMax = 110;
        public const int PerchRiseGrace = 40;
        public const int PerchOmenFrom = 30;
        public const float PerchBob = 0.7f;
        public const float PerchBobRate = 0.09f;
        public const int PincerLinger = 30;
        public const int TwisterReleases = 5;  //每 60 帧一对,共 5 次
        public const int TwisterInterval = 60;
        public const int TwisterFirstDelay = 16;
        public const float TwisterHeight = 400f;  //25 格
        public const float TwisterStartOffset = 480f;  //玩家两侧 30 格
        public const int TwisterGrow = 20;
        public const int TwisterHold = 16;
        public const float TwisterCloseSpeed = 32f / 3f * 0.8f;  //合拢速度(px/帧)
        public static int TwisterCloseFrames => (int)MathF.Ceiling(TwisterStartOffset / TwisterCloseSpeed);
        public const int TwisterFade = 10;
        public static int TwisterLife => TwisterGrow + TwisterHold + TwisterCloseFrames + TwisterFade;
        public const float TwisterHalfWidth = 30f;
        public const float TwisterDiameterBottom = 56f;
        public const float TwisterDiameterTop = 150f;
        public const int TwisterRingBlasts = 10;  //FTW 相撞散射沙弹数
        public const float TwisterRingSpeed = 10.2f;
        public const float TwisterRingHeight = 60f;
        public const float SandBlastScale = 2f;
        public const float SandBlastRadius = 18f;
        public const int SandBlastLife = 150;
        public const int PincerSinkFrames = 40;

        //一阶段 3:沙鲨墙

        public const float WallOrbitRadius = 560f;  //盘旋半径(35 格)
        public const float WallOrbitSpeed = 17f;
        public const int WallJoinMax = 100;
        public const float WallJoinTolerance = 70f;
        public const float WallCenterLerp = 0.15f;
        public const float WallCenterMaxStep = 14f;
        public const int WallWaves = 2;  //两波,每波两排
        public const int WallFirstDelay = 40;
        public const int WallWaveInterval = 120;  //波间隔(2 秒)
        public const int WallRowDelay = 48;  //排间隔(0.8 秒)
        public const float WallSpeed = 8f;
        public const float WallSpawnDist = 1150f;
        public const float WallTravel = 2300f;
        public const float WallLength = 1760f;  //110 格
        public const float WallSpacing = 138f;  //相邻间距(px,+50%)
        public static int WallCount => (int)(WallLength / WallSpacing) + 1;
        public const float WallGapHalf = 62f;  //缺口半宽(px)
        public const float WallSafeReachX = 260f;
        public const float WallSafeUp = 150f;
        public const float WallSafeDown = 50f;
        public const int WallSafeTries = 10;
        public const float WallSharkScale = 0.85f;
        public const float SharkBandHalfLength = 40f;
        public const float SharkBandHalfWidth = 17f;
        public const int WallExitFrames = 40;
        public static int WallRowsDoneAt => WallFirstDelay + (WallWaves - 1) * WallWaveInterval + WallRowDelay + (int)(WallSpawnDist / WallSpeed) + 30;

        //一、二阶段 4:雷暴

        public const float ZoneWidth = 96f;  //预警区宽(6 格)
        public const float ZoneGap = 9 * 16f;  //区间距(9 格)
        public const float ZonePeriod = ZoneWidth + ZoneGap;
        public const float ZoneSpreadRange = 1600f;  //100 格
        public const float ZoneHeight = 1400f;  //闪电柱绘制高度(px)
        public const float ZoneReachUp = ArenaWallHeight;  //落雷纵向判定范围(穿墙)
        public const float ZoneReachDown = ArenaWallBelow;
        public const int ZoneWarn = 60;  //预警(帧)
        public const int ZoneHitFrames = 8;  //判定(帧)
        public const int ZoneAfterglow = 40;  //余光(帧)
        public const int StormWaveInterval = 60;
        public const int StormSpreadWaves = 3;
        public const int StormDenseWaves = 2;
        public const int DenseCount = 3;  //密集排列区数
        public const float DenseLength = 480f;  //30 格
        public const float DenseNearMargin = 56f;
        public const float DenseStillSpeed = 1.5f;
        public const int FinalStrikes = 8;  //末段连续定点劈雷
        public const int FinalInterval = 15;
        public static int FinalStart => StormWaveInterval * (StormSpreadWaves + StormDenseWaves);
        public static int SmallStormEnd => FinalStart + (FinalStrikes - 1) * FinalInterval + ZoneWarn + ZoneAfterglow;
        //二阶段追踪大闪电(10 格宽,追踪 90 帧,停 10 帧劈下,共 2 次)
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
        public const float StormSwimDepth = 330f;
        public static readonly Vector2 StormHoverOffset = new(200f, -520f);
        public const float StormCoilRadius = 170f;
        public const float StormCoilSpeed = 11f;
        public const int StormSettleMax = 80;
        public const int StormExitFrames = 24;

        //二阶段 1:三连冲

        public static readonly Vector2 DashRiseOffset = new(420f, -380f);
        public const float DashRiseSpeed = 20f;
        public const int DashRiseMax = 56;
        public const int DashRoarHold = 28;
        public const int DashCount = 3;
        public const int DashWindup = 33;  //前摇(帧),第 DashLockAt 帧锁向
        public const int DashLockAt = 18;
        public const float DashWindupSpeed = 4f;
        public const float DashSpeed = 32f;  //px/帧(冲 31 帧约 60 格)
        public const int DashFly = 31;
        public const int DashRamp = 3;
        public const int DashBrake = 15;
        public const float DashBrakeSpeed = 16f;
        public const int DashTurnMin = 12;
        public const int DashTurnMax = 66;
        public const float DashTurnAlign = 0.5f;  //弧度
        public const int DashExitFrames = 24;
        public const int NeedleCount = 8;  //末冲沿途毒牙数
        public const float NeedleStartSpeed = 1.6f;
        public const float NeedleAccel = 1.05f;
        public const float NeedleMaxSpeed = 15f;
        public const int NeedleChargeFrames = 20;
        public const int NeedleLife = 260;
        public const float NeedleLeadFrames = 26f;

        //二阶段 2:沙漠幽魂诅咒

        public static readonly Vector2 CurseCenterOffset = new(300f, -340f);
        public const float CurseCircleRadius = 190f;
        public const float CurseCircleSpeed = 13f;
        public const int CurseJoinMax = 80;
        public const float CurseJoinTolerance = 50f;
        public const int CoreGrow = 40;  //能量球凝聚(帧)
        public const int CoreFireFrames = 240;
        public const int CoreFireInterval = 13;
        public const int CoreSwell = 36;  //胀爆前摇(帧)
        public static int CoreExplodeAge => CoreGrow + CoreFireFrames + CoreSwell;
        public const int CoreBlastFrames = 10;
        public const int CoreFade = 24;
        public const float CoreRadius = 64f;
        public const float CoreSwellScale = 1.7f;
        public const float CoreBlastRadius = 210f;
        public const float CurseSpeed = 15f;
        public const float CurseLeadFrames = 20f;
        public const float CurseNearRadius = 150f;
        public const float CurseBlastRadius = 96f;  //6 格
        public const int CurseBlastHitStart = 4;
        public const int CurseBlastHitEnd = 12;
        public const int CurseBlastLife = 40;
        public const int BurstCurses = 10;
        public const float BurstCurseSpeed = 9f;
        public const int BurstCurseLife = 170;
        public const int StunFrames = 150;  //眩晕 2.5 秒
        public const float StunKnock = 14f;
        public const float StunDrag = 0.93f;
        public const float StunSink = 0.06f;
        public const float StunMaxSink = 2.2f;
        public const float StunDroop = -0.38f;
        public const int StunStars = 4;
        public const int CurseRecoverFrames = 24;

        //二阶段 3:蓝色大电球

        public static readonly Vector2 OrbHoldOffset = new(520f, -200f);
        public const int OrbApproachMax = 90;
        public const int OrbCharge = 90;  //蓄力 1.5 秒
        public const float OrbRadius = 112f;  //7 格
        public const int OrbChase = 540;  //追逐 9 秒
        public const int OrbShrink = 30;
        public const float OrbSpeedStart = 2f;
        public const float OrbSpeed = 20 * 16f / 60f;  //20 格/秒
        public const int OrbAccelFrames = 40;
        public const float OrbTurnRate = 0.03f;  //弧度/帧
        public const int OrbSyncInterval = 40;  //服务端追逐同步间隔(帧)
        public const int OrbRecoil = 30;
        public const float OrbRecoilSpeed = 9f;
        public const float OrbRecoilDrag = 0.86f;
        public const int OrbHarmlessFrames = 30;  //蓄力前段无判定(帧)
        public static int OrbLife => OrbCharge + OrbChase + OrbShrink;

        //三阶段:龙卷风

        public const float TornadoOffset = 640f;  //40 格
        public const float TornadoWallMargin = 300f;
        public const float MaelstromHeight = 1280f;  //80 格
        public const float MaelstromTopHalfWidth = 320f;
        public const float MaelstromBottomHalfWidth = 56f;
        public const int MaelstromFormFrames = 150;
        public const int MaelstromFadeFrames = 40;
        public static int TornadoSpitInterval => Main.getGoodWorld ? 30 : 40;
        public const float TornadoSharkSpeed = 11f;
        public const float TornadoLeadFrames = 30f;
        public const int TornadoSharkLife = 220;
        public const float TornadoCactusChance = 0.2f;  //FTW 替换为仙人球概率
        public const float CactusSpeed = 9f;
        public const int WeatherCheckFrames = 300;  //沙尘暴续期检查间隔(帧)

        //表现

        public static readonly Vector2 EyeInSprite = new(54f, 94f);  //头部贴图眼位(px)
        public const float GlowPhase2 = 0.75f;
        public const float GlowPhase3 = 1f;
        public const int OutlineTaps = 12;
        public const float OutlineRadius = 5f;
        public const int OutlineInnerTaps = 8;
        public const float OutlineInnerRadius = 2.5f;

        /// <summary>区间进度 0..1</summary>
        public static float Progress(int timer, int from, int length)
            => length <= 0 ? 1f : MathHelper.Clamp((timer - from) / (float)length, 0f, 1f);

        /// <summary>普通档基值转弹幕 damage,FTW 补齐难度倍率差</summary>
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
