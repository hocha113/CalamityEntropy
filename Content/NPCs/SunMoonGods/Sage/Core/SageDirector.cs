using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core
{
    /// <summary>星月贤者数值配置(存普通档基值,一二阶段复用 ProphetDirector 并在此覆写差量)</summary>
    public static class SageDirector
    {
        //基础数值

        public const int BaseLife = 360000; //360000/720000/1080000
        public const int BaseDamage = 152; //152/304/456(仅冲刺开启)
        public const int BaseDefense = 72;
        public const float DamageReduction = 0.18f;
        public const float DamageReductionSpike = 0.30f; //虚空触手期间减伤
        public const float DamageReductionLaser = 0.70f; //符文激光期间减伤
        public const float Phase2LifeRatio = 0.6f; //60%转二阶段
        public const float Phase3LifeRatio = 0.2f; //20%转三阶段
        public const float MaxFindDistance = 9600f; //px
        public const int NoTargetDespawnFrames = 150; //帧
        public const double MidnightTime = 16200.0; //午夜0:00刻数

        //伤害(普通档基值,命中×2×难度1/2/3)

        public const int DmgProj = 57; //接触75%(57×2=114)
        public const int DmgLaser = 76; //接触100%(76×2=152)
        public const int DmgSuperRay = 114; //接触150%(114×2=228)
        public const int ShadowContactDamage = 122; //本体接触80%
        public const int SoulDisorderFrames = 6 * 60; //帧,灵魂紊乱时长(不随难度变)

        //节奏

        public const float SwitchSpeedup = 1.5f; //收尾空档缩短倍率
        public const int AttackTimeoutFrames = 60 * 14; //帧
        public const int DashGatherFrames = 12; //帧,起冲前星光收拢起手提示
        public const float TurnRate = 0.12f; //每帧转向插值比

        //过场

        public const int EntranceDuration = 150; //帧
        public const int EntranceBurstFrame = 110; //帧,爆闪展翼
        public const float EntranceSpawnHeight = 320f; //px
        public const int ShiftDuration = 100; //帧
        public const int ShiftBurstFrame = 50; //帧,切阶段
        public const int DeathDuration = 170; //帧
        public const int DeathNovaFrame = 120; //帧,十字星爆
        public const int DeathKillTolerance = 10; //帧,击杀同步容差

        //A 四排符文弹

        public const int VolleyStreamShots = 4; //每方向连珠发数
        public const int VolleyStreamGap = 5; //帧

        //B 虚空触手

        public const int SpikeCountP1 = 11; //一阶段每圈根数
        public const int SpikeCountP2 = 13; //二阶段每圈根数
        public const int SpikeActiveAboveP1 = 137; //帧,放环下限(4次)
        public const int SpikeActiveAboveP2 = 107; //帧,放环下限(6次)

        //C 三连冲刺

        public const float DashSpeedMult = 1.2f; //推力倍率
        public const float DashMaxSpeedNormal = 42f;
        public const float DashMaxSpeedHeavy = 56f;
        public const float DashMaxSpeedPhase2Mult = 1.15f;
        public const float DashMaxOvershootNormal = 1150f; //px,越过玩家刹车距
        public const float DashMaxOvershootHeavy = 1550f; //px
        public const float DashOvershootBrake = 0.82f;

        //D 预判符文弹

        public const int OrbRingsP1 = 3; //圈
        public const int OrbRingsP2 = 4; //圈
        public const int OrbRingBeatD = 100; //帧,第四圈倒计时
        public const float OrbRuneThrust = 2.6f * 0.8f; //每帧推力(终速约35)
        public const float OrbRuneDrag = 0.94f;
        public const float OrbRuneCruise = OrbRuneThrust / (1f - OrbRuneDrag);
        public const float OrbRuneLeadMax = 40f; //帧,提前量上限

        //E 闪现符文弹

        public const int BlinkFrames = 75; //帧
        public const int BlinkCountP1 = 16; //次
        public const int BlinkCountP2 = 20; //次
        public const float BlinkRadiusMin = 25f * 16f; //25格
        public const float BlinkRadiusMax = 40f * 16f; //40格
        public const float BlinkTorrentSpeed = 0.4f;
        public const float BlinkTorrentMaxSpeed = 12f;
        public const int BlinkTail = 30; //帧

        //F 符文晶簇

        public const int CrystalLife = (100 + 64) * 2; //帧

        //G 异形符文冲锋

        public const int AltRuneCount = 8; //个(45°等距)

        //三阶段 A · 尖刺回旋

        public const float OrbitRadius = 35f * 16f; //35格
        public const float OrbitSpeed = MathHelper.Pi * 100f / 180f / 60f; //rad/帧(100°/秒)
        public const int OrbitFrames = 324; //帧(540°)
        public const int OrbitTail = 30; //帧
        public const int OrbitSpikeInterval = 5; //帧
        public const int SoulSpikeDelay = 18; //帧,蓄势无伤
        public const float SoulSpikeSpeed = 48f;
        public const int SoulSpikeLife = 90; //帧
        public const float OrbitPushBack = 0.35f; //越界外向速度抵消比
        public const float OrbitInwardKick = 0.6f; //越界内推

        //三阶段 C · 影状态

        public const int ShadowVanishFrames = 20; //帧,本体隐去
        public const int DarkRise = 30; //帧,黑幕罩下
        public const int DarkFall = 30; //帧,黑幕褪去
        public const int ShadowFirst = 120; //帧,首只白影
        public const int ShadowInterval = 150; //帧(2.5秒)
        public const int ShadowCount = 5; //只
        public const int ShadowVulnerable = 2; //第3只(下标2)可受击共享血量
        public const float ShadowSpawnDistance = 36f * 16f; //36格
        public const int ShadowDirections = 8; //8方向
        public const int ShadowFormFrames = 30; //帧,浮现无伤
        public const float ShadowSpeed = 45f * 16f / 60f; //45格/秒
        public const float ShadowTurn = 0.06f;
        public const int ShadowFadeFrames = 30; //帧
        public static int ShadowDismiss => ShadowFirst + (ShadowCount - 1) * ShadowInterval + 120; //帧,散场
        public static int ShadowEnd => ShadowDismiss + ShadowFadeFrames + 10; //帧
        public const float DarkClearRadius = 64f; //px,视野全亮内半径
        public const float DarkEdgeRadius = 104f; //px,视野全黑外半径

        //三阶段 D · 超级灵魂射线

        public const float RaySideDistance = 40f * 16f; //40格
        public const int RayTrackFrames = 90; //帧,纵向跟随
        public const int RayHoldFrames = 30; //帧,悬停预警
        public const int RayFireFrames = 150; //帧,发射
        public const int RayEndFrames = 15; //帧
        public const float RayTrackLead = 8f; //帧,纵向预判
        public const float RayTrackLerp = 0.15f;
        public const float RayTrackMaxSpeed = 24f;
        public const float RaySideLerp = 0.05f;
        public const float RayRecoil = 4f * 16f / 60f; //4格/秒后坐
        public const float RayLength = 3200f; //px
        public const float RayWidth = 260f; //px,可见宽
        public const float RayHitWidth = 170f; //px,判定宽
        public const int RayGrowFrames = 10; //帧,长满

        //表现

        public const float MuzzleDistance = 62f; //px,嘴部偏移
        public static float CrestIdle(int phase) => phase >= 2 ? 0.5f : 0.26f; //月轮常态亮度
        public static float CrestArc(int phase) => phase >= 2 ? MathHelper.TwoPi : MathHelper.Pi * 0.8f; //rad,一阶段新月/二阶段整环
        public const float SkyFadePerTick = 0.02f;
        public const float TeleportBurst = 1.2f; //瞬移星爆缩放

        /// <summary>区间进度(0..1)</summary>
        public static float Progress(int timer, int from, int length)
            => length <= 0 ? 1f : MathHelper.Clamp((timer - from) / (float)length, 0f, 1f);
    }
}
