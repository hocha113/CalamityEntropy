using CalamityEntropy.Content.Buffs.SunMoonGods;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Fx
{
    /// <summary>
    /// 尾杀白雾的客户端驱动,滤镜键 CalamityEntropy:SageFinaleFog
    /// 贤者每帧上报浓度与圆心(租约,断了就自然消散),影子每帧上报暗痕与雾浪,PostUpdateEverything 结算并开关滤镜
    /// 纯表现;认知错乱的判定读 NPC 上同步的圆心,不读这里
    /// </summary>
    public static class SageFogFx
    {
        public const string FilterKey = "CalamityEntropy:SageFinaleFog";
        public const int Slots = 4;

        /// <summary>涌入与消散时雾墙从可见区外这么远处推进或退走</summary>
        private const float RollDistance = 1500f;
        /// <summary>租约断了以后每帧消散的量</summary>
        private const float FallPerTick = 1f / 60f;
        /// <summary>雾浪通道最长拖到头部身后这么远,与着色器里的合拢距离一致</summary>
        public const float WakeMaxLength = 420f;
        /// <summary>玩家走进雾里时身边这么大一圈雾变薄,看得见自己</summary>
        private const float BubbleRadius = 110f;
        private const float BubbleClear = 0.65f;
        /// <summary>雾中反馈的升降速度与脉动频率</summary>
        private const float FeelRise = 0.05f;
        private const float FeelFall = 0.04f;
        private const float PulseHz = 1.1f;

        private struct Streak
        {
            public Vector2 Origin;
            public Vector2 Dir;
            public float Length;
            public float Width;
            public float Strength;
        }

        /// <summary>当前可见的雾浓度 0..1,天幕的星空按它渐隐</summary>
        public static float Strength { get; private set; }
        public static Vector2 Center { get; private set; }
        /// <summary>本地玩家的雾中反馈 0..1</summary>
        public static float Feel { get; private set; }

        private static float pendStrength;
        private static Vector2 pendCenter;
        private static bool pendLease;
        private static float clock;
        private static bool filterOn;

        private static readonly Streak[] pendTears = new Streak[Slots];
        private static readonly Streak[] pendWakes = new Streak[Slots];
        private static int pendTearCount;
        private static int pendWakeCount;
        private static readonly Streak[] tears = new Streak[Slots];
        private static readonly Streak[] wakes = new Streak[Slots];
        private static int tearCount;
        private static int wakeCount;

        public static bool Active => Strength > 0.001f;

        /// <summary>贤者每帧上报,尾杀之外不报</summary>
        public static void Report(float strength, Vector2 center) {
            if (Main.dedServ) {
                return;
            }
            pendStrength = Math.Max(pendStrength, MathHelper.Clamp(strength, 0f, 1f));
            pendCenter = center;
            pendLease = true;
        }

        /// <summary>预警暗痕:从 origin 沿 dir 撕开 length 长,半宽 width,同帧超过四道时留最强的</summary>
        public static void ReportTear(Vector2 origin, Vector2 dir, float length, float width, float strength) {
            if (Main.dedServ || strength <= 0.01f) {
                return;
            }
            Insert(pendTears, ref pendTearCount, new Streak { Origin = origin, Dir = dir, Length = length, Width = width, Strength = strength });
        }

        /// <summary>雾浪:head 是影子头部,dir 是航向,length 是身后通道长度</summary>
        public static void ReportWake(Vector2 head, Vector2 dir, float length, float strength) {
            if (Main.dedServ || strength <= 0.01f) {
                return;
            }
            Insert(pendWakes, ref pendWakeCount, new Streak { Origin = head, Dir = dir, Length = Math.Min(length, WakeMaxLength), Strength = strength });
        }

        /// <summary>按强度留前四,数组满了就顶掉最弱的</summary>
        private static void Insert(Streak[] list, ref int count, Streak s) {
            if (count < Slots) {
                list[count++] = s;
                return;
            }
            int weakest = 0;
            for (int i = 1; i < Slots; i++) {
                if (list[i].Strength < list[weakest].Strength) {
                    weakest = i;
                }
            }
            if (list[weakest].Strength < s.Strength) {
                list[weakest] = s;
            }
        }

        internal static void Update() {
            if (Main.dedServ) {
                return;
            }
            if (pendLease) {
                Strength = pendStrength;
                Center = pendCenter;
            }
            else {
                Strength = Math.Max(0f, Strength - FallPerTick);
            }
            pendStrength = 0f;
            pendLease = false;

            Array.Copy(pendTears, tears, Slots);
            Array.Copy(pendWakes, wakes, Slots);
            tearCount = pendTearCount;
            wakeCount = pendWakeCount;
            pendTearCount = 0;
            pendWakeCount = 0;

            bool inFog = Active && Main.LocalPlayer.active && !Main.LocalPlayer.dead
                && Main.LocalPlayer.HasBuff(ModContent.BuffType<CognitiveDisarray>());
            Feel = inFog ? Math.Min(1f, Feel + FeelRise) : Math.Max(0f, Feel - FeelFall);
            if (Active) {
                clock += 1f / 60f;
            }

            Filter filter = Filters.Scene[FilterKey];
            if (filter == null) {
                return;
            }
            bool want = Active || Feel > 0f;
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
            Strength = 0f;
            Feel = 0f;
            pendStrength = 0f;
            pendLease = false;
            pendTearCount = 0;
            pendWakeCount = 0;
            tearCount = 0;
            wakeCount = 0;
            clock = 0f;
            if (filterOn && !Main.dedServ && Filters.Scene[FilterKey] != null) {
                Filters.Scene.Deactivate(FilterKey);
            }
            filterOn = false;
        }

        /// <summary>每帧由 SageFogShaderData.Apply 调,全部 uniform 每次都重设;只含 uniform 的运算都在这里算完</summary>
        internal static void Feed(Effect shader) {
            if (shader == null) {
                return;
            }
            //UV(0,0) 与 UV(1,1) 反推回世界坐标,缩放与重力翻转都折在 GameViewMatrix 里
            Matrix inverse = Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
            Vector2 w0 = Vector2.Transform(Vector2.Zero, inverse) + Main.screenPosition;
            Vector2 w1 = Vector2.Transform(new Vector2(Main.screenWidth, Main.screenHeight), inverse) + Main.screenPosition;
            float radius = SageDirector.FogRadius + (1f - Strength) * RollDistance;
            float t = clock;
            float pulse = MathF.Pow(0.5f + 0.5f * MathF.Sin(t * MathHelper.TwoPi * PulseHz), 3f);

            shader.Parameters["uWorldMap"]?.SetValue(new Vector4(w0.X, w0.Y, w1.X - w0.X, w1.Y - w0.Y));
            shader.Parameters["uFog"]?.SetValue(new Vector4(Center.X, Center.Y, radius, Strength));
            shader.Parameters["uFogAux"]?.SetValue(new Vector4(1f / radius, 0f, 0f, 0f));
            //大团与中频反向漂,细丝顺着风走得快一些;取 frac 免得偏移越积越大
            shader.Parameters["uDrift1"]?.SetValue(new Vector4(Frac(t * 0.011f), Frac(-t * 0.004f), Frac(-t * 0.017f), Frac(t * 0.006f)));
            shader.Parameters["uDrift2"]?.SetValue(new Vector4(Frac(t * 0.03f), Frac(-t * 0.006f), 0f, 0f));
            shader.Parameters["uFeel"]?.SetValue(new Vector4(Feel, pulse, Main.screenWidth / (float)Main.screenHeight, 0f));
            Vector2 player = Main.LocalPlayer.Center;
            shader.Parameters["uPlayer"]?.SetValue(new Vector4(player.X, player.Y, 1f / BubbleRadius, BubbleClear * Feel));

            Vector4 x = Vector4.Zero, y = Vector4.Zero, dx = Vector4.Zero, dy = Vector4.Zero, len = Vector4.Zero, width = Vector4.Zero, s = Vector4.Zero;
            for (int i = 0; i < tearCount; i++) {
                Streak k = tears[i];
                Set(ref x, i, k.Origin.X);
                Set(ref y, i, k.Origin.Y);
                Set(ref dx, i, k.Dir.X);
                Set(ref dy, i, k.Dir.Y);
                Set(ref len, i, k.Length);
                Set(ref width, i, k.Width);
                Set(ref s, i, k.Strength);
            }
            shader.Parameters["uTearX"]?.SetValue(x);
            shader.Parameters["uTearY"]?.SetValue(y);
            shader.Parameters["uTearDX"]?.SetValue(dx);
            shader.Parameters["uTearDY"]?.SetValue(dy);
            shader.Parameters["uTearLen"]?.SetValue(len);
            shader.Parameters["uTearW"]?.SetValue(width);
            shader.Parameters["uTearS"]?.SetValue(s);

            x = y = dx = dy = len = s = Vector4.Zero;
            for (int i = 0; i < wakeCount; i++) {
                Streak k = wakes[i];
                Set(ref x, i, k.Origin.X);
                Set(ref y, i, k.Origin.Y);
                Set(ref dx, i, k.Dir.X);
                Set(ref dy, i, k.Dir.Y);
                Set(ref len, i, k.Length);
                Set(ref s, i, k.Strength);
            }
            shader.Parameters["uWakeX"]?.SetValue(x);
            shader.Parameters["uWakeY"]?.SetValue(y);
            shader.Parameters["uWakeDX"]?.SetValue(dx);
            shader.Parameters["uWakeDY"]?.SetValue(dy);
            shader.Parameters["uWakeLen"]?.SetValue(len);
            shader.Parameters["uWakeS"]?.SetValue(s);
        }

        private static float Frac(float v) => v - MathF.Floor(v);

        private static void Set(ref Vector4 v, int i, float value) {
            switch (i) {
                case 0:
                    v.X = value;
                    break;
                case 1:
                    v.Y = value;
                    break;
                case 2:
                    v.Z = value;
                    break;
                default:
                    v.W = value;
                    break;
            }
        }
    }

    /// <summary>开关在 SageFogFx.Update;雾浓度为 0 时着色器原样透传</summary>
    public class SageFogShaderData : ScreenShaderData
    {
        public SageFogShaderData(Asset<Effect> shader, string passName) : base(shader, passName) {
        }

        public override void Apply() {
            SageFogFx.Feed(Shader);
            base.Apply();
        }
    }

    /// <summary>注册滤镜、逐帧结算,换世界清零</summary>
    public class SageFogFxSystem : ModSystem
    {
        public override void PostSetupContent() {
            if (Main.dedServ || Filters.Scene[SageFogFx.FilterKey] != null) {
                return;
            }
            Asset<Effect> effect = Mod.Assets.Request<Effect>("Assets/Effects/SageFinaleFog", AssetRequestMode.ImmediateLoad);
            Asset<Texture2D> noise = Mod.Assets.Request<Texture2D>("Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise", AssetRequestMode.ImmediateLoad);
            Filters.Scene[SageFogFx.FilterKey] = new Filter(new SageFogShaderData(effect, "FogPass").UseImage(noise.Value, 0, SamplerState.LinearWrap).UseOpacity(1f),
                EffectPriority.VeryHigh);
            Filters.Scene[SageFogFx.FilterKey].Load();
        }

        public override void PostUpdateEverything() => SageFogFx.Update();

        public override void ClearWorld() => SageFogFx.Reset();

        public override void OnWorldUnload() => SageFogFx.Reset();
    }
}
