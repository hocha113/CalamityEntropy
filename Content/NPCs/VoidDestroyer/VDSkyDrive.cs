using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer
{
    /// <summary>虚空驱逐舰天幕客户端驱动(纯本地不同步,每帧 Report 续租,停更后衰减)</summary>
    public static class VDSkyDrive
    {
        public static float Intensity { get; private set; }  //0..1
        public static float Phase { get; private set; } = 1f;  //1..3
        public static float Erosion { get; private set; }  //0..1
        public static float Flash { get; private set; }  //瞬间闪光 0..1
        public static float FlashRing { get; private set; } = -1f;  //屏高单位,<0 无环
        public static float Charge { get; private set; }  //主炮蓄力 0..1
        public static float BossGlow { get; private set; }  //0..1
        public static Vector2 BossWorldPos { get; private set; }
        /// <summary>视差原点(开打首帧本体位置,避免大世界坐标浮点漂移)</summary>
        public static Vector2 OriginWorldPos { get; private set; }
        public static bool LeaseAlive { get; private set; }
        public static bool Active => Intensity > 0.004f;

        //上报槽(本帧)
        private static float pendIntensity;
        private static int pendPhase = 1;
        private static Vector2 pendBossPos;
        private static float pendGlow;
        private static float pendCharge;
        private static float pendFlash;
        private static bool pendLease;
        private static int ringAge = -1;

        /// <summary>宿主每帧续租:存在强度(出场/死亡/撤离由宿主按状态编排好斜坡)、阶段、本体位置、核心亮度</summary>
        public static void Report(float intensity, int phase, Vector2 bossWorldPos, float coreGlow) {
            if (Main.dedServ) {
                return;
            }
            pendIntensity = Math.Max(pendIntensity, MathHelper.Clamp(intensity, 0f, 1f));
            pendPhase = Math.Max(pendPhase, Math.Clamp(phase, 1, 3));
            pendBossPos = bossWorldPos;
            pendGlow = Math.Max(pendGlow, MathHelper.Clamp(coreGlow, 0f, 1f));
            pendLease = true;
        }

        /// <summary>主炮蓄力读数 0..1(蓄力拍每帧上报,扫射/过热上报较低的保持值)</summary>
        public static void ReportCharge(float charge) {
            if (Main.dedServ) {
                return;
            }
            pendCharge = Math.Max(pendCharge, MathHelper.Clamp(charge, 0f, 1f));
        }

        /// <summary>触发瞬间闪光(同帧取最大)</summary>
        public static void PushFlash(float strength) {
            if (Main.dedServ || strength <= 0f) {
                return;
            }
            pendFlash = Math.Max(pendFlash, MathHelper.Clamp(strength, 0f, 1f));
        }

        /// <summary>每帧结算:上报值 → 当前值,清上报槽</summary>
        internal static void Update() {
            if (Main.dedServ) {
                return;
            }
            bool wasAlive = LeaseAlive;
            LeaseAlive = pendLease;

            //新一场开打:视差原点钉在本体出场位置
            if (!wasAlive && pendLease && Intensity < 0.05f) {
                OriginWorldPos = pendBossPos;
            }

            if (pendLease) {
                Intensity = MoveToward(Intensity, pendIntensity, VDDirector.SkyTrackPerTick);
                Phase = MathHelper.Lerp(Phase, pendPhase, VDDirector.SkyPhaseLerp);
                BossWorldPos = pendBossPos;
                BossGlow = MathHelper.Lerp(BossGlow, pendGlow, 0.3f);
            }
            else {
                Intensity = Math.Max(0f, Intensity - VDDirector.SkyFallPerTick);
                BossGlow *= 0.9f;
            }

            //侵蚀:新一场开打时直接落到本阶段档位(上一场留下的 0.7 不该在门开时倒着「愈合」),之后慢速逼近
            float erosionTarget = VDDirector.SkyErosion(pendPhase);
            if (!wasAlive && pendLease && Intensity < 0.05f) {
                Erosion = erosionTarget;
            }
            else if (pendLease) {
                Erosion = MoveToward(Erosion, erosionTarget, VDDirector.SkyErosionPerTick);
            }

            //闪光取最大后衰减,达到门槛触发冲击环
            Flash = Math.Max(Flash * VDDirector.SkyFlashDecay, pendFlash);
            if (Flash < 0.003f) {
                Flash = 0f;
            }
            if (pendFlash >= VDDirector.SkyFlashRingThreshold) {
                ringAge = 0;
            }
            else if (ringAge >= 0) {
                ringAge++;
                if (ringAge > VDDirector.SkyFlashRingLife) {
                    ringAge = -1;
                }
            }
            FlashRing = ringAge < 0 ? -1f : ringAge * VDDirector.SkyFlashRingSpeed;

            Charge = pendCharge > 0f ? MathHelper.Lerp(Charge, pendCharge, 0.3f) : Charge * VDDirector.SkyChargeDecay;
            if (Charge < 0.003f) {
                Charge = 0f;
            }

            pendIntensity = 0f;
            pendPhase = 1;
            pendGlow = 0f;
            pendCharge = 0f;
            pendFlash = 0f;
            pendLease = false;
        }

        internal static void Reset() {
            Intensity = 0f;
            Phase = 1f;
            Erosion = 0f;
            Flash = 0f;
            FlashRing = -1f;
            Charge = 0f;
            BossGlow = 0f;
            BossWorldPos = Vector2.Zero;
            OriginWorldPos = Vector2.Zero;
            LeaseAlive = false;
            pendIntensity = 0f;
            pendPhase = 1;
            pendGlow = 0f;
            pendCharge = 0f;
            pendFlash = 0f;
            pendLease = false;
            ringAge = -1;
        }

        private static float MoveToward(float current, float target, float maxStep) {
            float diff = target - current;
            if (Math.Abs(diff) <= maxStep) {
                return target;
            }
            return current + Math.Sign(diff) * maxStep;
        }
    }
}
