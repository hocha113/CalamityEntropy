using CalamityEntropy.Core.CalamityRef;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Acropolis.Core
{
    /// <summary>卫城机器数值配置</summary>
    internal static class AcropolisDirector
    {
        //难度系数(先加后乘,随已损血量从 1 升至 2)
        public static float Enrange(NPC npc) {
            float enrange = 1 + (1 - (float)npc.life / npc.lifeMax);
            if (Main.expertMode) {
                enrange += 0.07f;
            }
            if (Main.masterMode) {
                enrange += 0.07f;
            }
            if (CECal.IsRevengeance) {
                enrange += 0.1f;
            }
            if (CECal.IsDeathMode) {
                enrange += 0.1f;
            }
            if (CalamityEntropy.EntropyMode) {
                enrange += 0.4f;
                enrange *= 1.15f;
            }
            if (Main.getGoodWorld) {
                enrange *= 1.3f;
            }
            if (Main.zenithWorld) {
                enrange *= 0.88f;
            }
            return enrange;
        }

        //全局与形态
        public const float BossPromoteLifeRatio = 1.01f;  //>1 即出场直接为 Boss
        public const float DisengageDistance = 6000f;
        public const int DespawnFrames = 295;
        public const float DriftAccelX = 0.25f;
        public const float DriftUp = -0.4f;
        public const float DriftDown = 0.7f;
        public const int StateTimeoutFrames = 1200;

        //身体物理
        public const float JumpGravity = 0.4f;
        public const float GroundDrag = 0.97f;
        public const float DummyGravity = 0.4f;
        public const float DummyGroundDragX = 0.96f;
        public const float DummyTiltFactor = 0.04f;
        public const float DummyTiltRate = 0.16f;
        public const float GroundProbeHeightScale = 1.4f;

        //朝向
        public const float AirRotationFactor = 0.04f;
        public const float MaxTerrainTiltDegrees = 60f;
        public const float TerrainRotateRate = 0.12f;
        public const float SingleSideSpinRate = 0.16f;
        public const float FacingSnapRate = 0.3f;
        public const float FacingFallbackRate = 0.12f;
        public const int LegsOnTileForGround = 3;

        //跨招冷却
        public const float TeslaCDInit = 120f;
        public const int BarrageRollDenominator = 6;  //1/6 炮击
        public const int JumpRollDenominator = 6;     //1/6 跳射
        public const float TeslaCDAfterSpecial = 360f;
        public const float TeslaCDAfterShot = 160f;

        //单发电球
        public const float SingleShotSpread = 0.1f;
        public const float SingleShotSpeed = 6f;
        public const float SingleShotRecoil = 0.2f;

        //常态瞄准
        public const float IdleAimRise = -14f;
        public const float IdleAimDropDistance = 500f;
        public const float IdleAimDropFactor = 0.02f;

        //炮击
        public const int BarrageFrames = 200;
        public const int BarrageFireStartFrame = 60;
        public const float BarrageInterval = 12f;
        public const float BarrageAimRise = -800f;
        public const float BarrageSpread = 0.6f;
        public const float BarrageSpeed = 5f;
        public const float BarrageRecoil = 0.06f;
        public const float BarrageProjAi0 = -1f;

        //跳射
        public const float JumpLaunchSpeedX = 12f;
        public const float JumpLaunchSpeedY = -24f;
        public const int JumpShootJumpCD = 200;
        public const int JumpShootFrames = 200;
        public const float JumpShootTeslaUpInit = 30f;
        public const float JumpShootInterval = 23f;
        public const float JumpShootAimDrop = 220f;
        public const float JumpShootSpread = 0.03f;
        public const float JumpShootSpeed = 3f;
        public const float JumpShootProjAi0 = 1f;
        public const int JumpShootAimTimes = 2;  //每帧双倍转向

        //追高跳
        public const float LeapHeightGate = 200f;
        public const int LeapReadyJumpCD = -260;
        public const float LeapSpeedXFactor = 0.01f;
        public const float LeapSpeedYFactor = 0.08f;
        public const float LeapSpeedYMax = -30f;
        public const int LeapJumpCD = 160;

        //落地判定
        public const int JumpEndCounterGate = 150;
        public const int JumpEndJumpCD = 20;
        public const float JumpEndFallSpeed = 8f;

        //地面悬停与行走
        public const float HoverYOffset = -90f;
        public const float HoverFallClamp = 2f;
        public const float HoverFallDamp = 0.84f;
        public const float HoverFarDistance = 150f;
        public const float HoverDeadZone = 14f;
        public const float HoverDeadZoneDamp = 0.8f;
        public const float HoverThrustNear = 0.2f;
        public const float HoverThrustFar = 1f;
        public const float HoverGate = 20f;
        public const float HoverDownAccel = 0.4f;
        public const float HoverUpAccel = -0.6f;
        public const float HoverPushDownAccel = 2f;
        public const float LegLowThreshold = 110f;
        public const float LegVeryLowThreshold = 130f;
        public const float FreeFallAccel = 0.42f;
        public const float FreeFallMaxSpeed = 12f;
        public const float WalkKeepDistance = 100f;
        public const float WalkAccel = 0.1f;

        //鱼叉与拽拉
        public const float HarpoonCDInit = 120f;
        public const float HarpoonCDAfterLaunch = 160f;
        public const float HarpoonChargeRate = 0.01f;
        public const float HarpoonAimChargeCap = 0.8f;
        public const float HarpoonLaunchSpeed = 36f;
        public const int HarpoonBackFrames = 40;
        public const float HarpoonRecoil = 0.3f;
        public const float HarpoonMuzzleReach = 150f;
        public const float HarpoonMuzzleSide = 10f;
        public const float PullSpeed = 40f;
        public const int PullTimerRefill = 2;
        public const int PullJumpCD = 100;
        public const float PullReleaseDistance = 400f;
        public const int PullCooldownFrames = 12 * 60;
        public const float StickOwnerToTargetMin = 500f;
        public const float StickOwnerToHarpoonMin = 600f;
        public const float StickHarpoonToTargetMax = 400f;
        public const float StickPenetration = 40f;
        public const float HarpoonReturnAccel = 8f;
        public const float HarpoonReturnDrag = 0.9f;
        public const float HarpoonReturnCatchPad = 6f;
        public const float HarpoonChainTail = 72f;

        //骨架肢体(0 内左,1 外左,2 内右,3 外右)
        public static readonly Vector2[] LegMounts =
        {
            new Vector2(-100f, 120f),
            new Vector2(-140f, 120f),
            new Vector2(100f, 120f),
            new Vector2(140f, 120f),
        };

        public static readonly int[] LegCharredOrder = { 0, 2, 1, 3 };
        public const float FootTiltDegrees = 24f;
        public const float CannonMountX = -80f;
        public const float CannonMountY = -32f;
        public const float HarpoonMountX = 60f;
        public const float HarpoonMountY = -18f;
        public const float HandDummyLerp = 0.3f;
        public const float LegAirExtendFraction = 0.9f;
        public const float LegAirSplayInnerDegrees = 10f;  //外偏角度避免腾空双骨解左右抖动
        public const float LegAirSplayOuterDegrees = 18f;
        public const float LegProbePopUp = 64f;
        public const float LegDummySpreadX = 0.36f;
        public const float LegDummySpreadY = 2.2f;

        //弹幕与死亡自爆
        public const float ProjDamageDivisor = 6.2f;
        public const float ProjKnockback = 4f;
        public const int DeathCounterInit = 240;
        public const float DeathPitchScale = 3f;
        public const float DeathShakeFarDistance = 4000f;
        public const float DeathShakeNearDistance = 1000f;
        public const float DeathShakeMaxPower = 5f;
        public const float DeathParticleScale = 0.1f;
        public const int DeathBlastDamage = 40;
        public const float DeathBlastRadius = 500f;
    }
}
