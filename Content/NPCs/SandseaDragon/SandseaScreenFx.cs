using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SandseaDragon
{
    /// <summary>
    /// 沙海冥龙的屏幕扭曲,键 CalamityEntropy:SandseaScreenFx:战吼的空气冲击环(同时最多 3 道)与电球周围的透镜
    /// 原版滤镜激活后不透明度要 1 秒才爬满,一声战吼等不起,所以沙龙在场时滤镜常开,通道全零时着色器原样透传
    /// 纯本地,Roar 与 ReportLens 在 dedServ 上直接返回
    /// </summary>
    public static class SandseaScreenFx
    {
        public const string FilterKey = "CalamityEntropy:SandseaScreenFx";
        public const int MaxRings = 3;

        /// <summary>冲击环扫过地面时每帧扬起的沙尘数,环推进到全程的 70% 后不再扬</summary>
        private const int RingDustPerFrame = 5;
        private const float RingDustUntil = 0.7f;
        /// <summary>沙面离环心纵向超过这个距离就不扬沙,地底与高空不冒灰</summary>
        private const float RingDustMaxDrop = 900f;
        /// <summary>可见气浪线的最大不透明度,线只是辅助,扭曲才是主体</summary>
        private const float RingLineAlpha = 0.32f;

        private struct Ring
        {
            public Vector2 Center;
            public int Age;
            public bool Live;
        }

        private static readonly Ring[] rings = new Ring[MaxRings];
        private static int queuedRings;
        private static int queueDelay;
        private static Vector2 queueCenter;

        private static Vector2 pendLensCenter;
        private static float pendLensStrength;
        private static float pendLensRadius;
        private static Vector2 lensCenter;
        private static float lensStrength;
        private static float lensRadius;
        private static bool filterOn;

        public static bool Enabled => !Main.dedServ && Config.Instance.ScreenWarpEffects;

        private static bool AnyRing => LiveRing || queuedRings > 0;

        /// <summary>有正在扩张的环,气浪线才需要开批次</summary>
        internal static bool LiveRing {
            get {
                for (int i = 0; i < MaxRings; i++) {
                    if (rings[i].Live) {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>战吼:在 pos 处依次放出 RoarRings 道冲击环,间隔 RoarRingGap 帧;震屏与声音由调用方给</summary>
        public static void Roar(Vector2 pos) {
            if (Main.dedServ) {
                return;
            }
            queueCenter = pos;
            queuedRings = SandseaDirector.RoarRings;
            queueDelay = 0;
        }

        /// <summary>透镜:世界坐标中心、强度(0.03 到 0.08 可读)、半径(像素),同帧取最强的一个</summary>
        public static void ReportLens(Vector2 worldCenter, float strength, float radius) {
            if (Main.dedServ || strength <= pendLensStrength) {
                return;
            }
            pendLensCenter = worldCenter;
            pendLensStrength = strength;
            pendLensRadius = radius;
        }

        /// <summary>第 i 道环的进度 0..1,没有这道环返回 -1</summary>
        private static float RingProgress(int i) => rings[i].Live ? rings[i].Age / (float)SandseaDirector.RoarRingLife : -1f;

        private static float RingRadius(float t) => SandseaDirector.RoarRingMaxRadius * GodDraw.EaseOut(t);

        private static float RingWidth(float t) => MathHelper.Lerp(SandseaDirector.RoarRingWidthStart, SandseaDirector.RoarRingWidthEnd, t);

        private static float RingStrength(float t) => SandseaDirector.RoarRingStrength * MathF.Pow(1f - MathHelper.Clamp(t, 0f, 1f), 1.5f);

        private static void StartRing(Vector2 center) {
            int slot = 0;
            int oldest = -1;
            for (int i = 0; i < MaxRings; i++) {
                if (!rings[i].Live) {
                    slot = i;
                    oldest = int.MaxValue;
                    break;
                }
                if (rings[i].Age > oldest) {
                    oldest = rings[i].Age;
                    slot = i;
                }
            }
            rings[slot] = new Ring { Center = center, Age = 0, Live = true };
        }

        internal static void Update() {
            if (Main.dedServ) {
                return;
            }
            if (queuedRings > 0) {
                if (queueDelay <= 0) {
                    StartRing(queueCenter);
                    queuedRings--;
                    queueDelay = SandseaDirector.RoarRingGap;
                }
                queueDelay--;
            }
            for (int i = 0; i < MaxRings; i++) {
                if (!rings[i].Live) {
                    continue;
                }
                rings[i].Age++;
                if (rings[i].Age >= SandseaDirector.RoarRingLife) {
                    rings[i].Live = false;
                    continue;
                }
                SweepDust(rings[i]);
            }

            if (pendLensStrength > 0f) {
                lensCenter = pendLensCenter;
                lensRadius = pendLensRadius;
                lensStrength = MathHelper.Lerp(lensStrength, pendLensStrength, 0.25f);
            }
            else {
                lensStrength *= 0.85f;
                if (lensStrength < 0.001f) {
                    lensStrength = 0f;
                }
            }
            pendLensStrength = 0f;

            Filter filter = Filters.Scene[FilterKey];
            if (filter == null) {
                return;
            }
            bool want = Enabled && (NPC.AnyNPCs(ModContent.NPCType<SandseaDragonHead>()) || AnyRing || lensStrength > 0f);
            if (want && !filterOn) {
                Filters.Scene.Activate(FilterKey, Main.LocalPlayer.Center);
                filterOn = true;
            }
            else if (!want && filterOn) {
                Filters.Scene.Deactivate(FilterKey);
                filterOn = false;
            }
        }

        /// <summary>环扫过的地面扬起沙尘,气浪是从吼声里一路推出去的</summary>
        private static void SweepDust(Ring ring) {
            float t = ring.Age / (float)SandseaDirector.RoarRingLife;
            if (t > RingDustUntil) {
                return;
            }
            float radius = RingRadius(t);
            for (int k = 0; k < RingDustPerFrame; k++) {
                float side = Main.rand.NextBool() ? 1f : -1f;
                float x = ring.Center.X + side * radius * Main.rand.NextFloat(0.85f, 1f);
                float surface = SandseaTerrain.Surface(x, ring.Center.Y);
                if (Math.Abs(surface - ring.Center.Y) > RingDustMaxDrop) {
                    continue;
                }
                Vector2 v = new Vector2(side * Main.rand.NextFloat(5f, 13f), -Main.rand.NextFloat(1f, 4.5f)) * (1f - t * 0.6f);
                Dust d = Dust.NewDustPerfect(new Vector2(x, surface - 4f), Main.rand.NextBool(3) ? DustID.Sandnado : DustID.Sand, v, 0, default, Main.rand.NextFloat(1f, 1.7f));
                d.noGravity = Main.rand.NextBool(3);
                if (Main.rand.NextBool(6)) {
                    PRTLoader.NewParticle<PRT_HeavySmokeCal>(new Vector2(x, surface - 10f), v * 0.35f, Color.Lerp(SandseaVfx.SandDark, SandseaVfx.Sand, Main.rand.NextFloat()),
                        Main.rand.NextFloat(0.4f, 0.75f)).Configure(0.5f, Main.rand.Next(30, 48), Main.rand.NextFloat(-0.03f, 0.03f));
                }
            }
        }

        internal static void Reset() {
            for (int i = 0; i < MaxRings; i++) {
                rings[i].Live = false;
            }
            queuedRings = 0;
            lensStrength = 0f;
            pendLensStrength = 0f;
            if (filterOn && !Main.dedServ && Filters.Scene[FilterKey] != null) {
                Filters.Scene.Deactivate(FilterKey);
            }
            filterOn = false;
        }

        /// <summary>世界坐标转成滤镜 UV,缩放与反重力翻转都经 GameViewMatrix 折进</summary>
        private static Vector2 WorldToUv(Vector2 world) {
            Vector2 screenPx = Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix);
            return screenPx / new Vector2(Main.screenWidth, Main.screenHeight);
        }

        /// <summary>每帧由 SandseaScreenShaderData.Apply 调,长度一律按屏高归一</summary>
        internal static void Feed(Effect shader) {
            if (shader == null) {
                return;
            }
            float toUv = Main.GameViewMatrix.Zoom.Y / Main.screenHeight;
            Vector4[] ringData = new Vector4[MaxRings];
            Vector3 widths = Vector3.Zero;
            for (int i = 0; i < MaxRings; i++) {
                float t = RingProgress(i);
                if (t < 0f) {
                    ringData[i] = new Vector4(0.5f, 0.5f, 0f, 0f);
                    continue;
                }
                Vector2 uv = WorldToUv(rings[i].Center);
                ringData[i] = new Vector4(uv.X, uv.Y, RingRadius(t) * toUv, RingStrength(t));
                float width = RingWidth(t) * toUv;
                if (i == 0) {
                    widths.X = width;
                }
                else if (i == 1) {
                    widths.Y = width;
                }
                else {
                    widths.Z = width;
                }
            }
            shader.Parameters["uRings"]?.SetValue(ringData);
            shader.Parameters["uRingWidth"]?.SetValue(widths);
            Vector2 lensUv = WorldToUv(lensCenter);
            shader.Parameters["uLens"]?.SetValue(new Vector4(lensUv.X, lensUv.Y, Math.Max(lensRadius * toUv, 0.001f), lensStrength));
            shader.Parameters["uAspect"]?.SetValue(Main.screenWidth / (float)Main.screenHeight);
        }

        /// <summary>扭曲之外再画一圈很淡的气浪线,物块之后、进加法批次;调用方已开好默认批次</summary>
        internal static void DrawRingLines() {
            GodDraw.BeginAdditive();
            for (int i = 0; i < MaxRings; i++) {
                float t = RingProgress(i);
                if (t < 0f) {
                    continue;
                }
                float fade = (1f - t) * (1f - t) * GodDraw.Span(t, 0f, 0.06f);
                float radius = RingRadius(t);
                float half = RingWidth(t) * 0.22f;
                GodDraw.RingStrip(GodDraw.SoftLine, rings[i].Center, radius, half, GodDraw.Add(SandseaVfx.SandLight, RingLineAlpha * fade), 0f, MathHelper.TwoPi, 96);
                GodDraw.RingStrip(GodDraw.SoftLine, rings[i].Center, radius * 0.97f, half * 0.35f, GodDraw.Add(Color.White, RingLineAlpha * 1.4f * fade), 0f, MathHelper.TwoPi, 96);
            }
            GodDraw.End();
        }
    }

    /// <summary>开关在 SandseaScreenFx.Update,关掉屏幕扭曲时 uOpacity 为 0,着色器原样透传</summary>
    public class SandseaScreenShaderData : ScreenShaderData
    {
        public SandseaScreenShaderData(Asset<Effect> shader, string passName) : base(shader, passName) {
        }

        public override void Apply() {
            UseOpacity(SandseaScreenFx.Enabled ? 1f : 0f);
            SandseaScreenFx.Feed(Shader);
            base.Apply();
        }
    }

    /// <summary>注册滤镜、逐帧结算通道、在物块之后补画气浪线,换世界清零</summary>
    public class SandseaScreenFxSystem : ModSystem
    {
        public override void PostSetupContent() {
            if (Main.dedServ || Filters.Scene[SandseaScreenFx.FilterKey] != null) {
                return;
            }
            Asset<Effect> effect = Mod.Assets.Request<Effect>("Assets/Effects/SandseaScreenFx", AssetRequestMode.ImmediateLoad);
            Filters.Scene[SandseaScreenFx.FilterKey] = new Filter(new SandseaScreenShaderData(effect, "RoarPass").UseOpacity(0f), EffectPriority.VeryHigh);
            Filters.Scene[SandseaScreenFx.FilterKey].Load();
        }

        public override void PostUpdateEverything() => SandseaScreenFx.Update();

        public override void PostDrawTiles() {
            if (Main.dedServ || !SandseaScreenFx.LiveRing) {
                return;
            }
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            SandseaScreenFx.DrawRingLines();
            Main.spriteBatch.End();
        }

        public override void ClearWorld() => SandseaScreenFx.Reset();

        public override void OnWorldUnload() => SandseaScreenFx.Reset();
    }
}
