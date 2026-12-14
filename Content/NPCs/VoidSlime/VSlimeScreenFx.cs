using CalamityEntropy.Common;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 虚空史莱姆的全屏滤镜驱动,键 CalamityEntropy:VSlimeScreenFx
    /// 波纹(终极黑洞)与吸暗(最终闪光蓄力、尾杀收光)按帧上报,没人报就衰减;局部反色由发起方点燃一次,驱动持有并自己衰减
    /// 结局白光由尾杀每帧推高,断报后驱动自己慢慢褪去,本体死了也接着褪
    /// 原版滤镜激活后要一秒才爬满不透明度,所以本体在场就常开,通道全零时着色器原样透传
    /// 纯表现,各端看自己的状态机副本
    /// </summary>
    public static class VSlimeScreenFx
    {
        public const string FilterKey = "CalamityEntropy:VSlimeScreenFx";

        /// <summary>波长 70 世界像素,每秒向外推两个波长;第二道波与圆周起伏的速度错开,波形不重复</summary>
        private const float RippleWavelength = 70f;
        private const float RippleSpeedA = MathHelper.TwoPi * 2f;
        private const float RippleSpeedB = MathHelper.TwoPi * 3.1f;
        private const float LobeSpeedA = 0.9f;
        private const float LobeSpeedB = 1.4f;
        /// <summary>波纹外扩的带宽是视界半径的这么多倍</summary>
        private const float RippleReach = 0.9f;
        /// <summary>上报值的跟随比例与断报后的衰减</summary>
        private const float Follow = 0.25f;
        private const float Decay = 0.85f;
        /// <summary>反色满值保持 3 帧,之后每帧乘 0.72,约 10 帧褪完</summary>
        private const int InvertHold = 3;
        private const float InvertDecay = 0.72f;
        /// <summary>白光断报后按月亮领主节奏线性褪去(约60帧平稳还原世界),前沿保持覆盖全屏</summary>
        private const float WhiteFadeStep = 0.017f;
        private const float WhiteFrontBase = 0.04f;
        private const float WhiteFrontSpan = 2.2f;

        private static Vector2 pendRippleCenter;
        private static float pendRippleRadius;
        private static float pendRipple;
        private static Vector2 pendVacuumCenter;
        private static float pendVacuum;

        private static Vector2 rippleCenter;
        private static float rippleRadius;
        private static float ripple;
        private static Vector2 vacuumCenter;
        private static float vacuum;
        private static Vector2 invertCenter;
        private static float invertRadius;
        private static float invert;
        private static int invertHold;
        private static Vector2 pendWhiteCenter;
        private static float pendWhite;
        private static Vector2 whiteCenter;
        private static float white;
        private static float whiteFront;
        private static float clock;
        private static bool filterOn;

        public static bool Enabled => !Main.dedServ && Config.Instance.EnablePixelEffect;

        public static bool Active => ripple > 0.003f || vacuum > 0.003f || invert > 0.003f || white > 0.003f;

        /// <summary>视界外的折射水波:圆心、视界半径(世界像素)、强度 0..1,同帧取最强的一个</summary>
        public static void ReportRipple(Vector2 worldCenter, float horizonRadius, float strength) {
            if (Main.dedServ || strength <= pendRipple) {
                return;
            }
            pendRippleCenter = worldCenter;
            pendRippleRadius = horizonRadius;
            pendRipple = MathHelper.Clamp(strength, 0f, 1f);
        }

        /// <summary>画面朝 worldCenter 收拢、四周压暗,强度 0..1</summary>
        public static void ReportVacuum(Vector2 worldCenter, float strength) {
            if (Main.dedServ || strength <= pendVacuum) {
                return;
            }
            pendVacuumCenter = worldCenter;
            pendVacuum = MathHelper.Clamp(strength, 0f, 1f);
        }

        /// <summary>结局白光:从 worldCenter 往外推的放射状过曝,强度 0..1;断报后由驱动慢慢褪去,本体死了也接着褪</summary>
        public static void PushWhiteout(Vector2 worldCenter, float strength) {
            if (Main.dedServ || strength <= pendWhite) {
                return;
            }
            pendWhiteCenter = worldCenter;
            pendWhite = MathHelper.Clamp(strength, 0f, 1f);
        }

        /// <summary>点燃一次局部反色,radius 是世界像素;发起方可能当帧就消失,由驱动持有</summary>
        public static void FireInvert(Vector2 worldCenter, float radius) {
            if (Main.dedServ) {
                return;
            }
            invertCenter = worldCenter;
            invertRadius = radius;
            invertHold = InvertHold;
            invert = 1f;
        }

        internal static void Update() {
            if (Main.dedServ) {
                return;
            }
            if (pendRipple > 0f) {
                rippleCenter = pendRippleCenter;
                rippleRadius = pendRippleRadius;
                ripple = MathHelper.Lerp(ripple, pendRipple, Follow);
            }
            else {
                ripple *= Decay;
            }
            if (pendVacuum > 0f) {
                vacuumCenter = pendVacuumCenter;
                vacuum = MathHelper.Lerp(vacuum, pendVacuum, Follow);
            }
            else {
                vacuum *= Decay;
            }
            if (invertHold > 0) {
                invertHold--;
            }
            else {
                invert *= InvertDecay;
            }
            if (pendWhite > white) {
                whiteCenter = pendWhiteCenter;
                white = pendWhite;
            }
            else if (pendWhite >= 0.99f) {
                whiteCenter = pendWhiteCenter;
                white = 1f;
            }
            else {
                white = Math.Max(0f, white - WhiteFadeStep);
            }
            if (white < 0.003f) {
                white = 0f;
            }
            whiteFront = white <= 0f ? 0f : Math.Max(whiteFront, WhiteFrontBase + WhiteFrontSpan * white * white);
            pendWhite = 0f;
            if (ripple < 0.003f) {
                ripple = 0f;
            }
            if (vacuum < 0.003f) {
                vacuum = 0f;
            }
            if (invert < 0.003f) {
                invert = 0f;
            }
            pendRipple = 0f;
            pendVacuum = 0f;
            clock += 1f / 60f;

            Filter filter = Filters.Scene[FilterKey];
            if (filter == null) {
                return;
            }
            bool want = Enabled && (Active || NPC.AnyNPCs(ModContent.NPCType<VoidSlime>()));
            if (want && !filterOn) {
                Filters.Scene.Activate(FilterKey, Main.LocalPlayer.Center);
                filterOn = true;
            }
            else if (!want && filterOn) {
                Filters.Scene.Deactivate(FilterKey);
                filterOn = false;
            }
        }

        internal static void Reset() {
            ripple = 0f;
            vacuum = 0f;
            invert = 0f;
            invertHold = 0;
            white = 0f;
            whiteFront = 0f;
            pendRipple = 0f;
            pendVacuum = 0f;
            pendWhite = 0f;
            clock = 0f;
            if (filterOn && !Main.dedServ && Filters.Scene[FilterKey] != null) {
                Filters.Scene.Deactivate(FilterKey);
            }
            filterOn = false;
        }

        /// <summary>世界坐标 → 滤镜 UV,缩放与反重力翻转都折在 GameViewMatrix 里</summary>
        private static Vector2 WorldToUv(Vector2 world) {
            Vector2 screenPx = Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix);
            return screenPx / new Vector2(Main.screenWidth, Main.screenHeight);
        }

        private static float Wrap(float phase) => phase % MathHelper.TwoPi;

        /// <summary>每帧由 VSlimeScreenShaderData.Apply 调,全部 uniform 每次都重设;长度一律换成屏高为 1 的单位</summary>
        internal static void Feed(Effect shader) {
            if (shader == null) {
                return;
            }
            float zoom = Main.GameViewMatrix.Zoom.X;
            float toUnits = zoom / Math.Max(1, Main.screenHeight);
            float aspect = Main.screenWidth / (float)Math.Max(1, Main.screenHeight);
            Vector2 ripUv = WorldToUv(rippleCenter);
            float horizon = rippleRadius * toUnits;
            shader.Parameters["uRipple"]?.SetValue(new Vector4(ripUv.X, ripUv.Y, horizon, ripple));
            shader.Parameters["uRippleWave"]?.SetValue(new Vector4(Wrap(clock * RippleSpeedA), RippleWavelength * toUnits, horizon * RippleReach, aspect));
            shader.Parameters["uRippleAux"]?.SetValue(new Vector4(Wrap(clock * LobeSpeedA), Wrap(clock * LobeSpeedB), Wrap(clock * RippleSpeedB), 0f));
            Vector2 vacUv = WorldToUv(vacuumCenter);
            shader.Parameters["uVacuum"]?.SetValue(new Vector4(vacUv.X, vacUv.Y, vacuum, 0f));
            Vector2 invUv = WorldToUv(invertCenter);
            shader.Parameters["uInvert"]?.SetValue(new Vector4(invUv.X, invUv.Y, invert, invertRadius * toUnits));
            Vector2 whiteUv = WorldToUv(whiteCenter);
            shader.Parameters["uWhite"]?.SetValue(new Vector4(whiteUv.X, whiteUv.Y, white, whiteFront));
        }
    }

    /// <summary>关像素效果时 uOpacity 为 0;开关在 VSlimeScreenFx.Update,本类不自灭</summary>
    public class VSlimeScreenShaderData : ScreenShaderData
    {
        public VSlimeScreenShaderData(Asset<Effect> shader, string passName) : base(shader, passName) {
        }

        public override void Apply() {
            UseOpacity(VSlimeScreenFx.Enabled ? 1f : 0f);
            VSlimeScreenFx.Feed(Shader);
            base.Apply();
        }
    }

    /// <summary>注册滤镜、NPC 与弹幕都上报完再结算,换世界清零</summary>
    public class VSlimeScreenFxSystem : ModSystem
    {
        public override void PostSetupContent() {
            if (Main.dedServ || Filters.Scene[VSlimeScreenFx.FilterKey] != null) {
                return;
            }
            Asset<Effect> effect = Mod.Assets.Request<Effect>("Assets/Effects/VSlimeScreenFx", AssetRequestMode.ImmediateLoad);
            Filters.Scene[VSlimeScreenFx.FilterKey] = new Filter(new VSlimeScreenShaderData(effect, "ScreenFxPass").UseOpacity(0f), EffectPriority.VeryHigh);
            Filters.Scene[VSlimeScreenFx.FilterKey].Load();
        }

        public override void PostUpdateEverything() => VSlimeScreenFx.Update();

        public override void ClearWorld() => VSlimeScreenFx.Reset();

        public override void OnWorldUnload() => VSlimeScreenFx.Reset();
    }
}
